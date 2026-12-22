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

	// What was chosen, by the names the game's files give it, for every machine to put on its own copy.
	[Sync( SyncFlags.FromHost )] public string Uniform { get; private set; }
	[Sync( SyncFlags.FromHost )] public string Hat { get; private set; }
	[Sync( SyncFlags.FromHost )] public string Hair { get; private set; }
	[Sync( SyncFlags.FromHost )] public int HairColor { get; private set; }
	[Sync( SyncFlags.FromHost )] public int Equipment { get; private set; }
	/// <summary>Which glasses, or -1 for none.</summary>
	[Sync( SyncFlags.FromHost )] public int Glasses { get; private set; } = -1;
	[Sync( SyncFlags.FromHost )] public int Jacket { get; private set; }
	[Sync( SyncFlags.FromHost )] public int Trousers { get; private set; }
	[Sync( SyncFlags.FromHost )] public int Gloves { get; private set; }
	[Sync( SyncFlags.FromHost )] public string Paint { get; private set; }
	[Sync( SyncFlags.FromHost )] public bool Masked { get; private set; }

	// The game's own chances, from the defaults of its vietnam_loadout_random_* settings.
	const float GlovesChance = 0.33f, HairChance = 0.33f, JacketChance = 0.5f, TrousersChance = 0.33f;
	// And those that MCV's developers asked for.
	const float BeardChance = 0.25f, GlassesChance = 0.15f, MaskChance = 0.1f, PaintChance = 0.1f, VestChance = 0.2f;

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

	Model _dressed, _ragdolled;
	readonly List<GameObject> _worn = [];
	readonly List<(SkinnedModelRenderer Renderer, int Skin, int Part)> _fitting = [];
	TimeUntil _nextFlinch;

	Loadouts Loadouts => (Renderer?.GetComponent<MountedModel>( true )?.SourceMount as MilitaryConflictVietnam)?.LoadoutsOf( Army );

	protected override void OnStart()
	{
		// SpawnChoice goes first, so the soldier already has a face and a weapon.
		var equips = Networking.IsHost && Uniform is null;
		if ( equips && string.IsNullOrEmpty( Role ) )
		{
			Role = Loadouts?.RoleWith( Section, NameOf( Weapon ) ) ?? Loadouts.Roles[0];
			Medic = Role == "medic";
		}
		var slots = equips && Loadouts is { } loadouts ? loadouts.Choose( Section, Role ) : default;
		if ( equips ) ChooseOutfit( slots.Equipment );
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
		var mask = Masked ? Give( Loadouts?.GasMask( Section, Role ) ) as GasMask : null;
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
		if ( schedule is Sandbox.Npcs.Schedules.CombatPatrolSchedule or Sandbox.Npcs.Schedules.CombatIdleSchedule or Sandbox.Npcs.Schedules.IdleSchedule && (StillCaptures || FindFlag()) )
			return GetSchedule<CaptureSchedule>();
		if ( Weapon is not Melee blade || schedule is not Sandbox.Npcs.Schedules.CombatEngageSchedule { Target: { } target } ) return schedule;
		Foe = target;
		bool InReach() => !target.IsValid() || blade.Reaches( this, target );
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
		.Any( friend => friend != GameObject && friend != enemy && IsFriend( friend )
			&& new Line( EyePosition, enemy.WorldPosition ).Distance( friend.WorldPosition + Vector3.Up * 40 ) is var aside
			&& (aside < 40 || friend.WorldPosition.Distance( enemy.WorldPosition ) < BlastRoom) );

	void ChooseOutfit( string equipment )
	{
		if ( Loadouts is not { } loadouts || Renderer.GetComponent<MountedModel>( true ) is not { } body ) return;
		var model = body.SpawnModel ?? body.ModelPath;
		var character = Soldiers.CharacterOf( model );
		Voice = Army?.Voice ?? Soldiers.VoiceOf( model );

		var uniforms = loadouts.Uniforms( Section, Role, character );
		Uniform = uniforms.Length > 0 ? Game.Random.FromArray( uniforms ) : "";
		Hat = loadouts.ChooseHat( Section, Role, character, Uniform );
		// A gas mask would show through hair and anything softer than a helmet.
		Masked = loadouts.GasMask( Section, Role ) is not null && Game.Random.Float() < MaskChance;
		if ( Masked && !Soldiers.IsHelmet( Hat ) ) Hat = null;
		Hair = loadouts.ChooseHair( Section, character, Game.Random.Float() < BeardChance, Hat is null && !Masked && Game.Random.Float() < HairChance );
		if ( Hair is not null ) HairColor = Game.Random.Int( 0, loadouts.HairColors( Section, Hair ) - 1 );
		if ( Game.Random.Float() < GlassesChance ) Glasses = Game.Random.Int( 0, 1 );
		if ( Game.Random.Float() < PaintChance ) Paint = loadouts.ChoosePaint( Section );
		// Zero is the usual one. Any other roll picks from the rest, however many the soldier's model turns out to have.
		Jacket = Other( JacketChance );
		Trousers = Other( TrousersChance );
		Gloves = Other( GlovesChance );
		Equipment = loadouts.Equipment( Section, Role, [NameOf( Weapon ), equipment], Game.Random.Float() < VestChance );

		static int Other( float chance ) => Game.Random.Float() < chance ? Game.Random.Int( 1, 1000 ) : 0;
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
			if ( Uniform is not null && model != _dressed ) Dress( model );
		}
		for ( var i = _fitting.Count - 1; i >= 0; i-- )
		{
			var (worn, skin, part) = _fitting[i];
			if ( worn.IsValid() && worn.Model is not { IsError: false } ) continue;
			_fitting.RemoveAt( i );
			if ( !worn.IsValid() ) continue;
			Soldiers.SetSkin( worn, skin );
			if ( worn.Model.Parts.All.FirstOrDefault() is { } choices && part < choices.Choices.Count ) worn.SetBodyGroup( choices.Name, part );
		}
	}

	void Dress( Model model )
	{
		if ( Loadouts is not { } loadouts ) return;
		_dressed = model;
		// The body can change after it was first dressed, when the face that was chosen takes longer to load.
		foreach ( var item in _worn ) item.Destroy();
		_worn.Clear();
		_fitting.Clear();
		Soldiers.SetSkin( Renderer, loadouts.UniformSkin( Section, Uniform ) );
		Choose( "equipment", Equipment );
		Other( "cloth_top", Jacket );
		Other( "cloth_bottom", Trousers );
		Other( "gloves", Gloves );
		if ( !string.IsNullOrEmpty( Hat ) ) Wear( loadouts.Hat( Section, Hat ), Math.Max( loadouts.HatSkin( Section, Hat, Uniform ), 0 ), 0 );
		if ( !string.IsNullOrEmpty( Hair ) && loadouts.Hair( Section, Hair ) is { } hair ) Wear( hair.Model, HairColor, hair.Part );
		if ( Glasses >= 0 ) Wear( loadouts.Glasses( Section ), Glasses, 0 );
		if ( Masked ) Wear( $"models/player/hats/gasmask_{Section.ToLowerInvariant()}.mdl", 0, 0 );
		if ( !string.IsNullOrEmpty( Paint ) && Renderer.GetComponent<MountedModel>( true )?.SourceMount is MilitaryConflictVietnam mount )
			for ( var i = 0; i < Renderer.Materials.Count; i++ )
				Renderer.Materials.SetOverride( i, mount.PaintedHead( Renderer.Materials.GetOriginal( i ), Section, Paint ) );

		// The first choice of a part is the usual one, and the roll picks from the rest.
		void Other( string part, int roll )
		{
			if ( roll > 0 && SoldierParts.Find( model, part )?.Choices.Count is > 1 and var count ) Choose( part, 1 + roll % (count - 1) );
		}
		void Choose( string part, int choice )
		{
			if ( SoldierParts.Find( model, part ) is { } choices && choice < choices.Choices.Count ) Renderer.SetBodyGroup( choices.Index, choice );
		}
	}

	/// <summary>Puts a model on the soldier's own bones. It stays on the body when they fall.</summary>
	void Wear( string path, int skin, int part )
	{
		if ( string.IsNullOrEmpty( path ) ) return;
		var item = new GameObject( Renderer.GameObject, false, System.IO.Path.GetFileNameWithoutExtension( path ) ) { NetworkMode = NetworkMode.Never };
		item.Flags |= GameObjectFlags.NotSaved;
		var renderer = item.AddComponent<SkinnedModelRenderer>();
		renderer.UseAnimGraph = false;
		renderer.BoneMergeTarget = Renderer;
		var mounted = item.AddComponent<MountedModel>();
		mounted.MountName = MountContent.Of( GameObject );
		mounted.ModelPath = path;
		mounted.Renderer = renderer;
		item.Enabled = true;
		_worn.Add( item );
		_fitting.Add( (renderer, skin, part) );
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
