namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The weapons that are fixed to an aircraft, one prefab for each. Whoever sits in the pilot's seat fires them.</summary>
	EntityDefinition[] AircraftArmaments =>
	[
		// The Cobra: two pods of 19 rockets under each wing.
		VehicleDefinition.CreateArmamentEntity( Ident, "arms_ah1",
			[new( Rockets( 76 ), "attack1", MirrorInPairs( new( 42, 49.4f, 40 ), new( 42, 73.5f, 44 ) ) )] ),
		// The Cayuse: the Cobra's minigun, on its left side.
		VehicleDefinition.CreateArmamentEntity( Ident, "arms_oh6",
			[new( M134Minigun( 2000 ), "attack1", new Vector3( 52, 42, 34 ) )],
			extraModel: $"{FlyableModels}/m134.mdl", extraModelPosition: new( 20, 42, 34 ) ),
		// The Skyraider: four 20 mm cannons with 200 rounds each, rockets and bombs.
		VehicleDefinition.CreateArmamentEntity( Ident, "arms_a1",
		[
			new( AircraftCannon( "20 mm cannons", 800, 20 ), "attack1", MirrorInPairs( new( 68, 117.4f, 67 ), new( 70, 100.7f, 65.3f ) ) ),
			new( Rockets( 12 ), "attack2", MirrorInPairs( new( 46, 124, 48 ), new( 46, 147, 50 ), new( 46, 169, 52 ) ) ),
			new( Bombs( 6 ), "Reload", MirrorInPairs( new Vector3( 20, 40, 14 ) ) )
		] ),
		// The Phantom: the gun pod on its middle, and bombs under its wings.
		VehicleDefinition.CreateArmamentEntity( Ident, "arms_f4",
		[
			new( AircraftCannon( "20 mm gun pod", 1200, 25 ), "attack1", new Vector3( 38, 0, 33.6f ) ),
			new( Bombs( 12 ), "attack2", MirrorInPairs( new Vector3( -28.8f, 76.5f, 24 ) ) )
		] )
	];

	/// <summary>Points on the left of an aircraft, each followed by its mirror image on the right.</summary>
	static Vector3[] MirrorInPairs( params Vector3[] left ) => [.. left.SelectMany( point => new[] { point, point.WithY( -point.y ) } )];

	/// <summary>The left one of the Cobra's miniguns on its own.</summary>
	static AircraftShape MinigunShape => new()
	{
		Airframe = BareAirframe with
		{
			Path = $"{FlyableModels}/m134.mdl",
			Pieces = [new( CobraModel, IsSolid: false ) { IncludedBoxes = [CobraChinGunBoxes[0] + -MinigunOrigin] }],
			Yaw = -90,
			Offset = -MinigunOrigin,
			Mass = 30
		},

		SpinningParts = []
	};

	/// <summary>The point of the Cobra that is the origin of the minigun's own model.</summary>
	static readonly Vector3 MinigunOrigin = new( 152, 9.4f, 25.5f );

	/// <summary>A bomb from under the Phantom's wing on its own.</summary>
	static AircraftShape BombShape => new()
	{
		Airframe = BareAirframe with
		{
			Path = $"{FlyableModels}/mk82.mdl",
			Pieces =
			[
				new( PhantomModel, IsSolid: false )
				{
					IncludedBoxes = [Box( new( -61, 69.5f, 33.3f ), new( 3.2f, 83.4f, 47.3f ) ) + -BombOrigin]
				}
			],
			Offset = new Vector3( 0, 0, 0.47f ) - BombOrigin,
			Mass = 241
		},

		SpinningParts = []
	};

	/// <summary>The point of the Phantom that is the origin of the bomb's own model.</summary>
	static readonly Vector3 BombOrigin = new( -28.8f, 76.45f, 40.3f );

	/// <summary>The M134, which fires as fast as the game's own does. Real ones fire two to four thousand rounds a minute.</summary>
	static VehicleDefinition.GunDefinition M134Minigun( int rounds ) =>
		new( "M134 minigun", null, "vietnam_muzzleflash_machinegun_type4_tp" )
		{
			LoopSound = "Weapon_Turrets_M134.SingleLoop",
			Capacity = rounds, RoundsPerLoad = rounds, ReloadTime = 5, FireRate = 20,
			Damage = 55, Spread = 0.012f
		};

	/// <summary>A 20 mm cannon. Its shells burst too weakly for a blast of their own, so each only hits hard.</summary>
	static VehicleDefinition.GunDefinition AircraftCannon( string title, int rounds, float rate ) =>
		new( title, "Weapon_Turrets_DSHK.Single", "vietnam_muzzleflash_machinegun_type4_tp" )
		{
			Capacity = rounds, RoundsPerLoad = rounds, ReloadTime = 5, FireRate = rate,
			Damage = 130, Spread = 0.003f
		};

	/// <summary>The 70 mm rockets. One does what a rocket of the game's M202 does. The speed is an estimate.</summary>
	static VehicleDefinition.GunDefinition Rockets( int count ) => new( "70 mm rockets", "Weapon_M202.Single", null )
	{
		Capacity = count, RoundsPerLoad = count, ReloadTime = 10, FireRate = 6,
		Damage = 250, BlastRadius = 384, ShellSpeed = 600, ShellsFall = false, PiercingDamage = 500, Spread = 0.006f,
		ShellModel = "models/weapons/shells/m202_rocket.mdl", ShellTrail = "rpg_missile_trail", ExplosionType = "rpgrocket"
	};

	/// <summary>Bombs of 500 lb. What one does is an estimate, and much less than the real one.</summary>
	static VehicleDefinition.GunDefinition Bombs( int count ) => new( "Mk 82 bombs", null, null )
	{
		Capacity = count, RoundsPerLoad = count, ReloadTime = 10, FireRate = 4,
		Damage = 600, BlastRadius = 1100, ShellSpeed = 0, PiercingDamage = 2000,
		ShellModel = $"{FlyableModels}/mk82.mdl", ExplosionType = "artillery"
	};
}
