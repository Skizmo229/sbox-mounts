using System;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>
/// A soldier of one of the six classes, with a random loadout that the game allows them: every slot of their class, a uniform, a
/// hat that goes with it, and the gear for what they carry.
/// </summary>
[Title( "MCV Soldier" )]
[Category( "Military Conflict: Vietnam" )]
public sealed partial class Soldier : CombatNpc
{
	/// <summary>The army they belong to: US or VC, or WW2_US, WW2_GER or WW2_SOV.</summary>
	[Property] public string Side { get; set; }
	/// <summary>Their class, or nothing for one who takes a class that has the weapon they come with.</summary>
	[Property] public string Role { get; set; }
	internal Army Army => Army.Of( Side );
	/// <summary>Their army's name in its loadout file.</summary>
	string Section => Army?.Section;

	/// <summary>What they have on, as an <see cref="Outfit"/>, for every machine to put on its own copy.</summary>
	[Sync( SyncFlags.FromHost )] public string Clothes { get; private set; }

	// How far off they throw, launch, and reach for a sidearm rather than reload, and how far from a blast their own side must be.
	const float ThrowMin = 320, ThrowMax = 1100, LaunchMin = 500, LaunchMax = 3000, FlameMax = 400, SidearmRange = 600, BlastRoom = 350;
	// How close an enemy must come for a blade, how far they may get before it is put away, and how often one with a loaded gun draws it.
	const float BladeRange = 130, BladeChase = 260, BladeChance = 0.35f;

	BaseCombatWeapon _main, _sidearm, _special;
	Melee _blade;
	readonly List<GrenadeWeapon> _grenades = [];
	TimeUntil _nextChoice, _nextThrow, _nextSpecial, _nextBlade;
	TimeSince _drawn, _sawEnemy = 100;

	/// <summary>Where a grenade in hand is meant to land.</summary>
	internal Vector3? ThrowTarget { get; private set; }
	/// <summary>The script names of everything they were given.</summary>
	internal string[] Carried { get; private set; } = [];

	/// <summary>Who they are going for with a blade.</summary>
	internal GameObject Foe { get; private set; }

	Model _ragdolled;
	readonly SoldierDress _dress = new();
	TimeUntil _nextFlinch;

	Loadouts Loadouts => (Renderer?.GetComponent<MountedModel>( true )?.SourceMount as MilitaryConflictVietnam)?.LoadoutsOf( Army );

	protected override void OnStart()
	{
		// SpawnChoice goes first, so the soldier already has a face and a weapon.
		var equips = Networking.IsHost && Clothes is null;
		if ( equips && string.IsNullOrEmpty( Role ) )
		{
			Role = Loadouts?.RoleWith( Section, NameOf( Weapon ) ) ?? Loadouts.Roles[0];
			Medic = Role == "medic";
		}
		var slots = equips && Loadouts is { } loadouts ? loadouts.Choose( Section, Role ) : default;
		var outfit = equips ? ChooseOutfit( slots.Equipment ) : null;
		base.OnStart();
		if ( Animation.IsValid() ) Animation.Triggered += OnTriggered;
		if ( !equips || !Inventory.IsValid() || Weapon is not Weapon main ) return;

		_main = main;
		_sidearm = Give( slots.Sidearm );
		_special = Give( slots.Equipment );
		foreach ( var name in slots.Grenades ?? [] )
			if ( Give( name ) is GrenadeWeapon grenade ) _grenades.Add( grenade );
		_grenadeNames = [.. _grenades.Select( NameOf )];
		_box = _special as Supplies;
		_blade = Give( Loadouts?.ChooseMelee( Section, NameOf( _main ) ) ) as Melee;
		var mask = outfit?.Masked == true ? Give( Loadouts?.GasMask( Section, Role ) ) as GasMask : null;
		Carried = [.. new[] { _main, _sidearm, _special, _blade, mask }.Concat( _grenades ).Where( item => item.IsValid() ).Select( NameOf )];
		Take( _main );
		if ( mask.IsValid() ) mask.Worn = true;
		_nextThrow = Game.Random.Float( 2, 12 );
		_nextSpecial = Game.Random.Float( 2, 8 );
	}

	static string NameOf( BaseCombatWeapon weapon ) => $"weapon_{System.IO.Path.GetFileNameWithoutExtension( weapon?.GameObject.PrefabInstanceSource ?? "" )}";

	BaseCombatWeapon Give( string name ) => name is not null
		&& GameObject.GetPrefab( $"mount://{MountContent.Of( GameObject )}/entities/weapons/{name["weapon_".Length..].ToLowerInvariant()}.prefab" ) is { } prefab
		? Inventory.Pickup( prefab ) as BaseCombatWeapon : null;

	void Take( BaseCombatWeapon weapon )
	{
		if ( !weapon.IsValid() || Weapon == weapon ) return;
		Inventory.Switch( weapon );
		_drawn = 0;
	}

	/// <summary>
	/// Throws and launches now and then, where no friend is near, draws the sidearm if the main weapon runs dry up close, and goes
	/// for an enemy within arm's reach with a blade.
	/// </summary>
	void ChooseWeapon()
	{
		if ( !_main.IsValid() || !Weapon.IsValid() || Action is not null ) return;
		var enemy = Senses.FindBestTarget();
		if ( enemy.IsValid() ) _sawEnemy = 0;
		else if ( Patient.IsValid() ) return;
		if ( Weapon is GrenadeWeapon && enemy.IsValid() && _drawn < 6 )
		{
			ThrowTarget = enemy.WorldPosition;
			return;
		}
		if ( !enemy.IsValid() )
		{
			if ( Weapon is not GrenadeWeapon || _drawn > 6 ) Take( _main );
			return;
		}

		// Nobody stands around with a grenade they found no chance to throw.
		if ( Weapon is GrenadeWeapon )
		{
			Take( _main );
			return;
		}

		var distance = WorldPosition.Distance( enemy.WorldPosition );
		if ( Weapon == _blade )
		{
			// An enemy they can't get to, behind a fence or up a ladder, is one to shoot.
			var stuck = _drawn > 4 && Swung > 4;
			if ( distance <= BladeChase && _drawn < 12 && !stuck ) return;
			if ( stuck ) _nextBlade = 10;
			Take( _main );
			return;
		}
		if ( _blade.IsValid() && distance < BladeRange && _nextBlade )
		{
			_nextBlade = 3;
			if ( Weapon.Clip1 == 0 || Weapon.IsReloading || Game.Random.Float() < BladeChance )
			{
				Take( _blade );
				return;
			}
		}

		var inHand = Weapon == _special && _special.IsValid();
		if ( inHand )
		{
			if ( _drawn > 5 || _special is Launcher { Clip1: 0 } && _drawn > 1 || !Suits( _special, distance * 0.8f ) )
			{
				_nextSpecial = Game.Random.Float( 15, 30 );
				Take( _main );
			}
			return;
		}

		if ( _nextSpecial && _special.IsValid() && Suits( _special, distance ) && (_special is Sprayer || IsClear( enemy )) ) Take( _special );
		else if ( _nextThrow && distance is > ThrowMin and < ThrowMax && Movement?.IsMoving != true && _grenades.FirstOrDefault( item => item.IsValid() ) is { } grenade && IsClear( enemy ) )
		{
			_nextThrow = Game.Random.Float( 10, 25 );
			ThrowTarget = enemy.WorldPosition;
			Take( grenade );
			NpcVoice.Say( this, Voice, VoiceLine.Grenade, enemy );
		}
		else if ( Weapon == _main && _main.Clip1 == 0 && distance < SidearmRange && _sidearm is { IsValid: true, Clip1: > 0 } ) Take( _sidearm );
		else if ( Weapon == _sidearm && (_sidearm.Clip1 == 0 || distance > SidearmRange * 1.5f) ) Take( _main );

		static bool Suits( BaseCombatWeapon special, float distance ) => special switch
		{
			Launcher { Round: Launcher.RoundTypes.Explosive } => distance is > LaunchMin and < LaunchMax,
			Sprayer => distance < FlameMax,
			_ => false
		};
	}

	/// <summary>With a blade in hand they run up to the enemy before they swing.</summary>
	protected override Sandbox.Npcs.Schedules.BaseSchedule SelectSchedule()
	{
		if ( Patient.IsValid() )
		{
			if ( StillCares ) return GetSchedule<CareSchedule>();
			Patient = null;
		}
		var schedule = base.SelectSchedule();
		if ( schedule is Sandbox.Npcs.Schedules.CombatPatrolSchedule or Sandbox.Npcs.Schedules.CombatIdleSchedule or Sandbox.Npcs.Schedules.IdleSchedule )
		{
			Sandbox.Npcs.Schedules.BaseSchedule capture = null;
			SelectCapture( ref capture );
			if ( capture is not null ) return capture;
		}
		if ( Weapon is not Melee blade || schedule is not Sandbox.Npcs.Schedules.CombatEngageSchedule { Target: { } target } ) return schedule;
		Foe = target;
		bool InReach() => !target.IsValid() || blade.Reaches( EyePosition, target );
		if ( InReach() ) return schedule;
		var chase = GetSchedule<ChaseSchedule>();
		chase.Target = target;
		chase.Speed = Movement?.RunSpeed ?? 0;
		chase.InReach = false;
		chase.Reach = InReach;
		return chase;
	}

	/// <summary>The throw from a hand that lands a grenade on a spot, under the reduced gravity they fly with.</summary>
	internal Vector3 Toss( Vector3 from, Vector3 spot )
	{
		const float pace = 600, gravityScale = 0.4f;
		var time = Math.Max( from.Distance( spot ) / pace, 0.7f );
		return (spot - from) / time + Scene.PhysicsWorld.Gravity * -0.5f * gravityScale * time;
	}

	internal bool HasRoomToThrow()
	{
		if ( ThrowTarget is not { } spot ) return true;
		return !Scene.Trace.Sphere( 10, EyePosition, EyePosition + Toss( EyePosition, spot ).Normal * 150 ).IgnoreGameObjectHierarchy( GameObject ).WithoutTags( "trigger", "projectile", "ragdoll", "playerclip" ).Run().Hit;
	}

	/// <summary>Whether nobody friendly is near an enemy, nor in the way.</summary>
	bool IsClear( GameObject enemy ) => !Scene.GetAllComponents<BaseNpc>().Select( npc => npc.GameObject ).Concat( Scene.GetAllComponents<PlayerController>().Select( player => player.GameObject ) )
		.Any( friend => friend != GameObject && friend != enemy && (IsFriend( friend ) || friend.GetComponent<Soldier>().IsValid() && GetDisposition( friend ) == Disposition.Neutral)
			&& new Line( EyePosition, enemy.WorldPosition ).Distance( friend.WorldPosition + Vector3.Up * 40 ) is var aside
			&& (aside < 40 || friend.WorldPosition.Distance( enemy.WorldPosition ) < BlastRoom) );

	Outfit ChooseOutfit( string equipment )
	{
		if ( Loadouts is not { } loadouts || Renderer.GetComponent<MountedModel>( true ) is not { } body ) return null;
		var model = body.SpawnModel ?? body.ModelPath;
		Voice = Army?.Voice ?? Soldiers.VoiceOf( model );
		var outfit = Outfit.Choose( loadouts, Section, Role, model, [NameOf( Weapon ), equipment], masks: true );
		Clothes = Json.Serialize( outfit );
		return outfit;
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( Networking.IsHost && _nextChoice && Health > 0 )
		{
			_nextChoice = 0.25f;
			ChooseWeapon();
			Care();
			SeekFlag();
		}
		if ( Renderer.IsValid() && Renderer.Model is { IsError: false } model )
		{
			// The ragdoll they carry was made before their body had loaded, and would leave them standing when they die.
			if ( Health > 0 && model != _ragdolled && Renderer.GetComponent<ModelPhysics>( true ) is { } ragdoll )
			{
				_ragdolled = model;
				if ( ragdoll.Model != model ) ragdoll.Model = model;
			}
		}
		_dress.Update( Renderer, Army, Clothes );
	}

	/// <summary>What a swing of a blade triggers, on every machine.</summary>
	internal const string SwingTrigger = "melee_swing";
	internal TimeSince Swung { get; private set; } = 100;

	void OnTriggered( string name )
	{
		if ( name == SwingTrigger ) Swung = 0;
	}

	protected override void OnDestroy()
	{
		if ( Animation.IsValid() ) Animation.Triggered -= OnTriggered;
		base.OnDestroy();
	}

	/// <summary>
	/// The engine puts whoever sits in a vehicle out of it when it is deleted. Doing that to a soldier who is being deleted as well leaves their
	/// collision behind, where the next thing that spawns lands on it.
	/// </summary>
	public override void OnParentDestroy()
	{
		if ( !GameObject.IsDestroyed ) base.OnParentDestroy();
	}

	protected override void OnDamaged( Component.IDamageable.DamageEvent damage )
	{
		base.OnDamaged( damage );
		if ( Health < 1 || _nextFlinch > 0 || !Animation.IsValid() ) return;
		_nextFlinch = Game.Random.Float( 0.5f, 1 );
		Animation.Trigger( NpcFlinch.HitRegion( damage.DamageInfo ).Gesture switch
		{
			"ACT_GESTURE_FLINCH_HEAD" => "flinch_head",
			"ACT_GESTURE_FLINCH_STOMACH" => "flinch_stomach",
			"ACT_GESTURE_FLINCH_LEFTARM" => "flinch_arm_left",
			"ACT_GESTURE_FLINCH_RIGHTARM" => "flinch_arm_right",
			"ACT_GESTURE_FLINCH_LEFTLEG" => "flinch_leg_left",
			"ACT_GESTURE_FLINCH_RIGHTLEG" => "flinch_leg_right",
			_ => "flinch_chest"
		} );
	}
}
