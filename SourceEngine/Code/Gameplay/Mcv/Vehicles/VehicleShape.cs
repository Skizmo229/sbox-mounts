using System;

namespace Source1.Mcv;

/// <summary>
/// How a vehicle of the game goes together. Everything is in inches from the ground in the middle between the wheels, with x ahead
/// and y to the left.
/// </summary>
internal sealed record VehicleShape
{
	/// <summary>
	/// A model that it is made of. One with a place of its own is there on the vehicle, turned by its yaw alone or by all its angles, and made that much
	/// bigger along each of its own axes. The rest lie as the body does. Of one with bones named, only what moves with those is used.
	/// </summary>
	public readonly record struct Piece( string Path, float Yaw = 0, bool Solid = true, Vector3? At = null, Angles? Turn = null, Vector3? Scale = null, string[] Bones = null )
	{
		/// <summary>The material of what is left out of it, and where the rest of that is on the vehicle: what lies wholly in one of these.</summary>
		public string Without { get; init; }
		public BBox[] Omitted { get; init; }
		/// <summary>For a part of a bigger model, where that is on the vehicle: only what lies wholly in one of these is used.</summary>
		public BBox[] Only { get; init; }
		/// <summary>For a gun with a belt that its own firing clip moves: which of its bones the rounds hang from, starting at the gun.</summary>
		public string[] Belt { get; init; }

		/// <summary>From its file to where it is when it points ahead, for one that the vehicle's model has turned that far to the left about a point.</summary>
		public Transform Ahead( float facing, Vector3 axis )
		{
			var back = Rotation.FromYaw( -facing );
			return new( axis + back * ((At ?? Vector3.Zero) - axis), back * (Turn?.ToRotation() ?? Rotation.FromYaw( Yaw )), Scale ?? Vector3.One );
		}
	}

	/// <summary>Something that is left of it when it blows up, and where that was. Charred ones are a part as it always was, blackened.</summary>
	public readonly record struct Fragment( string Path, Vector3 Position = default, bool Charred = false );

	public readonly record struct Bone( string Name, string Parent, Transform Rest );

	internal static string BeltBone( int gun, int link ) => $"belt_{gun + 1}_{link + 1}";

	/// <summary>A bone for every link of the belts of guns, all at the point that those go up and down about.</summary>
	internal static IEnumerable<Bone> BeltBones( Piece[] guns, string parent, Vector3 trunnion ) =>
		guns.SelectMany( ( gun, i ) => (gun.Belt ?? []).Select( ( _, link ) => new Bone( BeltBone( i, link ), parent, new( trunnion ) ) ) );

	/// <summary>The space that something round turns in.</summary>
	public readonly record struct Round( string Bone, Vector3 Center, Vector3 Axis, float Radius, float HalfWidth )
	{
		public bool Contains( Vector3 point )
		{
			var away = point - Center;
			var along = away.Dot( Axis );
			return MathF.Abs( along ) <= HalfWidth && (away - Axis * along).LengthSquared <= Radius * Radius;
		}
	}

	/// <summary>Where the finished model is in the mount.</summary>
	public required string Path { get; init; }
	/// <summary>The models it is made of, which share one origin.</summary>
	public required Piece[] Pieces { get; init; }
	/// <summary>Turns them so that they face ahead.</summary>
	public float Yaw { get; init; }
	/// <summary>Moves that origin to the ground in the middle.</summary>
	public Vector3 Offset { get; init; }
	/// <summary>All of it with nobody aboard, in kilograms.</summary>
	public required float Mass { get; init; }
	/// <summary>How much damage it takes before it blows up.</summary>
	public required float Health { get; init; }
	/// <summary>How much of a bullet's damage counts. It is half for all the cars of the game that can be blown up.</summary>
	public float BulletDamage { get; init; } = 0.5f;
	/// <summary>The biggest goes first, and burns.</summary>
	public Fragment[] Wreck { get; init; } = [];
	/// <summary>No collision reaches lower than this.</summary>
	public required float Clearance { get; init; }

	/// <summary>
	/// The middle of the left tyres. The right ones mirror them. The front ones are the ones that steer, which can be at the back. One with a single wheel there has
	/// both of them in the middle.
	/// </summary>
	public required Vector3 FrontWheel { get; init; }
	public required Vector3 RearWheel { get; init; }
	/// <summary>How far apart its rear axles are, if it has two. The rear wheel is in the middle between them then.</summary>
	public float Tandem { get; init; }
	public required float WheelRadius { get; init; }
	public required float WheelWidth { get; init; }
	/// <summary>For one whose steering wheels are smaller or bigger than the others.</summary>
	public float FrontWheelRadius { get => _frontWheelRadius > 0 ? _frontWheelRadius : WheelRadius; init => _frontWheelRadius = value; }
	readonly float _frontWheelRadius;
	/// <summary>What it runs on, if that isn't tyres. The wheels above are its first and last road wheels then.</summary>
	public TrackShape Tracks { get; init; }
	/// <summary>What it floats on, if it is a boat. The wheels above are nowhere to be seen then, and have to be inside.</summary>
	public HullShape Hull { get; init; }
	/// <summary>Its oars, if it is rowed, or the motor on its stern.</summary>
	public OarShape Oars { get; init; }
	public MotorShape Motor { get; init; }
	/// <summary>Its frame, for one with two wheels in a line.</summary>
	public BikeShape Bike { get; init; }
	public TurretShape Turret { get; init; }
	/// <summary>Its guns out in the open.</summary>
	public MountShape[] Mounts { get; init; } = [];
	/// <summary>What it holds on to the ground with while it fires.</summary>
	public SpadeShape Spade { get; init; }
	/// <summary>The forks and the mast of a forklift.</summary>
	public LiftShape Lift { get; init; }
	/// <summary>For something that is towed.</summary>
	public TrailerShape Trailer { get; init; }
	/// <summary>The half of a cyclo that its rider sits on, which swings round behind the rest. The wheel that steers is in it.</summary>
	public CycleShape Cycle { get; init; }
	/// <summary>What lies wholly in one of these is left out, where the first of its models has more on it than it should.</summary>
	public BBox[] Omitted { get; init; } = [];
	/// <summary>For rear wheels with two tyres each, which are as wide as both together.</summary>
	public float RearWheelWidth { get => _rearWheelWidth > 0 ? _rearWheelWidth : WheelWidth; init => _rearWheelWidth = value; }
	readonly float _rearWheelWidth;

	public required Vector3 SteeringWheel { get; init; }
	/// <summary>The way the steering column goes, away from the driver.</summary>
	public required Vector3 SteeringColumn { get; init; }
	public required float SteeringWheelRadius { get; init; }
	/// <summary>Whether one on tracks has a steering wheel that can be seen, and so has to turn. Most have levers.</summary>
	public bool ShowsSteeringWheel { get; init; }

	internal const string Body = "root", Steering = "steering_wheel";

	(string Name, Vector3 Center, bool Steers)[] Wheels =>
	[
		("wheel_fl", FrontWheel, true), ("wheel_fr", FrontWheel.WithY( -FrontWheel.y ), true),
		("wheel_rl", RearWheel, false), ("wheel_rr", RearWheel.WithY( -RearWheel.y ), false)
	];

	/// <summary>
	/// The wheels of two rear axles. The Sandbox game only has four wheels, so its rear ones are where the weight on both axles is, with
	/// nothing to see there, and <see cref="VehicleTandem"/> moves these.
	/// </summary>
	internal (string Name, string Hub, Vector3 Center)[] TandemWheels => Tandem <= 0 ? [] :
	[
		.. Wheels.Where( wheel => !wheel.Steers ).SelectMany( wheel => new[] { 1, -1 }.Select( end =>
			($"{wheel.Name}_{(end > 0 ? "ahead" : "behind")}", wheel.Name, wheel.Center + Vector3.Forward * (Tandem / 2 * end)) ) )
	];

	internal Transform SteeringRest => new( SteeringWheel, Rotation.LookAt( SteeringColumn, Vector3.Up ) );

	/// <summary>By the names that the Sandbox game's vehicles have for them. A wheel goes up and down, then steers, then rolls.</summary>
	public Bone[] Bones
	{
		get
		{
			var bones = new List<Bone> { new( Body, null, Transform.Zero ), new( Steering, Body, SteeringRest ) };
			foreach ( var (name, center, steers) in Wheels )
			{
				bones.Add( new( name, Body, new( center ) ) );
				if ( steers ) bones.Add( new( $"{name}_steer", name, new( center ) ) );
				bones.Add( new( $"{name}_spin", steers ? $"{name}_steer" : name, new( center ) ) );
			}
			foreach ( var (name, _, center) in TandemWheels ) bones.Add( new( name, Body, new( center ) ) );
			return bones.ToArray();
		}
	}

	/// <summary>A wheel's rim, brake and hub reach further in and out than its tyre.</summary>
	public Round[] Rounds => Tracks is not null ? ShowsSteeringWheel ? [Wheel()] : [] : Hull is not null ? Oars is null ? [Wheel()] : [] :
	[
		.. Wheels.Where( wheel => wheel.Steers || Tandem <= 0 ).Select( wheel => Wheel( $"{wheel.Name}_spin", wheel.Center, wheel.Steers ? WheelWidth : RearWheelWidth, wheel.Steers ? FrontWheelRadius : WheelRadius ) ),
		.. TandemWheels.Select( wheel => Wheel( wheel.Name, wheel.Center, RearWheelWidth, WheelRadius ) ),
		Wheel()
	];

	Round Wheel() => new( Steering, SteeringWheel, SteeringColumn.Normal, SteeringWheelRadius * 1.03f, 2.5f );

	Round Wheel( string bone, Vector3 center, float width, float radius ) => new( bone, center, Vector3.Left, radius * 1.03f, width / 2 + 5 );

	/// <summary>No collision is lower than this, that far ahead. Tracks have to meet a wall before anything above them does.</summary>
	public float FloorAt( float x ) => Clearance + (Tracks is null ? 0 : TrackShape.Rise * MathF.Max( 0, MathF.Max( x - FrontWheel.x, RearWheel.x - x ) ));

	/// <summary>What of it is painted, for one whose colour can be changed.</summary>
	public PaintShape Paint { get; init; }

	/// <summary>Whether a part of its collision is of something that is left out, or that moves by itself.</summary>
	public bool IsLoose( BBox hull ) => Omitted.Any( box => box.Contains( hull.Center ) ) || Mounts.Any( gun => gun.Swings( hull ) ) || Spade?.BoneOf( new( hull.Center, hull.Center ) ) > 0 || Lift?.BoneOf( new( hull.Center, hull.Center ) ) > 0 || Trailer?.FoldOf( new( hull.Center, hull.Center ) ) > 0;

	/// <summary>One with its tracks, turret and guns on, as a picture of it. The one that drives has them on models of their own.</summary>
	public VehicleShape Whole => Tracks is null && Turret is null && Mounts.Length == 0 && Motor is null && Lift is null && Cycle is null && Trailer?.Path is null ? this : this with
	{
		Path = Path.Replace( ".mdl", "_whole.mdl" ),
		Pieces = [.. Pieces, .. Tracks?.Piece is { } piece ? new[] { piece } : [], .. Tracks?.OtherPiece is { } other ? new[] { other } : [], .. Turret?.Pieces ?? [], .. Turret?.Top?.Added ?? [],
			.. Mounts.Select( gun => gun.Piece ).OfType<Piece>(), .. Mounts.SelectMany( gun => gun.Added.Concat( gun.AddedTurning ) ),
			.. Motor?.Pieces ?? [], .. Motor is { } motor ? new[] { motor.Propeller } : []],
		Tracks = null,
		Turret = null,
		Spade = null,
		Lift = null,
		Cycle = null,
		Trailer = null,
		Mounts = [],
		Motor = null
	};
}

/// <summary>The paint of a vehicle, which <see cref="VehiclePaint"/> gives another colour.</summary>
/// <param name="Material">The name of the material that has it.</param>
internal sealed record PaintShape( string Material )
{
	/// <summary>The one that is used instead once it is painted, for one that comes in a colour. Its paint is light, so that it can take on others.</summary>
	public string Repainted { get; init; }
	/// <summary>The colour that it comes in, and the one of the paint in the material that takes on others.</summary>
	public Color Own { get; init; } = Color.White;
	public Color Base { get; init; } = Color.White;
	/// <summary>
	/// Where its painted panels are in the texture, for one that doesn't mark its paint: from the left and the top to the right and the bottom. Only patches
	/// of triangles that are at least so many inches long count, as smaller parts lie between them.
	/// </summary>
	public (Vector4 Area, float Size)[] Panels { get; init; } = [];
	/// <summary>Where in those something else is that isn't painted, such as a grille.</summary>
	public Vector4[] Bare { get; init; } = [];
}

/// <summary>The wheels and belts of a tracked vehicle, where they are on its left. The right ones mirror them.</summary>
internal sealed record TrackShape
{
	/// <summary>Where the finished model of them is in the mount.</summary>
	public required string Path { get; init; }
	/// <summary>The model that they are in. Without one they are in the first of the body's own, and are taken out of it.</summary>
	public VehicleShape.Piece? Piece { get; init; }
	/// <summary>The one that has the right belt, if that is by itself.</summary>
	public VehicleShape.Piece? OtherPiece { get; init; }
	/// <summary>Whether only the belts are in that one, and the wheels in the first of the body's own, which they are taken out of.</summary>
	public bool WheelsInBody { get; init; }
	/// <summary>
	/// How many triangles each pin and each plate of a belt has, which tells them from the body that they are in. For belts in a model of their own, the
	/// pin's tells pins from plates that are as short as they are.
	/// </summary>
	public (int Pin, int Plate) Link { get; init; }
	/// <summary>For links that have a second plate of their own, such as a pad in their middle: how many triangles that has.</summary>
	public int OtherPlate { get; init; }
	/// <summary>
	/// For belts in the same model as the body that are bands of rubber with bars across them: how many triangles a band has, or each piece of one between two
	/// bars. The bars are the pins then.
	/// </summary>
	public int Band { get; init; }
	/// <summary>The middles of the wheels that carry it, the first one ahead.</summary>
	public required Vector3[] RoadWheels { get; init; }
	/// <summary>Without the belt that runs under them.</summary>
	public required float RoadWheelRadius { get; init; }
	/// <summary>For wheels narrower than the belt, so that the arms behind them don't turn with them.</summary>
	public float RoadWheelWidth { get => _roadWheelWidth > 0 ? _roadWheelWidth : BeltWidth; init => _roadWheelWidth = value; }
	readonly float _roadWheelWidth;
	/// <summary>Whether each road wheel is one piece with the arm that holds it. Of such a piece, only what is in the wheel's space turns.</summary>
	public bool WheelsOnArms { get; init; }
	/// <summary>The toothed wheel that pulls the belt, and how far its teeth reach.</summary>
	public required Vector3 Sprocket { get; init; }
	public required float SprocketRadius { get; init; }
	public required int SprocketTeeth { get; init; }
	/// <summary>The wheel at the other end, which keeps the belt tight. Without one, the belt goes round the last road wheel there.</summary>
	public Vector3? Idler { get; init; }
	public float IdlerRadius { get; init; }
	public required float BeltWidth { get; init; }

	/// <summary>How steeply the body has to rise past the first and the last wheel, to stay clear of what the belt climbs.</summary>
	public const float Rise = 0.5f;

	/// <summary>The wheels of one side, by the names of their bones.</summary>
	public IEnumerable<(string Name, Vector3 Center, float Radius, float Width)> Wheels( int side )
	{
		Vector3 Place( Vector3 left ) => left.WithY( left.y * side );
		for ( var i = 0; i < RoadWheels.Length; i++ ) yield return (VehicleTracks.RoadWheelBone( side, i ), Place( RoadWheels[i] ), RoadWheelRadius, RoadWheelWidth);
		yield return (VehicleTracks.SprocketBone( side ), Place( Sprocket ), SprocketRadius, BeltWidth);
		if ( Idler is { } idler ) yield return (VehicleTracks.IdlerBone( side ), Place( idler ), IdlerRadius, BeltWidth);
	}

	public IEnumerable<VehicleShape.Round> Rounds => new[] { 1, -1 }.SelectMany( Wheels )
		.Select( wheel => new VehicleShape.Round( wheel.Name, wheel.Center, Vector3.Left, wheel.Radius * 1.03f, wheel.Width / 2 ) );
}

/// <summary>
/// A spade at the back that goes down into the ground, pushed by a cylinder on each side. It is in the first of the body's own models, where it is up, and is
/// taken out of that. The cylinders are where they are on the left. The right ones mirror them.
/// </summary>
internal sealed record SpadeShape
{
	/// <summary>Where the finished model of it is in the mount.</summary>
	public required string Path { get; init; }
	/// <summary>What lies wholly in this moves with it, but for what does in one of those.</summary>
	public required BBox Moving { get; init; }
	public BBox[] Fixed { get; init; } = [];
	/// <summary>The same for a cylinder, and for the rod in it.</summary>
	public required BBox Tube { get; init; }
	public required BBox Rod { get; init; }
	/// <summary>Where the blade turns, where a cylinder does, and where its rod is held on the blade.</summary>
	public required Vector3 Hinge { get; init; }
	public required Vector3 Cylinder { get; init; }
	public required Vector3 Pin { get; init; }
	/// <summary>How many degrees it goes down, and where the edge of the blade is then.</summary>
	public required float Angle { get; init; }
	public required Vector3 Edge { get; init; }
	/// <summary>What of it is solid while it is up.</summary>
	public required BBox[] Solids { get; init; }

	internal const string Blade = "spade";
	internal static readonly string[] Tubes = ["spade_tube_l", "spade_tube_r"], Rods = ["spade_rod_l", "spade_rod_r"];

	static BBox Mirror( BBox box ) => new( box.Mins.WithY( -box.Maxs.y ), box.Maxs.WithY( -box.Mins.y ) );

	/// <summary>Each with the point that it turns about, all of them straight on the vehicle.</summary>
	public VehicleShape.Bone[] Bones =>
	[
		new( VehicleShape.Body, null, Transform.Zero ), new( Blade, VehicleShape.Body, new( Hinge ) ),
		new( Tubes[0], VehicleShape.Body, new( Cylinder ) ), new( Tubes[1], VehicleShape.Body, new( Cylinder.WithY( -Cylinder.y ) ) ),
		new( Rods[0], VehicleShape.Body, new( Pin ) ), new( Rods[1], VehicleShape.Body, new( Pin.WithY( -Pin.y ) ) )
	];

	/// <summary>Which of those something goes with.</summary>
	public byte BoneOf( BBox part )
	{
		var own = new[] { Tube, Mirror( Tube ), Rod, Mirror( Rod ) };
		if ( Array.FindIndex( own, box => box.Contains( part ) ) is >= 0 and var i ) return (byte)(i + 2);
		return Moving.Contains( part ) && !Fixed.Any( box => box.Contains( part ) ) ? (byte)1 : (byte)0;
	}
}

/// <summary>The mast of a forklift, which is in the first of the body's own models, all the way down, and is taken out of that.</summary>
internal sealed record LiftShape
{
	/// <summary>Where the finished model of it is in the mount.</summary>
	public required string Path { get; init; }
	/// <summary>What lies wholly in one of these goes up with the forks, and what does in one of those half as far, with the inner mast.</summary>
	public required BBox[] Forks { get; init; }
	public required BBox[] Mast { get; init; }
	/// <summary>How far the forks go up, in inches.</summary>
	public required float Most { get; init; }
	/// <summary>What of the forks is solid: first what lies under a load, and last the frame behind it.</summary>
	public required BBox[] Solids { get; init; }

	internal const string ForkBone = "forks", MastBone = "inner_mast";

	public VehicleShape.Bone[] Bones => [new( VehicleShape.Body, null, Transform.Zero ), new( ForkBone, VehicleShape.Body, new( Forks[0].Center ) ), new( MastBone, VehicleShape.Body, new( Mast[0].Center ) )];

	/// <summary>Which of those something goes with.</summary>
	public byte BoneOf( BBox part ) => Forks.Any( box => box.Contains( part ) ) ? (byte)1 : Mast.Any( box => box.Contains( part ) ) ? (byte)2 : (byte)0;
}

/// <summary>How something is towed. The wheels above are its wheels, both of them the same for one with a single axle.</summary>
internal sealed record TrailerShape
{
	/// <summary>The ring at the end of its drawbar, or the pin under the front of a semi-trailer.</summary>
	public required Vector3 Eye { get; init; }
	public bool IsSemi { get; init; }
	/// <summary>It only stands where it is put, on no wheels, and nothing tows it.</summary>
	public bool IsFixed { get; init; }
	/// <summary>How high it is towed by that, if that isn't where it is while it stands alone.</summary>
	public float TowHeight { get; init; }
	/// <summary>Legs of a gun, which are out while it stands and folded while it is towed, and where the finished model of them is in the mount.</summary>
	public Fold[] Folds { get; init; } = [];
	public string FoldsPath { get; init; }
	/// <summary>Where those stand on the ground.</summary>
	public Vector3[] Feet { get; init; } = [];

	/// <summary>What lies wholly in the box turns about that axis through the hinge by so many degrees, and goes up by so much.</summary>
	public readonly record struct Fold( BBox Box, Vector3 Hinge, Vector3 Axis, float Degrees, float Up = 0 )
	{
		/// <summary>The same on the other side.</summary>
		public Fold Mirrored => new( new( Box.Mins.WithY( -Box.Maxs.y ), Box.Maxs.WithY( -Box.Mins.y ) ), Hinge.WithY( -Hinge.y ), Axis, -Degrees, Up );
	}

	internal static string FoldBone( int fold ) => $"leg_{fold + 1}";
	public VehicleShape.Bone[] FoldBones => [new( VehicleShape.Body, null, Transform.Zero ), .. Folds.Select( ( fold, i ) => new VehicleShape.Bone( FoldBone( i ), VehicleShape.Body, new( fold.Hinge ) ) )];
	public byte FoldOf( BBox part ) => (byte)(Array.FindIndex( Folds, fold => fold.Box.Contains( part ) ) + 1);
	/// <summary>For a drawbar that swings by itself: where its finished model is in the mount, what lies wholly in it, and where it swings.</summary>
	public string Path { get; init; }
	public BBox Drawbar { get; init; }
	public Vector3 Pivot { get; init; }

	internal const string DrawbarBone = "drawbar";
	public VehicleShape.Bone[] Bones => [new( VehicleShape.Body, null, Transform.Zero ), new( DrawbarBone, VehicleShape.Body, new( Pivot ) )];
	public byte BoneOf( BBox part ) => Path is not null && Drawbar.Contains( part ) ? (byte)1 : (byte)0;
}

/// <summary>The rear half of a cyclo, in the first of the body's own models, which it is taken out of.</summary>
internal sealed record CycleShape
{
	/// <summary>Where the finished model of it is in the mount.</summary>
	public required string Path { get; init; }
	/// <summary>What lies wholly in one of these is part of it.</summary>
	public required BBox[] Parts { get; init; }
	/// <summary>What it swings about, on the axle of the platform.</summary>
	public required Vector3 Pivot { get; init; }
	/// <summary>Its wheel, by its middle, how far that reaches and how far to either side its hub does.</summary>
	public required Vector3 Hub { get; init; }
	public required float Radius { get; init; }
	public required float HalfWidth { get; init; }
	/// <summary>The middle of the cranks, what turns with them, and the pedals on them, the left one first.</summary>
	public required Vector3 Crank { get; init; }
	public required BBox[] Cranks { get; init; }
	public required BBox[] Pedals { get; init; }
	/// <summary>How many times the cranks go round for each time that the wheel does.</summary>
	public required float CrankRatio { get; init; }
	/// <summary>Where the rider's hands go on the platform.</summary>
	public required Vector3 LeftGrip { get; init; }

	internal const string Frame = "cycle_frame", Wheel = "cycle_wheel", CrankBone = "cycle_crank";
	internal static readonly string[] PedalBones = ["cycle_pedal_l", "cycle_pedal_r"];

	public VehicleShape.Bone[] Bones =>
	[
		new( VehicleShape.Body, null, Transform.Zero ), new( Frame, VehicleShape.Body, new( Pivot ) ), new( Wheel, Frame, new( Hub ) ), new( CrankBone, Frame, new( Crank ) ),
		new( PedalBones[0], CrankBone, new( Pedals[0].Center ) ), new( PedalBones[1], CrankBone, new( Pedals[1].Center ) )
	];

	/// <summary>Which of those something goes with.</summary>
	public byte BoneOf( BBox part )
	{
		if ( Array.FindIndex( Pedals, box => box.Contains( part ) ) is >= 0 and var side ) return (byte)(4 + side);
		if ( Cranks.Any( box => box.Contains( part ) ) ) return 3;
		var wheel = new VehicleShape.Round( Wheel, Hub, Vector3.Left, Radius, HalfWidth );
		// A spoke lies in the box round it, whose corners can be further out than the tyre. No part of the frame is that near to its middle.
		if ( wheel.Contains( part.Center ) && part.Mins.y >= -HalfWidth && part.Maxs.y <= HalfWidth && part.Mins.x >= Hub.x - Radius && part.Maxs.x <= Hub.x + Radius && part.Mins.z >= Hub.z - Radius
			&& part.Maxs.z <= Hub.z + Radius ) return 2;
		return Parts.Any( box => box.Contains( part ) ) ? (byte)1 : (byte)0;
	}
}

/// <summary>The bottom of a boat, and where its jets are.</summary>
internal sealed record HullShape
{
	/// <summary>
	/// The hull cut across, from the stern to the bow: how far ahead that is, how high its lowest line is there, and how far out and how high the edge
	/// is where its bottom meets its sides.
	/// </summary>
	public required Vector4[] Sections { get; init; }
	/// <summary>Where its jets come out, and where their water goes in.</summary>
	public required Vector3[] Nozzles { get; init; }
	public required Vector3 Intake { get; init; }
	/// <summary>Whether it is built to skim, and how hard its bottom holds on when it is pushed sideways, against a deep vee's.</summary>
	public bool Skims { get; init; } = true;
	public float Grip { get; init; } = 1;
	/// <summary>For one that never skims: the share of the water that meets it ahead which pushes on it, as the rest flows round a ship's bow.</summary>
	public float FormDrag { get; init; } = 1;
	/// <summary>Whether a keel along all of it holds its stern too, as a ship's does.</summary>
	public bool Keel { get; init; }
	/// <summary>How many times the real one's size its model is, for one that floats as deep, for its size, as the real one.</summary>
	public float ModelScale { get; init; } = 1;
}

/// <summary>
/// The oars of a boat that is rowed, which its model doesn't have. Each is made of two of its other parts: a shaft of a pole, with a plank as the blade
/// at the end. The rower stands and faces ahead, with the oars crossed in front, so that each hand pushes the one that turns on the other side.
/// </summary>
internal sealed record OarShape
{
	/// <summary>Where the finished model of one is in the mount.</summary>
	public required string Path { get; init; }
	/// <summary>Where the parts that it is made of are in the vehicle's model. Both lie along it, and the blade lies flat.</summary>
	public required BBox Shaft { get; init; }
	public required BBox Blade { get; init; }
	/// <summary>Where the left one turns on the side, and where it is held in the middle of a stroke. The right one mirrors that.</summary>
	public required Vector3 Thole { get; init; }
	public required Vector3 Handle { get; init; }
	/// <summary>How much further back and lower the hand on the right one is than the mirror of the other, so that they pass where they cross.</summary>
	public Vector3 Apart { get; init; } = new( -7, 0, -2 );
	/// <summary>How far past the hand on the left one the shaft goes, in inches.</summary>
	public float Grip { get; init; } = 4;

	/// <summary>How far each hand is from where its oar turns.</summary>
	public float Inboard( int side ) => (Holding( side ) - Turning( side )).Length;
	/// <summary>The left one is the first.</summary>
	public Vector3 Turning( int side ) => side == 0 ? Thole : Thole.WithY( -Thole.y );
	public Vector3 Holding( int side ) => side == 0 ? Handle : Handle.WithY( -Handle.y ) + Apart;
	/// <summary>From the end of the handle to the tip.</summary>
	public float Length => Shaft.Size.x;
	/// <summary>From where it turns to the end of the handle, and to the middle of the blade.</summary>
	public float Back => Inboard( 0 ) + Grip;
	public float Reach => Length - Back - Blade.Size.x / 2;

	/// <summary>
	/// Which way one lies in the middle of a stroke: along it to the tip, with its blade on edge across that. Up is the side of the blade that is more
	/// above it.
	/// </summary>
	public Rotation Lying( int side )
	{
		var along = (Turning( side ) - Holding( side )).Normal;
		var across = along.Cross( Vector3.Forward ).Normal;
		return Rotation.LookAt( along, across.z < 0 ? -across : across );
	}
}

/// <summary>
/// A motor on a post at the stern, with a long shaft out behind it to a propeller just under the surface: a long-tail. It swings round on the post to
/// steer, as whoever holds its tiller pushes that the other way. It is made of other models, where they are on the vehicle when it points straight back.
/// </summary>
internal sealed record MotorShape
{
	/// <summary>Where the finished models of it and its propeller are in the mount.</summary>
	public required string Path { get; init; }
	public required string PropellerPath { get; init; }
	public required VehicleShape.Piece[] Pieces { get; init; }
	public required VehicleShape.Piece Propeller { get; init; }
	/// <summary>Where it turns on its post, the middle of the propeller, and which way the propeller pushes the water, along the shaft.</summary>
	public required Vector3 Pivot { get; init; }
	public required Vector3 Hub { get; init; }
	public required Vector3 Shaft { get; init; }
	/// <summary>Where the hands of whoever steers it hold its tiller.</summary>
	public required Vector3 LeftHand { get; init; }
	public required Vector3 RightHand { get; init; }
	/// <summary>The hose that brings it fuel, from the motor to a can on the boat. Its start is where it is on the motor when that points straight back.</summary>
	public Hose? Fuel { get; init; }
}

/// <summary>
/// A rubber hose, from a point and going out of it that way, to another that it goes into the other way, so long and so thick. It sags between them.
/// </summary>
internal readonly record struct Hose( Vector3 Start, Vector3 Leaving, Vector3 End, Vector3 Entering, float Length, float Thickness, Color Color );

/// <summary>A turret, and how its parts move. All of it is where it is on the vehicle when it faces ahead.</summary>
internal sealed record TurretShape
{
	/// <summary>Where the finished model of it is in the mount.</summary>
	public required string Path { get; init; }
	public required VehicleShape.Piece[] Pieces { get; init; }
	/// <summary>The middle of the ring that it turns on.</summary>
	public Vector3 Ring { get; init; }
	/// <summary>How wide it is at some heights, from the bottom up. This is what shots and walls meet, whichever way it faces.</summary>
	public required (float Radius, float Height)[] Dome { get; init; }
	/// <summary>The height of its floor, for one that is open on top, so that there is only a wall around its crew.</summary>
	public float Floor { get; init; }
	/// <summary>Steel that turns with it, where it isn't round.</summary>
	public BBox[] Plates { get; init; } = [];
	/// <summary>The point that the gun goes up and down about, as far to the side as it aims from, and the end of its barrel.</summary>
	public required Vector3 Trunnion { get; init; }
	public required Vector3 Muzzle { get; init; }
	/// <summary>The end of the second of two barrels that fire in turn.</summary>
	public Vector3? OtherMuzzle { get; init; }
	/// <summary>The ends of more than two that don't slide, in the order that they fire in. The muzzle is in the middle between them then.</summary>
	public Vector3[] Muzzles { get; init; } = [];
	/// <summary>How far ahead the barrel starts. What reaches from the turret to there is canvas and rods, which give way to the gun.</summary>
	public float Collar { get; init; }
	/// <summary>Instead of that, for guns that can be seen from the inside too: what lies wholly in each of these slides back with its shots, and what does in
	/// one of those only goes up and down.</summary>
	public BBox[] Barrels { get; init; } = [];
	public BBox[] Tilting { get; init; } = [];
	/// <summary>Whether its parts are told apart by those.</summary>
	public bool IsInBoxes => Barrels.Length + Tilting.Length > 0;
	/// <summary>What else slides back with the first barrel, such as its breech, and what stretches between the turret below and the gun above.</summary>
	public BBox[] Sliding { get; init; } = [];
	public BBox? Strut { get; init; }
	/// <summary>What brings the shells in line with the breech, which is behind that in the model, and the upright pin that it swings aside about.</summary>
	public BBox? Tray { get; init; }
	public Vector3 TrayPin { get; init; }
	/// <summary>How many degrees up the model has the gun. It comes down level, about the trunnion; the boxes above are where its parts are before that.</summary>
	public float Raised { get; init; }
	/// <summary>The end of the machine gun next to it, and what goes up and down with the gun because of that.</summary>
	public Vector3 BesideMuzzle { get; init; }
	public VehicleShape.Round[] Beside { get; init; } = [];
	public TopGunShape Top { get; init; }

	internal const string Turn = "turret", Gun = "gun", Barrel = "barrel", OtherBarrel = "other_barrel", TopTurn = "hatch_ring", TopGun = "top_gun", Lid = "hatch_lid", LoadingTray = "loading_tray";

	/// <summary>Each with the point that it turns about.</summary>
	public VehicleShape.Bone[] Bones =>
	[
		new( VehicleShape.Body, null, Transform.Zero ), new( Turn, VehicleShape.Body, new( Ring ) ), new( Gun, Turn, new( Trunnion ) ), new( Barrel, Gun, new( Trunnion ) ),
		.. Barrels.Length < 2 ? new VehicleShape.Bone[0] : [new( OtherBarrel, Gun, new( Trunnion ) )],
		.. Top is null ? new VehicleShape.Bone[0] : [new( TopTurn, Turn, new( Top.Hatch ) ), new( TopGun, TopTurn, new( Top.Trunnion ) ), new( Lid, TopTurn, new( Top.Hinge ) ), .. VehicleShape.BeltBones( Top.Added, TopGun, Top.Trunnion )],
		.. Tray is null ? new VehicleShape.Bone[0] : [new( LoadingTray, Turn, new( TrayPin ) )]
	];

	/// <summary>What of it is solid: all of it, or the floor and the wall of one that is open on top.</summary>
	public IEnumerable<Vector3[]> Solids
	{
		get
		{
			const int Sides = 12;
			const float Wall = 5;
			Vector3 At( int side, float radius, float height ) => Ring.WithZ( height ) + Rotation.FromYaw( side * 360f / Sides ).Forward * radius;
			Vector3[] Round( IEnumerable<(float Radius, float Height)> rings ) => [.. rings.SelectMany( ring => Enumerable.Range( 0, Sides ).Select( i => At( i, ring.Radius, ring.Height ) ) )];
			if ( Floor <= 0 ) return [Round( Dome )];
			return Enumerable.Range( 0, Sides ).Select( i => Dome.SelectMany( ring => new[] { i, i + 1 }
				.SelectMany( side => new[] { At( side, ring.Radius, ring.Height ), At( side, ring.Radius - Wall, ring.Height ) } ) ).ToArray() )
				.Append( Round( [Dome[0], (Dome[0].Radius, Floor)] ) );
		}
	}
}

/// <summary>A gun out in the open, on a post or a ring. All of it is where it is on the vehicle when it points ahead.</summary>
internal sealed record MountShape
{
	/// <summary>Where the finished model of it is in the mount.</summary>
	public required string Path { get; init; }
	/// <summary>The model that it is in. Without one it is in the first of the body's own, and is taken out of it.</summary>
	public VehicleShape.Piece? Piece { get; init; }
	/// <summary>Which way it points in the model, in degrees to the left of ahead. It does so until somebody takes it.</summary>
	public float Facing { get; init; }
	/// <summary>The middle of what it turns on.</summary>
	public required Vector3 Axis { get; init; }
	/// <summary>The point that it goes up and down about, as far to the side as its barrel, and the end of that.</summary>
	public required Vector3 Trunnion { get; init; }
	public required Vector3 Muzzle { get; init; }
	/// <summary>The end of a second barrel.</summary>
	public Vector3 BesideMuzzle { get; init; }
	/// <summary>The end of the other one of two guns that fire in turn. They go up and down about a point between them.</summary>
	public Vector3? OtherMuzzle { get; init; }
	/// <summary>
	/// What lies wholly in one of these goes up and down with it, and what does in one of those only turns. The rest stands still.
	/// These are where that is in the model.
	/// </summary>
	public required BBox[] Tilting { get; init; }
	public BBox[] Turning { get; init; } = [];
	/// <summary>What slides back with a shot, of what goes up and down.</summary>
	public BBox[] Sliding { get; init; } = [];
	/// <summary>How many degrees up the model has it. It comes down level, about the trunnion, and what tilts and slides is where the boxes are then.</summary>
	public float Raised { get; init; }
	/// <summary>Missiles on it, which leave it one after another.</summary>
	public MissileShape Missiles { get; init; }
	/// <summary>A rod that slides in and out ahead as it goes up and down, where that is in the model, and the point of what tilts that its end keeps to, once it is level.</summary>
	public BBox[] Following { get; init; } = [];
	public Vector3 SlidingEnd { get; init; }
	/// <summary>Where a strut is in the model that holds it up, whose lower end only turns.</summary>
	public BBox Strut { get; init; }
	/// <summary>Other models that go up and down with it, such as a better gun in place of the one that was made with the vehicle, and those that only turn.</summary>
	public VehicleShape.Piece[] Added { get; init; } = [];
	public VehicleShape.Piece[] AddedTurning { get; init; } = [];
	/// <summary>Where its gunner's hands go, which tilt with it.</summary>
	public required Vector3 LeftHand { get; init; }
	public required Vector3 RightHand { get; init; }
	/// <summary>Where it throws out its empty cases.</summary>
	public Vector3 Ejector { get; init; }
	/// <summary>The steel that turns with it, which keeps shots away from whoever is behind that.</summary>
	public BBox[] Shields { get; init; } = [];

	internal const string Turn = "turn", Tilt = "tilt", Barrel = "slide", Rod = "rod";

	/// <summary>Each with the point that it turns about.</summary>
	public VehicleShape.Bone[] Bones =>
		[new( VehicleShape.Body, null, Transform.Zero ), new( Turn, VehicleShape.Body, new( Axis ) ), new( Tilt, Turn, new( Trunnion ) ), .. VehicleShape.BeltBones( Added, Tilt, Trunnion ),
			.. Sliding.Length > 0 ? new VehicleShape.Bone[] { new( Barrel, Tilt, new( Trunnion ) ) } : [],
			.. Following.Length > 0 ? new VehicleShape.Bone[] { new( Rod, Turn, new( Trunnion ) ) } : []];

	/// <summary>The number of what goes with a missile rather than with a bone.</summary>
	internal const byte Missile = 250;
	byte NumberOf( string bone ) => (byte)Array.FindIndex( Bones, other => other.Name == bone );

	/// <summary>Which of those something goes with.</summary>
	public byte BoneOf( BBox part ) => Raised == 0 && Sliding.Any( box => box.Contains( part ) ) ? NumberOf( Barrel ) : Tilting.Append( Strut ).Any( box => box.Contains( part ) ) ? (byte)2 : Turning.Any( box => box.Contains( part ) ) ? (byte)1 : (byte)0;

	/// <summary>The same for one that the model has up, by where something is there and once it is level.</summary>
	public byte BoneOf( BBox part, BBox level ) => Raised == 0 ? BoneOf( part ) : Missiles?.IndexOf( level ) >= 0 ? Missile
		: Following.Any( box => box.Contains( part ) ) ? NumberOf( Rod ) : Sliding.Any( box => box.Contains( level ) ) ? NumberOf( Barrel )
		: Tilting.Any( box => box.Contains( level ) ) ? (byte)2 : Turning.Any( box => box.Contains( part ) ) ? (byte)1 : (byte)0;

	/// <summary>Where a point of what goes up and down is once it is level.</summary>
	public Vector3 Levelled( Vector3 point ) => Trunnion + Rotation.FromPitch( Raised ) * (point - Trunnion);

	/// <summary>Whether a part of the collision goes somewhere else when it turns. One that is round about the middle stays where it is.</summary>
	public bool Swings( BBox hull ) => Raised != 0 && Tilting.Any( box => box.Contains( Levelled( hull.Center ) ) ) || Tilting.Concat( Turning ).Any( box => box.Contains( hull.Center ) ) && (hull.Center - Axis).WithZ( 0 ).Length > 4;
}

/// <summary>A machine gun on the ring of a hatch in the turret's roof, or on a post on its rim, which turns with it.</summary>
internal sealed record TopGunShape
{
	/// <summary>The middle of the hatch at the height of its rim, or of the post, and how far from there everything is that turns.</summary>
	public required Vector3 Hatch { get; init; }
	public required float Radius { get; init; }
	/// <summary>The lid reaches no higher than this, and opens about this point.</summary>
	public required float LidTop { get; init; }
	/// <summary>And no lower than this, for one on top of a cupola that has the same middle.</summary>
	public float LidBottom { get; init; } = float.MinValue;
	public required Vector3 Hinge { get; init; }
	/// <summary>What is further from the middle stays on the ring, for one with handles and bolts around its lid.</summary>
	public float LidRadius { get; init; } = float.MaxValue;
	/// <summary>The space that the gun is in.</summary>
	public required BBox Gun { get; init; }
	/// <summary>Other models that go up and down with it, in place of the gun that was made with the turret.</summary>
	public VehicleShape.Piece[] Added { get; init; } = [];
	public required Vector3 Trunnion { get; init; }
	public required Vector3 Muzzle { get; init; }
	/// <summary>Where its gunner's hands go, and where it throws out its empty cases.</summary>
	public required Vector3 LeftHand { get; init; }
	public required Vector3 RightHand { get; init; }
	public required Vector3 Ejector { get; init; }
}

/// <summary>Missiles that are all alike, on rails side by side, in the model of what they leave.</summary>
internal sealed record MissileShape
{
	/// <summary>Where the finished model of one is in the mount, which points ahead from its nose.</summary>
	public required string Path { get; init; }
	/// <summary>The tips of their noses once they are level.</summary>
	public required Vector3[] Tips { get; init; }
	/// <summary>What lies wholly in this is one, as seen from its nose, but for what does in one of those.</summary>
	public required BBox Box { get; init; }
	public BBox[] Rails { get; init; } = [];
	/// <summary>The same, by where it is on the launcher.</summary>
	public BBox[] Others { get; init; } = [];

	/// <summary>Which of them a part goes with, by where it is once it is level.</summary>
	public int IndexOf( BBox level ) => Others.Any( box => box.Contains( level ) ) ? -1
		: Array.FindIndex( Tips, tip => Box.Contains( level.Translate( -tip ) ) && !Rails.Any( rail => rail.Contains( level.Translate( -tip ) ) ) );
}
