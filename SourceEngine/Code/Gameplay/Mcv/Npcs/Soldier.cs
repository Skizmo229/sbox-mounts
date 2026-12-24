using System;
using Sandbox.Npcs;
using Sandbox.Npcs.Schedules;

namespace Source1.Mcv;

/// <summary>
/// A soldier of one of the six classes, with a random loadout that the game allows them: something for every slot of their
/// class, a uniform, a hat that goes with it, and the gear for what they carry. This file has what they carry and how they
/// fight with it. The other files are on whom they fight (Soldier.Sides.cs), their medical and ammunition boxes
/// (Soldier.Supplies.cs) and capture flags (Soldier.Flags.cs).
/// </summary>
[Title( "MCV Soldier" )]
[Category( "Military Conflict: Vietnam" )]
public sealed partial class Soldier : CombatNpc
{
	/// <summary>The army that the soldier belongs to: US or VC, or WW2_US, WW2_GER or WW2_SOV.</summary>
	[Property] public string Side { get; set; }
	/// <summary>The soldier's class. Empty for a soldier who takes a class that has the weapon they come with.</summary>
	[Property] public string Role { get; set; }
	/// <summary>The army, or null if <see cref="Side"/> names none.</summary>
	internal Army Army => Army.Of( Side );
	/// <summary>The name of the army's part in its loadout file.</summary>
	string Section => Army?.Section;

	/// <summary>
	/// What the soldier wears, as an <see cref="Outfit"/> in JSON. Every machine dresses its own copy of the soldier from this.
	/// </summary>
	[Sync( SyncFlags.FromHost )] public string Clothes { get; private set; }

	// In inches: from how near to how far they throw grenades, from how near to how far they use a launcher, and how far a flame reaches.
	const float ThrowMin = 320, ThrowMax = 1100, LaunchMin = 500, LaunchMax = 3000, FlameMax = 400;
	// In inches: how near an enemy must be to draw the sidearm rather than reload, and how far their own side must be from a blast.
	const float SidearmRange = 600, BlastRoom = 350;
	// In inches: how near an enemy must come for the blade, and how far they may get before it is put away.
	const float BladeRange = 130, BladeChase = 260;
	/// <summary>How likely a soldier with a loaded gun is to draw the blade when an enemy comes near.</summary>
	const float BladeChance = 0.35f;
	/// <summary>Seconds that a soldier waits for a chance to throw the grenade in hand.</summary>
	const int GrenadePatience = 6;

	// The main weapon, the sidearm, and the class's equipment, such as a rocket launcher, a flamethrower or a box.
	BaseCombatWeapon _main, _sidearm, _special;
	Melee _blade;
	readonly List<GrenadeWeapon> _grenades = [];
	// When the soldier may next choose a weapon, throw a grenade, use the equipment and draw the blade.
	TimeUntil _nextChoice, _nextThrow, _nextSpecial, _nextBlade;
	// Since the weapon in hand was taken out, and since the soldier last saw an enemy.
	TimeSince _drawn, _sawEnemy = 100;

	/// <summary>Where the grenade in hand is meant to land.</summary>
	internal Vector3? ThrowTarget { get; private set; }
	/// <summary>The script names of everything that the soldier was given.</summary>
	internal string[] Carried { get; private set; } = [];

	/// <summary>The enemy whom the soldier goes for with a blade.</summary>
	internal GameObject Foe { get; private set; }

	/// <summary>The body whose model the ragdoll was last set to.</summary>
	Model _ragdolled;
	readonly SoldierDress _dress = new();
	TimeUntil _nextFlinch;

	/// <summary>What the soldier's army can carry and wear, or null if the game's files can't be read.</summary>
	Loadouts Loadouts => (Renderer?.GetComponent<MountedModel>( true )?.SourceMount as MilitaryConflictVietnam)?.LoadoutsOf( Army );

	protected override void OnStart()
	{
		// SpawnChoice ran before this, so the soldier already has a face and a main weapon.
		var equips = Networking.IsHost && Clothes is null;
		if ( equips && string.IsNullOrEmpty( Role ) )
		{
			// A soldier of the Second World War has no class yet, and gets one that has their weapon.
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
		Carried = [.. new[] { _main, _sidearm, _special, _blade, mask }.Concat( _grenades )
			.Where( item => item.IsValid() ).Select( NameOf )];
		Take( _main );
		if ( mask.IsValid() ) mask.Worn = true;
		_nextThrow = Game.Random.Float( 2, 12 );
		_nextSpecial = Game.Random.Float( 2, 8 );
	}

	/// <summary>The name of a weapon's script, which is also that of its prefab without "weapon_".</summary>
	static string NameOf( BaseCombatWeapon weapon ) =>
		$"weapon_{System.IO.Path.GetFileNameWithoutExtension( weapon?.GameObject.PrefabInstanceSource ?? "" )}";

	/// <summary>Puts the weapon of a script into the soldier's inventory. Null if there is no such weapon.</summary>
	BaseCombatWeapon Give( string name )
	{
		if ( name is null ) return null;
		return GameObject.GetPrefab( Loadouts.PrefabPath( MountContent.Of( GameObject ), name ) ) is { } prefab
			? Inventory.Pickup( prefab ) as BaseCombatWeapon : null;
	}

	/// <summary>Takes a weapon into the hands, if it isn't there already.</summary>
	void Take( BaseCombatWeapon weapon )
	{
		if ( !weapon.IsValid() || Weapon == weapon ) return;
		Inventory.Switch( weapon );
		_drawn = 0;
	}

	/// <summary>
	/// Chooses what to fight with, four times a second. The soldier now and then throws a grenade or uses a launcher where no friend is
	/// near, draws the sidearm if the main weapon runs empty close to the enemy, and attacks an enemy within arm's reach with the blade.
	/// </summary>
	void ChooseWeapon()
	{
		if ( !_main.IsValid() || !Weapon.IsValid() || Action is not null ) return;
		var enemy = Senses.FindBestTarget();
		if ( enemy.IsValid() ) _sawEnemy = 0;
		else if ( Patient.IsValid() ) return;
		if ( Weapon is GrenadeWeapon && enemy.IsValid() && _drawn < GrenadePatience )
		{
			ThrowTarget = enemy.WorldPosition;
			return;
		}
		if ( !enemy.IsValid() )
		{
			if ( Weapon is not GrenadeWeapon || _drawn > GrenadePatience ) Take( _main );
			return;
		}

		// There was no chance to throw this grenade.
		if ( Weapon is GrenadeWeapon )
		{
			Take( _main );
			return;
		}

		var distance = WorldPosition.Distance( enemy.WorldPosition );
		if ( ChooseBlade( distance ) ) return;
		if ( Weapon == _special && _special.IsValid() ) CheckSpecial( distance );
		else ChooseGunOrGrenade( enemy, distance );
	}

	/// <summary>
	/// Draws the blade for an enemy who comes near, and puts it away when they get too far. True if that settles what to hold.
	/// </summary>
	bool ChooseBlade( float distance )
	{
		if ( Weapon == _blade )
		{
			// The soldier can't reach this enemy, who may be behind a fence or up a ladder, and shoots them instead.
			var isStuck = _drawn > 4 && Swung > 4;
			if ( distance <= BladeChase && _drawn < 12 && !isStuck ) return true;
			if ( isStuck ) _nextBlade = 10;
			Take( _main );
			return true;
		}
		if ( !_blade.IsValid() || distance >= BladeRange || !_nextBlade ) return false;
		_nextBlade = 3;
		if ( Weapon.Clip1 != 0 && !Weapon.IsReloading && Game.Random.Float() >= BladeChance ) return false;
		Take( _blade );
		return true;
	}

	/// <summary>
	/// Goes back to the main weapon when the launcher or flamethrower in hand is empty, was used for a while, or doesn't suit the distance.
	/// </summary>
	void CheckSpecial( float distance )
	{
		if ( _drawn > 5 || _special is Launcher { Clip1: 0 } && _drawn > 1 || !Suits( _special, distance * 0.8f ) )
		{
			_nextSpecial = Game.Random.Float( 15, 30 );
			Take( _main );
		}
	}

	/// <summary>Chooses between the equipment, a grenade, the main weapon and the sidearm.</summary>
	void ChooseGunOrGrenade( GameObject enemy, float distance )
	{
		if ( _nextSpecial && _special.IsValid() && Suits( _special, distance ) && (_special is Sprayer || IsClear( enemy )) )
		{
			Take( _special );
		}
		else if ( _nextThrow && distance is > ThrowMin and < ThrowMax && Movement?.IsMoving != true
			&& _grenades.FirstOrDefault( item => item.IsValid() ) is { } grenade && IsClear( enemy ) )
		{
			_nextThrow = Game.Random.Float( 10, 25 );
			ThrowTarget = enemy.WorldPosition;
			Take( grenade );
			NpcVoice.Say( this, Voice, VoiceLine.Grenade, enemy );
		}
		else if ( Weapon == _main && _main.Clip1 == 0 && distance < SidearmRange && _sidearm is { IsValid: true, Clip1: > 0 } )
		{
			Take( _sidearm );
		}
		else if ( Weapon == _sidearm && (_sidearm.Clip1 == 0 || distance > SidearmRange * 1.5f) )
		{
			Take( _main );
		}
	}

	/// <summary>Whether a launcher or flamethrower is of use at this distance. Other equipment isn't fought with.</summary>
	static bool Suits( BaseCombatWeapon special, float distance ) => special switch
	{
		Launcher { Round: Launcher.RoundTypes.Explosive } => distance is > LaunchMin and < LaunchMax,
		Sprayer => distance < FlameMax,
		_ => false
	};

	/// <summary>
	/// Looks after a patient first, goes to a flag when there is nothing else to do, and with a blade in
	/// hand runs up to the enemy to swing it.
	/// </summary>
	protected override BaseSchedule SelectSchedule()
	{
		if ( Patient.IsValid() )
		{
			if ( StillCares ) return GetSchedule<CareSchedule>();
			Patient = null;
		}
		var schedule = base.SelectSchedule();
		if ( schedule is CombatPatrolSchedule or CombatIdleSchedule or IdleSchedule )
		{
			BaseSchedule capture = null;
			SelectCapture( ref capture );
			if ( capture is not null ) return capture;
		}
		if ( Weapon is not Melee blade || schedule is not CombatEngageSchedule { Target: { } target } ) return schedule;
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

	/// <summary>
	/// The velocity to throw a grenade with, so that it lands on a spot, under the reduced gravity that grenades fly with.
	/// </summary>
	internal Vector3 Toss( Vector3 from, Vector3 spot )
	{
		// In inches a second.
		const float pace = 600, gravityScale = 0.4f;
		var time = Math.Max( from.Distance( spot ) / pace, 0.7f );
		return (spot - from) / time + Scene.PhysicsWorld.Gravity * -0.5f * gravityScale * time;
	}

	/// <summary>Whether nothing solid is close in front of the soldier in the direction of the throw.</summary>
	internal bool HasRoomToThrow()
	{
		if ( ThrowTarget is not { } spot ) return true;
		return !Scene.Trace.Sphere( 10, EyePosition, EyePosition + Toss( EyePosition, spot ).Normal * 150 )
			.IgnoreGameObjectHierarchy( GameObject ).WithoutTags( "trigger", "projectile", "ragdoll", "playerclip" ).Run().Hit;
	}

	/// <summary>Whether nobody of the soldier's side is near an enemy, nor in the way of a shot at them.</summary>
	bool IsClear( GameObject enemy )
	{
		var people = Scene.GetAllComponents<BaseNpc>().Select( npc => npc.GameObject )
			.Concat( Scene.GetAllComponents<PlayerController>().Select( player => player.GameObject ) );
		return !people.Any( IsFriendInDanger );

		bool IsFriendInDanger( GameObject person )
		{
			if ( person == GameObject || person == enemy ) return false;
			if ( !IsFriend( person ) && !(person.GetComponent<Soldier>().IsValid() && GetDisposition( person ) == Disposition.Neutral) )
				return false;
			var fromLine = new Line( EyePosition, enemy.WorldPosition ).Distance( person.WorldPosition + Vector3.Up * 40 );
			return fromLine < 40 || person.WorldPosition.Distance( enemy.WorldPosition ) < BlastRoom;
		}
	}

	/// <summary>Picks the soldier's voice and clothes. Null if the body or the game's files aren't there.</summary>
	/// <param name="equipment">The script name of the class's equipment, which the soldier may have gear for.</param>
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
			// The soldier's ragdoll component was made before the body's model had loaded. Without the model it
			// would leave a standing body on death.
			if ( Health > 0 && model != _ragdolled && Renderer.GetComponent<ModelPhysics>( true ) is { } ragdoll )
			{
				_ragdolled = model;
				if ( ragdoll.Model != model ) ragdoll.Model = model;
			}
		}
		_dress.Update( Renderer, Army, Clothes );
	}

	/// <summary>The name of the event that a swing of a blade triggers on every machine.</summary>
	internal const string SwingTrigger = "melee_swing";
	/// <summary>Time since the last swing of the blade.</summary>
	internal TimeSince Swung { get; private set; } = 100;

	/// <summary>Notes the time of a swing. Runs on every machine.</summary>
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
	/// The engine takes whoever sits in a vehicle out of it when the vehicle is deleted. For a soldier who is being deleted too, that would
	/// leave their collision behind, and the next thing that spawns would land on it.
	/// </summary>
	public override void OnParentDestroy()
	{
		if ( !GameObject.IsDestroyed ) base.OnParentDestroy();
	}

	/// <summary>Plays a flinch for the part of the body that was hit, now and then.</summary>
	protected override void OnDamaged( Component.IDamageable.DamageEvent damage )
	{
		base.OnDamaged( damage );
		if ( Health < 1 || _nextFlinch > 0 || !Animation.IsValid() ) return;
		_nextFlinch = Game.Random.Float( 0.5f, 1 );
		Animation.Trigger( $"flinch_{Characters.HitPart( damage.DamageInfo )}" );
	}
}
