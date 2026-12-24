using System;

namespace Source1.Mcv;

/// <summary>
/// How the model of a vehicle is put together from models of the game. All positions are in inches from the ground in the middle between
/// the wheels, with x pointing ahead and y to the left.
/// </summary>
internal sealed record VehicleShape
{
	/// <summary>One of the game's models that the vehicle is made of.</summary>
	/// <param name="Path">Path of the model in the game.</param>
	/// <param name="Yaw">Degrees to the left that the model is turned.</param>
	/// <param name="Solid">
	/// Whether the model's collision is part of the vehicle's. Shots go through a model without it, such as glass.
	/// </param>
	/// <param name="At">Place of the model on the vehicle. Without one, the model lies as the body does and shares its origin.</param>
	/// <param name="Turn">For a model with a place of its own: how it is turned, if a yaw alone doesn't say it.</param>
	/// <param name="Scale">For a model with a place of its own: how many times bigger it is made along each of its own axes.</param>
	/// <param name="Bones">Names of bones of the model. If there are any, only what moves with those is used.</param>
	public readonly record struct Piece(
		string Path,
		float Yaw = 0,
		bool Solid = true,
		Vector3? At = null,
		Angles? Turn = null,
		Vector3? Scale = null,
		string[] Bones = null )
	{
		/// <summary>Name of a material without its folder. Whatever has this material is left out.</summary>
		public string Without { get; init; }
		/// <summary>Boxes on the vehicle. Parts of the model that lie wholly in one of them are left out.</summary>
		public BBox[] Omitted { get; init; }
		/// <summary>Boxes on the vehicle, for a piece of a bigger model. Only parts that lie wholly in one of them are used.</summary>
		public BBox[] Only { get; init; }
		/// <summary>
		/// Names of the bones that the rounds of a gun's belt hang from, starting at the gun. Only for a gun whose own firing clip moves
		/// its belt.
		/// </summary>
		public string[] Belt { get; init; }

		/// <summary>Where the model goes once its gun points ahead, for a gun that the vehicle's model has turned to a side.</summary>
		/// <param name="facing">Degrees to the left of ahead that the gun points in the vehicle's model.</param>
		/// <param name="axis">Point on the vehicle that the gun turns about.</param>
		public Transform Ahead( float facing, Vector3 axis )
		{
			var back = Rotation.FromYaw( -facing );
			var turn = Turn?.ToRotation() ?? Rotation.FromYaw( Yaw );
			return new( axis + back * ((At ?? Vector3.Zero) - axis), back * turn, Scale ?? Vector3.One );
		}
	}

	/// <summary>A piece of the wreck that is left when the vehicle blows up.</summary>
	/// <param name="Path">Path of the piece's model in the game.</param>
	/// <param name="Position">Where the piece was on the vehicle, before <see cref="VehicleShape.Offset"/> is added.</param>
	/// <param name="Charred">Whether the piece is an unburnt part of the whole vehicle, which has to be blackened.</param>
	public readonly record struct Fragment( string Path, Vector3 Position = default, bool Charred = false );

	/// <summary>A bone of a model that this mount builds.</summary>
	/// <param name="Name">Name of the bone.</param>
	/// <param name="Parent">Name of the bone that this one hangs from, or null for the root.</param>
	/// <param name="Rest">Where the bone rests on the vehicle, not on its parent.</param>
	public readonly record struct Bone( string Name, string Parent, Transform Rest );

	/// <summary>Name of the bone of one round on the belt of a gun. Guns and rounds are counted from 0.</summary>
	internal static string BeltBone( int gun, int link ) => $"belt_{gun + 1}_{link + 1}";

	/// <summary>
	/// A bone for every round on the belts of some guns. All of them rest at the trunnion, the point that the guns go up and down about.
	/// </summary>
	internal static IEnumerable<Bone> BeltBones( Piece[] guns, string parent, Vector3 trunnion ) =>
		guns.SelectMany( ( gun, i ) =>
			(gun.Belt ?? []).Select( ( _, link ) => new Bone( BeltBone( i, link ), parent, new( trunnion ) ) ) );

	/// <summary>The space that a round part turns in, such as a wheel: a disc.</summary>
	/// <param name="Bone">Name of the bone that turns with the part.</param>
	/// <param name="Center">Center of the disc.</param>
	/// <param name="Axis">Direction of the axle.</param>
	/// <param name="Radius">Radius of the disc in inches.</param>
	/// <param name="HalfWidth">How far the disc reaches to either side of its center along the axle, in inches.</param>
	public readonly record struct Round( string Bone, Vector3 Center, Vector3 Axis, float Radius, float HalfWidth )
	{
		/// <summary>Whether a point lies in this space.</summary>
		public bool Contains( Vector3 point )
		{
			var away = point - Center;
			var along = away.Dot( Axis );
			return MathF.Abs( along ) <= HalfWidth && (away - Axis * along).LengthSquared <= Radius * Radius;
		}
	}

	/// <summary>Path of the finished model in the mount.</summary>
	public required string Path { get; init; }
	/// <summary>
	/// The game's models that the vehicle is made of. They share one origin, except for those with a place of their own. The first one is
	/// the body, which moving parts can be cut out of.
	/// </summary>
	public required Piece[] Pieces { get; init; }
	/// <summary>Degrees to the left that the pieces are turned so that they face ahead.</summary>
	public float Yaw { get; init; }
	/// <summary>Where the pieces' shared origin goes, so that the vehicle's own is on the ground in the middle.</summary>
	public Vector3 Offset { get; init; }
	/// <summary>Mass of the whole vehicle with nobody aboard, in kilograms.</summary>
	public required float Mass { get; init; }
	/// <summary>How much damage the vehicle takes before it blows up.</summary>
	public required float Health { get; init; }
	/// <summary>Share of a bullet's damage that counts. It is half for all the cars of the game that can be blown up.</summary>
	public float BulletDamage { get; init; } = 0.5f;
	/// <summary>What is left when the vehicle blows up. The first fragment is the biggest one, and burns.</summary>
	public Fragment[] Wreck { get; init; } = [];
	/// <summary>Height that no collision of the vehicle reaches below, in inches.</summary>
	public required float Clearance { get; init; }

	/// <summary>
	/// Center of the left front tire. The right one mirrors it. "Front" wheels are the ones that steer, which can be at the back of the
	/// vehicle. For a single wheel there, both are in the middle of the vehicle.
	/// </summary>
	public required Vector3 FrontWheel { get; init; }
	/// <summary>Center of the left rear tire. With two rear axles, it is in the middle between them.</summary>
	public required Vector3 RearWheel { get; init; }
	/// <summary>Distance between the two rear axles in inches, or 0 for a single one.</summary>
	public float Tandem { get; init; }
	/// <summary>Radius of a tire in inches.</summary>
	public required float WheelRadius { get; init; }
	/// <summary>Width of a tire in inches.</summary>
	public required float WheelWidth { get; init; }
	/// <summary>Radius of a front tire in inches, for a vehicle whose front tires are smaller or bigger than its rear ones.</summary>
	public float FrontWheelRadius { get => _frontWheelRadius > 0 ? _frontWheelRadius : WheelRadius; init => _frontWheelRadius = value; }
	readonly float _frontWheelRadius;
	/// <summary>
	/// The tracks that the vehicle runs on instead of tires. <see cref="FrontWheel"/> and <see cref="RearWheel"/> are then its first and
	/// last road wheels.
	/// </summary>
	public TrackShape Tracks { get; init; }
	/// <summary>The hull that the vehicle floats on. The wheels of a boat can't be seen, and have to be inside its hull.</summary>
	public HullShape Hull { get; init; }
	/// <summary>The oars, for a boat that is rowed.</summary>
	public OarShape Oars { get; init; }
	/// <summary>The motor on the stern of a boat.</summary>
	public MotorShape Motor { get; init; }
	/// <summary>The frame of a vehicle with two wheels in a line.</summary>
	public BikeShape Bike { get; init; }
	/// <summary>The turret on top of the vehicle.</summary>
	public TurretShape Turret { get; init; }
	/// <summary>The guns out in the open.</summary>
	public MountShape[] Mounts { get; init; } = [];
	/// <summary>The spade that holds the vehicle to the ground while it fires.</summary>
	public SpadeShape Spade { get; init; }
	/// <summary>The forks and the mast of a forklift.</summary>
	public LiftShape Lift { get; init; }
	/// <summary>How the vehicle is towed, for a trailer or a towed gun.</summary>
	public TrailerShape Trailer { get; init; }
	/// <summary>
	/// The half of a cyclo that its rider sits on, which swings around behind the rest. The wheel that steers is part of it.
	/// </summary>
	public CycleShape Cycle { get; init; }
	/// <summary>
	/// Boxes on the vehicle. Parts of the first piece that lie wholly in one of them are left out, as the model has more on it than the
	/// vehicle should.
	/// </summary>
	public BBox[] Omitted { get; init; } = [];
	/// <summary>Width of a rear tire in inches. For rear wheels with two tires each, it is that of both together.</summary>
	public float RearWheelWidth { get => _rearWheelWidth > 0 ? _rearWheelWidth : WheelWidth; init => _rearWheelWidth = value; }
	readonly float _rearWheelWidth;

	/// <summary>
	/// Center of the steering wheel. For a trailer, which has none, it is a place where no part of the model is, so that nothing turns.
	/// </summary>
	public required Vector3 SteeringWheel { get; init; }
	/// <summary>Direction of the steering column, away from the driver.</summary>
	public required Vector3 SteeringColumn { get; init; }
	/// <summary>Radius of the steering wheel in inches.</summary>
	public required float SteeringWheelRadius { get; init; }
	/// <summary>Whether there is a steering wheel. The one of a vehicle without any is as small as a pinhead.</summary>
	bool HasSteeringWheel => SteeringWheelRadius > 1;
	/// <summary>
	/// Whether a tracked vehicle has a steering wheel that can be seen, and so has to turn. Most tracked vehicles have levers.
	/// </summary>
	public bool ShowsSteeringWheel { get; init; }

	/// <summary>Names of the bones that every vehicle has.</summary>
	internal const string Body = "root", Steering = "steering_wheel";

	/// <summary>
	/// The four wheels that the Sandbox game's vehicles have: the name of each one's bone, its center, and whether it steers.
	/// </summary>
	(string Name, Vector3 Center, bool Steers)[] Wheels =>
	[
		("wheel_fl", FrontWheel, true),
		("wheel_fr", FrontWheel.WithY( -FrontWheel.y ), true),
		("wheel_rl", RearWheel, false),
		("wheel_rr", RearWheel.WithY( -RearWheel.y ), false)
	];

	/// <summary>
	/// The wheels of two rear axles: the name of each one's bone, that of the Sandbox game's wheel that it goes by, and its center. The
	/// Sandbox game only has four wheels, so its rear ones are where the weight on both axles is, with nothing to see there.
	/// <see cref="VehicleTandem"/> moves the ones listed here.
	/// </summary>
	internal (string Name, string Hub, Vector3 Center)[] TandemWheels => Tandem <= 0 ? [] :
	[
		.. Wheels.Where( wheel => !wheel.Steers ).SelectMany( wheel => new[] { 1, -1 }.Select( end =>
			($"{wheel.Name}_{(end > 0 ? "ahead" : "behind")}", wheel.Name, wheel.Center + Vector3.Forward * (Tandem / 2 * end)) ) )
	];

	/// <summary>Where the bone of the steering wheel rests. It points along the steering column.</summary>
	internal Transform SteeringRest =>
		new( HasSteeringWheel ? SteeringWheel : Vector3.Zero, Rotation.LookAt( SteeringColumn, Vector3.Up ) );

	/// <summary>
	/// The bones of the vehicle's model, by the names that the Sandbox game's vehicles have for them. A wheel's bone goes up and down, the
	/// "_steer" bone on it steers, and the "_spin" bone on that rolls.
	/// </summary>
	public Bone[] Bones
	{
		get
		{
			var bones = new List<Bone> { new( Body, null, Transform.Zero ), new( Steering, Body, SteeringRest ) };
			AddWheelBones( bones );
			foreach ( var (name, _, center) in TandemWheels ) bones.Add( new( name, Body, new( center ) ) );
			return bones.ToArray();
		}
	}

	/// <summary>Adds the bones of the four wheels that the Sandbox game's vehicles need.</summary>
	internal void AddWheelBones( List<Bone> bones )
	{
		foreach ( var (name, center, steers) in Wheels )
		{
			bones.Add( new( name, Body, new( center ) ) );
			if ( steers ) bones.Add( new( $"{name}_steer", name, new( center ) ) );
			bones.Add( new( $"{name}_spin", steers ? $"{name}_steer" : name, new( center ) ) );
		}
	}

	/// <summary>The spaces that the steering wheel and the wheels turn in.</summary>
	public Round[] Rounds
	{
		get
		{
			if ( Tracks is not null ) return ShowsSteeringWheel ? [SteeringWheelSpace()] : [];
			if ( Hull is not null ) return Oars is null ? [SteeringWheelSpace()] : [];
			return
			[
				.. Wheels.Where( wheel => wheel.Steers || Tandem <= 0 ).Select( wheel => WheelSpace(
					$"{wheel.Name}_spin",
					wheel.Center,
					wheel.Steers ? WheelWidth : RearWheelWidth,
					wheel.Steers ? FrontWheelRadius : WheelRadius ) ),
				.. TandemWheels.Select( wheel => WheelSpace( wheel.Name, wheel.Center, RearWheelWidth, WheelRadius ) ),
				SteeringWheelSpace()
			];
		}
	}

	Round SteeringWheelSpace() => new( Steering, SteeringWheel, SteeringColumn.Normal, SteeringWheelRadius * 1.03f, 2.5f );

	/// <summary>The space of a wheel. Its rim, brake and hub reach further in and out than its tire.</summary>
	Round WheelSpace( string bone, Vector3 center, float width, float radius ) =>
		new( bone, center, Vector3.Left, radius * 1.03f, width / 2 + 5 );

	/// <summary>
	/// Height that no collision reaches below, that far ahead on the vehicle. It rises past the first and last wheels of a tracked vehicle,
	/// because the tracks have to meet a wall before anything above them does.
	/// </summary>
	public float FloorAt( float x )
	{
		if ( Tracks is null ) return Clearance;
		var past = MathF.Max( 0, MathF.Max( x - FrontWheel.x, RearWheel.x - x ) );
		return Clearance + TrackShape.Rise * past;
	}

	/// <summary>The paint of the vehicle, if its color can be changed.</summary>
	public PaintShape Paint { get; init; }

	/// <summary>Whether a part of the body's collision belongs to something that is left out or that moves by itself.</summary>
	public bool IsLoose( BBox hull )
	{
		if ( Omitted.Any( box => box.Contains( hull.Center ) ) ) return true;
		if ( Mounts.Any( gun => gun.Swings( hull ) ) ) return true;
		var center = new BBox( hull.Center, hull.Center );
		return Spade?.BoneOf( center ) > 0 || Lift?.BoneOf( center ) > 0 || Trailer?.FoldOf( center ) > 0;
	}

	/// <summary>Whether tracks, guns or other moving parts have models of their own next to the vehicle's.</summary>
	bool HasOtherModels => Tracks is not null || Turret is not null || Mounts.Length > 0 || Motor is not null
		|| Lift is not null || Cycle is not null || Trailer?.Path is not null;

	/// <summary>
	/// The vehicle as a single model with its tracks, turret and guns on, for its picture and for games that can't drive it. The vehicle
	/// that drives has those as models of their own.
	/// </summary>
	public VehicleShape Whole => !HasOtherModels ? this : this with
	{
		Path = Path.Replace( ".mdl", "_whole.mdl" ),
		Pieces = AllPieces(),
		Tracks = null,
		Turret = null,
		Spade = null,
		Lift = null,
		Cycle = null,
		Trailer = null,
		Mounts = [],
		Motor = null
	};

	/// <summary>The pieces of the body and of everything on it that has a model of its own.</summary>
	Piece[] AllPieces()
	{
		var pieces = new List<Piece>( Pieces );
		if ( Tracks?.Piece is { } belts ) pieces.Add( belts );
		if ( Tracks?.OtherPiece is { } rightBelt ) pieces.Add( rightBelt );
		pieces.AddRange( Turret?.Pieces ?? [] );
		pieces.AddRange( Turret?.Top?.Added ?? [] );
		pieces.AddRange( Mounts.Select( gun => gun.Piece ).OfType<Piece>() );
		pieces.AddRange( Mounts.SelectMany( gun => gun.Added.Concat( gun.AddedTurning ) ) );
		pieces.AddRange( Motor?.Pieces ?? [] );
		if ( Motor is not null ) pieces.Add( Motor.Propeller );
		return [.. pieces];
	}
}
