namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The M2 Browning, the .50 caliber machine gun, with the belt that comes out of its box.</summary>
	static readonly TripodGun TripodBrowning = new( "models/weapons/w_m2browning.mdl",
		["Barrel", "Bullet", "Bullet0", "Bullet1", "Bullet2", "Bullet3", "Bullet4", "Bullet5"],
		new( -0.83f, 0.93f, 13.33f ) )
	{
		BeltBones = ["Bullet5", "Bullet4", "Bullet3", "Bullet2", "Bullet1", "Bullet0", "Bullet"],
		ForkBone = "BarrelRotate",
		Muzzle = new( -0.83f, -43.3f, 17.77f ),
		LeftHand = new( 1.2f, 20.3f, 17.8f ),
		RightHand = new( -2.8f, 20.3f, 17.8f ),
		Ejector = new( -2.5f, 4, 15 )
	};

	/// <summary>The DShK, the 12.7 mm machine gun.</summary>
	static readonly TripodGun TripodDshk = new( "models/weapons/w_dshk.mdl",
		["Barrel", "Bullet1", "Bullet2", "Bullet3", "Bullet4", "Bullet5"],
		new( -0.83f, 24.3f, 18.79f ) )
	{
		BeltBones = ["Bullet5", "Bullet4", "Bullet3", "Bullet2", "Bullet1"],
		ExcludedMaterial = "dshk_tripod",
		Muzzle = new( -0.83f, -40.1f, 18.79f ),
		LeftHand = new( 0.95f, 22.2f, 18.2f ),
		RightHand = new( -2.65f, 22.2f, 18.2f ),
		Ejector = new( -3, 8, 17 )
	};

	/// <summary>
	/// The M40, the 106 mm recoilless rifle. Its gunner's hands are on its elevation wheel and on the bracket of its sight.
	/// </summary>
	static readonly TripodGun TripodRecoilless = new( "models/weapons/w_m40rr.mdl", ["Barrel", "Exhaust"], new( 0.08f, 12.47f, 28.09f ) )
	{
		Muzzle = new( 0.08f, -96.6f, 32 ),
		LeftHand = new( 7, 4.8f, 39 ),
		RightHand = new( 7.1f, 14.6f, 24.4f )
	};

	/// <summary>The material of every .50 that the game made with a vehicle. Nothing else on those vehicles has it.</summary>
	const string BuiltInBrowningMaterial = "m113_gun";

	/// <summary>The .50 cal M2. Damage, rate of fire and spread are the game's own, and the loading time is an estimate.</summary>
	static VehicleDefinition.GunDefinition BrowningMachineGun( int rounds ) =>
		new( ".50 cal machine gun", "Weapon_Turrets_M2Browning.Single", "vietnam_turrets_muzzleflash_dshk" )
		{
			Casings = "vietnam_weaponeffect_shelleject_side_mg_m2b",
			Capacity = rounds, RoundsPerLoad = 100, ReloadTime = 6, FireRate = 8,
			Damage = 55, Spread = 0.0025f, RecoilImpulse = 55
		};

	/// <summary>
	/// The 7.62 mm M60. Damage, rate of fire, tracers and its belts of 100 rounds are the game's own, and the loading time is an estimate.
	/// </summary>
	static VehicleDefinition.GunDefinition M60MachineGun( int rounds ) =>
		new( "M60 machine gun", "Weapon_M60.Single", "vietnam_muzzleflash_machinegun_type4_tp" )
		{
			Casings = "vietnam_weaponeffect_shelleject_side_mg_m60", Tracer = "vietnam_tracer_machinegun_primary",
			Capacity = rounds, RoundsPerLoad = 100, ReloadTime = 5, FireRate = 10,
			Damage = 45, Spread = 0.004f, RecoilImpulse = 20
		};

	/// <summary>The 7.62 mm machine gun of Soviet vehicles, with the damage, the sound and the green tracers of the game's PK.</summary>
	static VehicleDefinition.GunDefinition PkMachineGun( int rounds ) =>
		new( "7.62 mm machine gun", "Weapon_PK.Single", "vietnam_turrets_muzzleflash_dshk" )
		{
			Tracer = "vietnam_tracer_machinegun_green_primary",
			Capacity = rounds, RoundsPerLoad = 250, ReloadTime = 8,
			Damage = 45, Spread = 0.002f
		};

	/// <summary>The 12.7 mm machine gun on the roofs of Soviet and Chinese vehicles.</summary>
	static VehicleDefinition.GunDefinition DshkMachineGun( int rounds ) =>
		new( "12.7 mm machine gun", "Weapon_Turrets_DSHK.Single", "vietnam_turrets_muzzleflash_dshk" )
		{
			Capacity = rounds, RoundsPerLoad = 50, ReloadTime = 5, FireRate = 8,
			Damage = 55, Spread = 0.0025f
		};

	/// <summary>
	/// A gun of 76 mm or more, which loads one shell at a time. The game has none, so it has the sounds, the flash and the shell of the
	/// recoilless rifle. The definition adds the blast, the shell's speed and the recoil.
	/// </summary>
	static VehicleDefinition.GunDefinition Cannon( string title, int capacity, float reloadTime, float damage ) =>
		new( title, "Weapon_Turrets_M40RR.Single", "vietnam_turrets_muzzleflash_recoilless" )
		{
			LoadSound = "Weapon_Foley_Turrets_M40RR.Cycle",
			Capacity = capacity, ReloadTime = reloadTime,
			Damage = damage,
			ShellModel = "models/weapons/shells/m40rr_shell.mdl", ExplosionType = "artillery"
		};

	/// <summary>The 106 mm recoilless rifle, whose shells leave it at 503 m/s.</summary>
	static VehicleDefinition.GunDefinition RecoillessRifle( string title, int capacity, float reloadTime ) =>
		new( title, "Weapon_Turrets_M40RR.Single", "vietnam_turrets_muzzleflash_recoilless" )
		{
			LoadSound = "Weapon_Foley_Turrets_M40RR.Cycle",
			Capacity = capacity, ReloadTime = reloadTime,
			Damage = 250, BlastRadius = 384, ShellSpeed = 503, ShellsFall = false, PiercingDamage = 1400,
			ShellModel = "models/weapons/shells/m40rr_shell.mdl", ExplosionType = "rpgrocket"
		};

	/// <summary>A flamethrower, which burns fuel by the gallon.</summary>
	/// <param name="reach">How far its flame reaches, in inches.</param>
	static VehicleDefinition.GunDefinition FlameGun( int gallons, float gallonsPerSecond, float reach ) =>
		new( "Flame gun", "Weapon_M9A1.Primary_Fire_Start", "lpo50_flame" )
		{
			LoopSound = "Weapon_M9A1.Primary_Fire_Loop", StopSound = "Weapon_M9A1.Primary_Fire_Stop",
			Capacity = gallons, RoundsPerLoad = gallons, ReloadTime = 5, FireRate = gallonsPerSecond,
			Damage = 60, FlameReach = reach
		};
}
