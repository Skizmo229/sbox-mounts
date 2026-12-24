using Source1.Mcv;

namespace Source1.Mcv;

/// <summary>The game's guns on tripods, put on its vehicles in place of the plainer ones that are made with those.</summary>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>
	/// One of them without its tripod. Places are as its file has them, where it points along -y. It goes on a vehicle by one point of it, for which
	/// the middle of its pins does, or the end of its grips at the height of its barrel.
	/// </summary>
	sealed record TripodGun( string Path, string[] Bones, Vector3 Point )
	{
		public string Without { get; init; }
		/// <summary>The bones that the rounds of its belt hang from, starting at the gun, for one whose clip moves them.</summary>
		public string[] Belt { get; init; }
		/// <summary>The bone of the fork that its pins are in, which only turns.</summary>
		public string Fork { get; init; }
		public required Vector3 Muzzle { get; init; }
		public required Vector3 LeftHand { get; init; }
		public required Vector3 RightHand { get; init; }
		/// <summary>Where its empty cases come out.</summary>
		public Vector3 Ejector { get; init; }

		/// <summary>With that point there while it points ahead, and that much bigger.</summary>
		public PlacedGun On( float x, float y, float z, float scale = 1 ) => new( this, new( x, y, z ), scale );
	}

	/// <summary>One where it is on a vehicle while it points ahead.</summary>
	sealed record PlacedGun( TripodGun Gun, Vector3 Place, float Scale )
	{
		Vector3 At( Vector3 point ) => Place + Rotation.FromYaw( 90 ) * (point - Gun.Point) * Scale;

		public Vector3 Muzzle => At( Gun.Muzzle );
		public Vector3 LeftHand => At( Gun.LeftHand );
		public Vector3 RightHand => At( Gun.RightHand );
		public Vector3 Ejector => At( Gun.Ejector );

		/// <summary>What goes up and down, and its fork. A gun that points another way in the model than ahead is turned that way about the axis that it turns on.</summary>
		public VehicleShape.Piece Tilting( float facing = 0, Vector3 axis = default ) => Piece( Gun.Bones, facing, axis );
		public VehicleShape.Piece Turning( float facing = 0, Vector3 axis = default ) => Piece( [Gun.Fork], facing, axis );

		VehicleShape.Piece Piece( string[] bones, float facing, Vector3 axis ) =>
			new( Gun.Path, 90 + facing, false, axis + Rotation.FromYaw( facing ) * (At( Vector3.Zero ) - axis), Scale: Vector3.One * Scale, Bones: bones ) { Without = Gun.Without, Belt = bones == Gun.Bones ? Gun.Belt : null };
	}

	/// <summary>With the belt that comes out of its box.</summary>
	static readonly TripodGun Browning50 = new( "models/weapons/w_m2browning.mdl", ["Barrel", "Bullet", "Bullet0", "Bullet1", "Bullet2", "Bullet3", "Bullet4", "Bullet5"], new( -0.83f, 0.93f, 13.33f ) )
	{
		Belt = ["Bullet5", "Bullet4", "Bullet3", "Bullet2", "Bullet1", "Bullet0", "Bullet"], Fork = "BarrelRotate", Muzzle = new( -0.83f, -43.3f, 17.77f ), LeftHand = new( 1.2f, 20.3f, 17.8f ), RightHand = new( -2.8f, 20.3f, 17.8f ), Ejector = new( -2.5f, 4, 15 )
	};

	static readonly TripodGun Dshk = new( "models/weapons/w_dshk.mdl", ["Barrel", "Bullet1", "Bullet2", "Bullet3", "Bullet4", "Bullet5"], new( -0.83f, 24.3f, 18.79f ) )
	{
		Belt = ["Bullet5", "Bullet4", "Bullet3", "Bullet2", "Bullet1"], Without = "dshk_tripod", Muzzle = new( -0.83f, -40.1f, 18.79f ), LeftHand = new( 0.95f, 22.2f, 18.2f ), RightHand = new( -2.65f, 22.2f, 18.2f ), Ejector = new( -3, 8, 17 )
	};

	/// <summary>Its hands are on the wheel that points it up and down and on the bracket of its sight.</summary>
	static readonly TripodGun Recoilless106 = new( "models/weapons/w_m40rr.mdl", ["Barrel", "Exhaust"], new( 0.08f, 12.47f, 28.09f ) )
	{
		Muzzle = new( 0.08f, -96.6f, 32 ), LeftHand = new( 7, 4.8f, 39 ), RightHand = new( 7.1f, 14.6f, 24.4f )
	};

	/// <summary>
	/// In the mounts of the guns that the vehicles had, whose barrels these take the line of. The American vehicles are a little bigger than the real
	/// ones, and so are their guns. The carrier's is far enough ahead for its ammunition box to be clear of the shields.
	/// </summary>
	static PlacedGun CarrierGun => Browning50.On( 40.5f, 0, 106.34f, 1.14f );
	static PlacedGun CarrierRifle => Recoilless106.On( -35.78f, -39.43f, 99.79f );
	static PlacedGun SheridanGun => Browning50.On( 20, -21.4f, 116.95f, 1.08f );
	static PlacedGun M60Gun => Browning50.On( 4, -21.6f, 125, 1.08f );
	static PlacedGun DusterGun => Browning50.On( 20, -56.85f, 121.6f, 1.08f );
	static PlacedGun T55Gun => Dshk.On( -17, -22.7f, 111.5f );
	static PlacedGun Type63Gun => Dshk.On( -23.5f, 0.68f, 90.35f );
	static PlacedGun Pt76Gun => Dshk.On( 4.7f, -11.95f, 97.45f );

	/// <summary>The material of every .50 that is made with a vehicle, which nothing else on those has.</summary>
	const string OldBrowning = "m113_gun";
}
