using Source1.Mcv;

namespace Source1.Mcv;

/// <summary>
/// The guns that several vehicles share. The game has better guns on tripods than the ones that are made with its vehicles, so those go on
/// the vehicles in place of the plainer ones.
/// </summary>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>
	/// One of the game's guns without its tripod. Places are as the gun's model file has them, where the gun points along -y.
	/// </summary>
	/// <param name="Path">The gun's model file.</param>
	/// <param name="Bones">The bones of what goes up and down.</param>
	/// <param name="Point">The point by which the gun is put on a vehicle: the middle of its pins, or the end of its grips at the height of
	/// its barrel.</param>
	sealed record TripodGun( string Path, string[] Bones, Vector3 Point )
	{
		public string Without { get; init; }
		/// <summary>
		/// The bones that the rounds of the belt hang from, starting at the gun. Null for a gun whose firing clip doesn't move them.
		/// </summary>
		public string[] Belt { get; init; }
		/// <summary>The bone of the fork that holds the gun's pins. The fork turns with the gun, but doesn't go up and down.</summary>
		public string Fork { get; init; }
		public required Vector3 Muzzle { get; init; }
		public required Vector3 LeftHand { get; init; }
		public required Vector3 RightHand { get; init; }
		/// <summary>Where the gun's empty cases come out.</summary>
		public Vector3 Ejector { get; init; }

		/// <summary>
		/// The gun on a vehicle while it points ahead, with its <c>Point</c> at the given place, and made bigger by the scale.
		/// </summary>
		public PlacedGun On( float x, float y, float z, float scale = 1 ) => new( this, new( x, y, z ), scale );
	}

	/// <summary>One of the guns where it is on a vehicle, while it points ahead.</summary>
	sealed record PlacedGun( TripodGun Gun, Vector3 Place, float Scale )
	{
		/// <summary>Where a point of the gun's file is on the vehicle.</summary>
		Vector3 At( Vector3 point ) => Place + Rotation.FromYaw( 90 ) * (point - Gun.Point) * Scale;

		public Vector3 Muzzle => At( Gun.Muzzle );
		public Vector3 LeftHand => At( Gun.LeftHand );
		public Vector3 RightHand => At( Gun.RightHand );
		public Vector3 Ejector => At( Gun.Ejector );

		/// <summary>What goes up and down of the gun.</summary>
		/// <param name="facing">Which way the vehicle's model has the gun, in degrees to the left of ahead.</param>
		/// <param name="axis">What the gun turns on. It is turned to face that way about this.</param>
		public VehicleShape.Piece Tilting( float facing = 0, Vector3 axis = default ) => Piece( Gun.Bones, facing, axis );
		/// <summary>The gun's fork, which only turns. A facing and an axis work as for <see cref="Tilting"/>.</summary>
		public VehicleShape.Piece Turning( float facing = 0, Vector3 axis = default ) => Piece( [Gun.Fork], facing, axis );

		VehicleShape.Piece Piece( string[] bones, float facing, Vector3 axis ) =>
			new( Gun.Path, 90 + facing, false, axis + Rotation.FromYaw( facing ) * (At( Vector3.Zero ) - axis),
				Scale: Vector3.One * Scale, Bones: bones )
			{
				Without = Gun.Without,
				Belt = bones == Gun.Bones ? Gun.Belt : null
			};
	}

	/// <summary>The M2 Browning, the .50 caliber machine gun, with the belt that comes out of its box.</summary>
	static readonly TripodGun Browning50 = new( "models/weapons/w_m2browning.mdl",
		["Barrel", "Bullet", "Bullet0", "Bullet1", "Bullet2", "Bullet3", "Bullet4", "Bullet5"],
		new( -0.83f, 0.93f, 13.33f ) )
	{
		Belt = ["Bullet5", "Bullet4", "Bullet3", "Bullet2", "Bullet1", "Bullet0", "Bullet"],
		Fork = "BarrelRotate",
		Muzzle = new( -0.83f, -43.3f, 17.77f ),
		LeftHand = new( 1.2f, 20.3f, 17.8f ),
		RightHand = new( -2.8f, 20.3f, 17.8f ),
		Ejector = new( -2.5f, 4, 15 )
	};

	/// <summary>The DShK, the 12.7 mm machine gun.</summary>
	static readonly TripodGun Dshk = new( "models/weapons/w_dshk.mdl",
		["Barrel", "Bullet1", "Bullet2", "Bullet3", "Bullet4", "Bullet5"],
		new( -0.83f, 24.3f, 18.79f ) )
	{
		Belt = ["Bullet5", "Bullet4", "Bullet3", "Bullet2", "Bullet1"],
		Without = "dshk_tripod",
		Muzzle = new( -0.83f, -40.1f, 18.79f ),
		LeftHand = new( 0.95f, 22.2f, 18.2f ),
		RightHand = new( -2.65f, 22.2f, 18.2f ),
		Ejector = new( -3, 8, 17 )
	};

	/// <summary>
	/// The M40, the 106 mm recoilless rifle. Its gunner's hands are on the wheel that points it up and down and on the bracket of its
	/// sight.
	/// </summary>
	static readonly TripodGun Recoilless106 = new( "models/weapons/w_m40rr.mdl", ["Barrel", "Exhaust"], new( 0.08f, 12.47f, 28.09f ) )
	{
		Muzzle = new( 0.08f, -96.6f, 32 ),
		LeftHand = new( 7, 4.8f, 39 ),
		RightHand = new( 7.1f, 14.6f, 24.4f )
	};

	// The guns below go in the mounts of the guns that the vehicles had, and take the line of those guns' barrels. The American vehicles
	// are a little bigger than the real ones, and so are their guns.

	/// <summary>The .50 on the cupola of the M113, far enough ahead for its ammunition box to be clear of the shields.</summary>
	static PlacedGun CarrierGun => Browning50.On( 40.5f, 0, 106.34f, 1.14f );
	/// <summary>The recoilless rifle on the roof of the M113.</summary>
	static PlacedGun CarrierRifle => Recoilless106.On( -35.78f, -39.43f, 99.79f );
	/// <summary>The .50 on the cupola of the M551.</summary>
	static PlacedGun SheridanGun => Browning50.On( 20, -21.4f, 116.95f, 1.08f );
	/// <summary>The .50 on the cupola of the M60 with the searchlight.</summary>
	static PlacedGun M60Gun => Browning50.On( 4, -21.6f, 125, 1.08f );
	/// <summary>The .50 on the rim of the M42's turret.</summary>
	static PlacedGun DusterGun => Browning50.On( 20, -56.85f, 121.6f, 1.08f );
	/// <summary>The DShK on the roof of the T-55's turret.</summary>
	static PlacedGun T55Gun => Dshk.On( -17, -22.7f, 111.5f );
	/// <summary>The DShK on the roof of the Type 63.</summary>
	static PlacedGun Type63Gun => Dshk.On( -23.5f, 0.68f, 90.35f );
	/// <summary>The DShK on the roof of the PT-76's turret.</summary>
	static PlacedGun Pt76Gun => Dshk.On( 4.7f, -11.95f, 97.45f );

	/// <summary>The material of every .50 that the game made with a vehicle. Nothing else on those vehicles has it.</summary>
	const string OldBrowningMaterial = "m113_gun";

	/// <summary>
	/// The .50 caliber machine gun. Its damage, rate of fire and spread are the game's own. How long a belt takes to load is an estimate.
	/// </summary>
	static VehicleDefinition.Gun Browning( int rounds ) =>
		new( ".50 cal machine gun", "Weapon_Turrets_M2Browning.Single", "vietnam_turrets_muzzleflash_dshk" )
		{
			Casings = "vietnam_weaponeffect_shelleject_side_mg_m2b",
			Capacity = rounds, Load = 100, LoadTime = 6, FireRate = 8,
			Damage = 55, Spread = 0.0025f, Kick = 55
		};

	/// <summary>
	/// The M60. Its damage, its rate of fire and its belts of 100 rounds are the game's own. How long a belt takes to load is an estimate.
	/// </summary>
	static VehicleDefinition.Gun M60( int rounds ) =>
		new( "M60 machine gun", "Weapon_M60.Single", "vietnam_muzzleflash_machinegun_type4_tp" )
		{
			Casings = "vietnam_weaponeffect_shelleject_side_mg_m60",
			Capacity = rounds, Load = 100, LoadTime = 5, FireRate = 10,
			Damage = 45, Spread = 0.004f, Kick = 20
		};

	/// <summary>A flamethrower.</summary>
	/// <param name="gallons">How many gallons of fuel there are for it.</param>
	/// <param name="rate">How many gallons it burns a second.</param>
	/// <param name="reach">How far its flame reaches, in inches.</param>
	static VehicleDefinition.Gun FlameGun( int gallons, float rate, float reach ) =>
		new( "Flame gun", "Weapon_M9A1.Primary_Fire_Start", "lpo50_flame" )
		{
			LoopSound = "Weapon_M9A1.Primary_Fire_Loop", StopSound = "Weapon_M9A1.Primary_Fire_Stop",
			Capacity = gallons, Load = gallons, LoadTime = 5, FireRate = rate,
			Damage = 60, FlameReach = reach
		};
}
