using System;

namespace Source1.Mcv;

/// <summary>
/// How the model of a vehicle is made from models of the game, and where its wheels, guns and other moving parts are. Positions are in
/// inches from the ground in the middle between the wheels, with x ahead and y to the left. <see cref="VehicleDefinition"/> says what the
/// vehicle does.
/// </summary>
internal sealed partial record VehicleShape
{
	/// <summary>One of the game's models that the vehicle is made of.</summary>
	/// <param name="Path">Path of the model in the game.</param>
	/// <param name="Yaw">Degrees to the left that the model is turned.</param>
	/// <param name="IsSolid">
	/// Whether the model's collision is part of the vehicle's. Shots go through a model without it, such as glass.
	/// </param>
	/// <param name="Position">
	/// Place of the model's own origin on the vehicle. Null for a model that shares the origin and the turn of the body.
	/// </param>
	/// <param name="Orientation">With a position: how the model is turned, if a yaw isn't enough.</param>
	/// <param name="Scale">With a position: scale along each of the model's own axes.</param>
	/// <param name="IncludedBones">Bones of the model. If there are any, only what moves with those is used.</param>
	public readonly record struct Piece(
		string Path,
		float Yaw = 0,
		bool IsSolid = true,
		Vector3? Position = null,
		Angles? Orientation = null,
		Vector3? Scale = null,
		string[] IncludedBones = null )
	{
		/// <summary>Name of a material, without its folder. Whatever has it is left out.</summary>
		public string ExcludedMaterial { get; init; }
		/// <summary>Boxes on the vehicle. Parts of the model that lie wholly in one of them are left out.</summary>
		public BBox[] ExcludedBoxes { get; init; }
		/// <summary>Boxes on the vehicle. If there are any, only parts that lie wholly in one of them are used.</summary>
		public BBox[] IncludedBoxes { get; init; }
		/// <summary>
		/// Bones that the rounds of a gun's belt hang from, starting at the gun. Only for a gun whose own firing clip moves its belt.
		/// </summary>
		public string[] BeltBones { get; init; }

		/// <summary>Where the model goes when its gun is turned to point ahead.</summary>
		/// <param name="facing">Yaw of the gun in the vehicle's model.</param>
		/// <param name="axis">A point on the axis that the gun turns about.</param>
		public Transform GetTransformFacingAhead( float facing, Vector3 axis )
		{
			var back = Rotation.FromYaw( -facing );
			var turn = Orientation?.ToRotation() ?? Rotation.FromYaw( Yaw );
			return new( axis + back * ((Position ?? Vector3.Zero) - axis), back * turn, Scale ?? Vector3.One );
		}
	}

	/// <summary>A piece of the wreck that is left when the vehicle explodes.</summary>
	/// <param name="Path">Path of the piece's model in the game.</param>
	/// <param name="Position">Where the piece was on the vehicle, before <see cref="VehicleShape.Offset"/> is added.</param>
	/// <param name="NeedsCharring">Whether the piece is an unburnt part of the vehicle, which gets blackened.</param>
	public readonly record struct Fragment( string Path, Vector3 Position = default, bool NeedsCharring = false );

	/// <summary>A bone of a model that this mount builds.</summary>
	/// <param name="Parent">The bone that this one hangs from, or null for the root.</param>
	/// <param name="Rest">Where the bone rests on the vehicle, not on its parent.</param>
	public readonly record struct Bone( string Name, string Parent, Transform Rest );

	/// <summary>The bone of all that doesn't move.</summary>
	internal const string BodyBone = "root";
	internal const string SteeringWheelBone = "steering_wheel";

	/// <summary>Path of the finished model in the mount.</summary>
	public required string Path { get; init; }
	/// <summary>The game's models that the vehicle is made of. The first one is the body, which moving parts can be cut out of.</summary>
	public required Piece[] Pieces { get; init; }
	/// <summary>Boxes on the vehicle. Parts of the body that lie wholly in one of them are left out.</summary>
	public BBox[] ExcludedBoxes { get; init; } = [];
	/// <summary>Degrees to the left that the pieces are turned to face ahead.</summary>
	public float Yaw { get; init; }
	/// <summary>Where the pieces' shared origin goes, so that the vehicle's own is on the ground in the middle.</summary>
	public Vector3 Offset { get; init; }
	/// <summary>The paint, for a vehicle whose color can be changed.</summary>
	public PaintShape Paint { get; init; }

	/// <summary>Kilograms, with nobody aboard.</summary>
	public required float Mass { get; init; }
	/// <summary>Damage that the vehicle takes before it explodes.</summary>
	public required float Health { get; init; }
	/// <summary>Share of a bullet's damage that counts. It is half for all the cars of the game that can be blown up.</summary>
	public float BulletDamageScale { get; init; } = 0.5f;
	/// <summary>What is left when the vehicle explodes. The first fragment is the biggest one, and burns.</summary>
	public Fragment[] Wreck { get; init; } = [];
	/// <summary>Height that no collision of the vehicle reaches below.</summary>
	public required float GroundClearance { get; init; }

	// The wheels. A tracked vehicle only needs these if they aren't those of its first and last road wheels.

	/// <summary>
	/// Center of the left front tire, which the right one mirrors. "Front" wheels are the ones that steer, even if they are at the back. A
	/// single front wheel has y = 0.
	/// </summary>
	public Vector3 FrontWheel { get => _frontWheel ?? Tracks.RoadWheels[0]; init => _frontWheel = value; }
	readonly Vector3? _frontWheel;
	/// <summary>Center of the left rear tire. With two rear axles, it is in the middle between them.</summary>
	public Vector3 RearWheel { get => _rearWheel ?? Tracks.RoadWheels[^1]; init => _rearWheel = value; }
	readonly Vector3? _rearWheel;
	/// <summary>Distance between two rear axles, or 0 for a single one.</summary>
	public float TandemSpacing { get; init; }
	/// <summary>For tracks, this includes the thickness of the belt.</summary>
	public float WheelRadius { get => _wheelRadius ?? Tracks.RoadWheels[0].z; init => _wheelRadius = value; }
	readonly float? _wheelRadius;
	public float WheelWidth { get => _wheelWidth ?? Tracks.BeltWidth; init => _wheelWidth = value; }
	readonly float? _wheelWidth;
	/// <summary>For front tires of another size than the rear ones.</summary>
	public float FrontWheelRadius { get => _frontWheelRadius > 0 ? _frontWheelRadius : WheelRadius; init => _frontWheelRadius = value; }
	readonly float _frontWheelRadius;
	/// <summary>For rear wheels of another width than the front ones. Of twin tires, it is the width of both together.</summary>
	public float RearWheelWidth { get => _rearWheelWidth > 0 ? _rearWheelWidth : WheelWidth; init => _rearWheelWidth = value; }
	readonly float _rearWheelWidth;

	/// <summary>
	/// Center of the steering wheel. The default is for a vehicle without one: a place where no part of the model is, so that nothing
	/// turns.
	/// </summary>
	public Vector3 SteeringWheel { get; init; } = new( 0, 0, -500 );
	/// <summary>Direction of the steering column, away from the driver.</summary>
	public Vector3 SteeringColumn { get; init; } = Vector3.Forward;
	public float SteeringWheelRadius { get; init; } = 0.1f;
	/// <summary>Whether a tracked vehicle has a steering wheel that can be seen, and so has to turn. Most have levers.</summary>
	public bool ShowsSteeringWheel { get; init; }

	/// <summary>
	/// Tracks in place of tires. <see cref="FrontWheel"/> and <see cref="RearWheel"/> are then the first and last road wheel.
	/// </summary>
	public TrackShape Tracks { get; init; }
	/// <summary>
	/// The hull that the vehicle floats on. A boat still has wheels for the Sandbox game, which have to be inside of the hull.
	/// </summary>
	public HullShape Hull { get; init; }
	public OarShape Oars { get; init; }
	public LongTailMotorShape LongTailMotor { get; init; }
	/// <summary>The frame of a vehicle with two wheels in a line.</summary>
	public BikeShape Bike { get; init; }
	/// <summary>The rider's half of a cyclo, which swings around behind the rest. The wheel that steers is part of it.</summary>
	public CycloShape Cyclo { get; init; }
	public TurretShape Turret { get; init; }
	/// <summary>Guns out in the open.</summary>
	public MountShape[] Mounts { get; init; } = [];
	public SpadeShape Spade { get; init; }
	public LiftShape Lift { get; init; }
	/// <summary>How a trailer or a towed gun is towed.</summary>
	public TrailerShape Trailer { get; init; }

	/// <summary>Whether a part of the body's collision belongs to something that is left out or moves by itself.</summary>
	public bool IsExcludedOrMoving( BBox hull )
	{
		if ( ExcludedBoxes.Any( box => box.Contains( hull.Center ) ) ) return true;
		if ( Mounts.Any( gun => gun.MovesWithGun( hull ) ) ) return true;
		var center = new BBox( hull.Center, hull.Center );
		return Spade?.FindBoneIndex( center ) > 0 || Lift?.FindBoneIndex( center ) > 0 || Trailer?.FindLegBoneIndex( center ) > 0;
	}

	/// <summary>
	/// The vehicle as a single model with its tracks, turret and guns on, for its picture and for games that can't drive it. The one that
	/// drives has models of their own for those.
	/// </summary>
	public VehicleShape Whole => !HasMovingPartModels ? this : this with
	{
		Path = Path.Replace( ".mdl", "_whole.mdl" ),
		Pieces = GetAllPieces(),
		// These can come from the tracks, which go away.
		FrontWheel = FrontWheel,
		RearWheel = RearWheel,
		WheelRadius = WheelRadius,
		WheelWidth = WheelWidth,
		Tracks = null,
		Turret = null,
		Spade = null,
		Lift = null,
		Cyclo = null,
		Trailer = null,
		Mounts = [],
		LongTailMotor = null
	};

	bool HasMovingPartModels => Tracks is not null || Turret is not null || Mounts.Length > 0 || LongTailMotor is not null
		|| Lift is not null || Cyclo is not null || Trailer?.DrawbarPath is not null;

	Piece[] GetAllPieces()
	{
		var pieces = new List<Piece>( Pieces );
		if ( Tracks?.Piece is { } belts ) pieces.Add( belts );
		if ( Tracks?.RightBeltPiece is { } rightBelt ) pieces.Add( rightBelt );
		pieces.AddRange( Turret?.Pieces ?? [] );
		pieces.AddRange( Turret?.RoofGun?.ElevatingPieces ?? [] );
		pieces.AddRange( Mounts.Select( gun => gun.Piece ).OfType<Piece>() );
		pieces.AddRange( Mounts.SelectMany( gun => gun.ElevatingPieces.Concat( gun.TraversingPieces ) ) );
		pieces.AddRange( LongTailMotor?.Pieces ?? [] );
		if ( LongTailMotor is not null ) pieces.Add( LongTailMotor.Propeller );
		return [.. pieces];
	}
}
