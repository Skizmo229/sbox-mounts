using System;

namespace Source1.Mcv;

/// <summary>
/// A vehicle to drive. The Sandbox game's own vehicles do the driving: it finds the ground under each wheel, and has the engine, gears, brakes,
/// steering, lights, sounds and the driver's hands and feet. Other games load this mount without having any of that, so its parts
/// are only ever asked for by name.
/// </summary>
internal sealed partial record VehicleDefinition
{
	/// <summary>
	/// Where somebody's hips go, and their ankles. They face that far to the left of ahead, on a seat or on the floor. Behind armor they may look out
	/// through a periscope, as there is nothing to see inside.
	/// </summary>
	public readonly record struct Seat( Vector3 Hips, Vector3 Feet, float Yaw = 0, bool IsFloor = false, bool IsStanding = false, bool IsOutside = false,
		Vector3? Periscope = null )
	{
		/// <summary>On a boat, where they go when they get up, if that isn't where they are.</summary>
		public Vector3? Exit { get; init; }

		/// <summary>How far above a seat the middle of their hips is, and an ankle above the floor.</summary>
		const float HipHeight = 4.7f, AnkleHeight = 4.5f;

		/// <summary>On a seat, by the point that they sit on. Their ankles are that far from their hips, as far ahead as the floor is then.</summary>
		public static Seat On( float x, float y, float height, float floor, float reach = 29, float yaw = 0 )
		{
			var hips = new Vector3( x, y, height + HipHeight );
			var drop = hips.z - floor - AnkleHeight;
			return new( hips, hips.WithZ( floor + AnkleHeight ) + Rotation.FromYaw( yaw ).Forward * MathF.Sqrt( MathF.Max( reach * reach - drop * drop, 0 ) ), yaw );
		}

		public static Seat OnFloor( float x, float y, float floor, float yaw ) => On( x, y, floor, floor, 22, yaw ) with { IsFloor = true };

		/// <summary>On the edge of a roof, with their legs over the side.</summary>
		public static Seat OnRoof( float x, float y, float height ) => On( x, y, height, height - 18.5f, 26, MathF.Sign( y ) * 90 ) with { IsOutside = true };

		/// <summary>In an open hatch.</summary>
		public static Seat InHatch( float x, float y, float floor ) => new( new( x, y, floor + 37 ), new( x, y, floor + AnkleHeight ), IsStanding: true, IsOutside: true );

		/// <summary>Rows of the same seat behind each other, each with its mirror image on the right.</summary>
		public static IEnumerable<Seat> Rows( int count, float distance, Seat left ) => Enumerable.Range( 0, count ).SelectMany( row =>
		{
			var back = Vector3.Backward * distance * row;
			var seat = left with { Hips = left.Hips + back, Feet = left.Feet + back };
			return new[] { seat, seat with { Hips = seat.Hips.WithY( -seat.Hips.y ), Feet = seat.Feet.WithY( -seat.Feet.y ), Yaw = -seat.Yaw } };
		} );
	}

	/// <summary>One with a blast fires shells, and the others bullets.</summary>
	public sealed record Gun( string Title, string FireSound, string Flash )
	{
		public string Boom { get; init; }
		/// <summary>For one that throws burning fuel, how far, in inches. A round of it is a gallon.</summary>
		public float FlameReach { get; init; }
		public string LoopSound { get; init; }
		public string StopSound { get; init; }
		public string LoadSound { get; init; }
		public string Casings { get; init; }
		/// <summary>All that there is room for, how much goes in at a time, and the seconds that takes.</summary>
		public required int Capacity { get; init; }
		public int Load { get; init; } = 1;
		public required float LoadTime { get; init; }
		/// <summary>Rounds a second, with a belt in.</summary>
		public float FireRate { get; init; } = 10;
		public required float Damage { get; init; }
		public float Spread { get; init; }
		/// <summary>In newton-seconds.</summary>
		public float Kick { get; init; }
		public float BlastRadius { get; init; }
		/// <summary>In meters a second.</summary>
		public float ShellSpeed { get; init; }
		public bool ShellsFall { get; init; } = true;
		public float Piercing { get; init; }
		public string ShellModel { get; init; }
		public string BlastFamily { get; init; }
		public bool ShellsGlow { get; init; }
		/// <summary>For missiles that are steered: how much faster they get, in meters a second each second, for how many seconds, and what they leave behind them.</summary>
		public float Thrust { get; init; }
		public float BurnTime { get; init; }
		public string ShellTrail { get; init; }
	}

	/// <summary>What a turret does. Its shape says how it goes together.</summary>
	public sealed record TurretDrive
	{
		/// <summary>In degrees a second.</summary>
		public required float TurnSpeed { get; init; }
		public required float TiltSpeed { get; init; }
		/// <summary>In degrees above level.</summary>
		public required Vector2 Pitch { get; init; }
		/// <summary>In degrees to the left of ahead, for one that doesn't go all the way round.</summary>
		public Vector2 Yaw { get; init; } = new( -180, 180 );
		/// <summary>From this far round it has to point this high, over what is behind it.</summary>
		public float RearYaw { get; init; } = 180;
		public float RearPitch { get; init; } = -90;
		/// <summary>Nearer than this to straight ahead it has to point this high, over what is in front of it.</summary>
		public float FrontYaw { get; init; }
		public float FrontPitch { get; init; } = -90;
		/// <summary>How far its barrel slides back, in inches, and the seconds that it takes to come forward again.</summary>
		public float Recoil { get; init; } = 14;
		public float ReturnTime { get; init; } = 0.9f;
		/// <summary>How far to the left its loading tray is out of the way, in degrees, if its shape has one.</summary>
		public float TrayAside { get; init; }
		/// <summary>Inside, seeing through a periscope in the roof that turns with it.</summary>
		public required Seat Gunner { get; init; }
		/// <summary>The gunsight next to the gun.</summary>
		public required Vector3 Sight { get; init; }
		public required float Zoom { get; init; }
		/// <summary>Whether the sight is out in the open, such as rings on the gun, so that the turret stays to be seen through it.</summary>
		public bool IsOpenSight { get; init; }
		public required Gun Main { get; init; }
		public Gun Beside { get; init; }
		/// <summary>Standing in the hatch that has a machine gun on its ring.</summary>
		public Seat TopGunner { get; init; }
		public Gun Top { get; init; }
		/// <summary>In degrees above level, and to the left of ahead.</summary>
		public Vector2 TopPitch { get; init; } = new( -5, 60 );
		public Vector2 TopYaw { get; init; } = new( -180, 180 );
		/// <summary>For one that isn't about the hatch they stand in: how far behind its grips they stand, and where there is floor for that.</summary>
		public float TopArmLength { get; init; }
		public BBox TopFloor { get; init; }
		/// <summary>The others who are in it and turn with it. They come after whoever is at a gun.</summary>
		public Seat[] Crew { get; init; } = [];
	}

	/// <summary>What a gun out in the open does. Its shape says how it goes together.</summary>
	public sealed record MountDrive
	{
		/// <summary>What the facts call it, where there is more than one.</summary>
		public string Name { get; init; } = "Gun";
		/// <summary>In degrees a second, by hand.</summary>
		public float TurnSpeed { get; init; } = 90;
		public float TiltSpeed { get; init; } = 60;
		/// <summary>In degrees above level, and to the left of ahead.</summary>
		public required Vector2 Pitch { get; init; }
		public Vector2 Yaw { get; init; } = new( -180, 180 );
		/// <summary>How far a barrel that slides back does so, in inches, and the seconds that it takes to come forward again.</summary>
		public float Recoil { get; init; }
		public float ReturnTime { get; init; } = 0.9f;
		/// <summary>Nearer than this to straight ahead it has to point this high, over what is in front of it.</summary>
		public float FrontYaw { get; init; }
		public float FrontPitch { get; init; } = -90;
		/// <summary>From this far round it has to point this high, over what is behind it.</summary>
		public float RearYaw { get; init; } = 180;
		public float RearPitch { get; init; } = -90;
		/// <summary>Standing at it.</summary>
		public required Seat Gunner { get; init; }
		/// <summary>Whether they sit still behind it instead of going round with it.</summary>
		public bool IsSeated { get; init; }
		/// <summary>Whether they hold it. Otherwise they work it from where they are.</summary>
		public bool HasHands { get; init; } = true;
		/// <summary>For one who doesn't just turn with it: how far behind the grips they stand, and where there is floor for that.</summary>
		public float ArmLength { get; init; }
		public BBox Floor { get; init; }
		/// <summary>For one with a gunsight.</summary>
		public Vector3? Sight { get; init; }
		public float Zoom { get; init; } = 1;
		public required Gun Main { get; init; }
		public Gun Beside { get; init; }
	}

	/// <summary>The water jets of a boat, or the propeller of one that swings round to steer as they do. Its shape says where they are.</summary>
	public sealed record JetDrive
	{
		public required int Engines { get; init; }
		/// <summary>How much of the push is left going astern, and whether a steering key by itself turns it where it is.</summary>
		public float Astern { get; init; } = 0.45f;
		public bool TurnsWhereItIs { get; init; } = true;
		/// <summary>What it says about what drives it, how it stops and how it turns, for one that isn't water jets.</summary>
		public string Kind { get; init; }
		public string Stopping { get; init; } = "A few boat lengths";
		public string Turning { get; init; } = "In its own length";
		/// <summary>What all of them move together at full power, in cubic meters a second, and the share of the power that ends up in that.</summary>
		public required float Flow { get; init; }
		public required float PumpShare { get; init; }
		/// <summary>How far they turn, in degrees.</summary>
		public required float Deflection { get; init; }
		/// <summary>How deep the real boat is in the water with all its load, in feet.</summary>
		public required float Draft { get; init; }
	}

	/// <summary>The oars of a boat, and whoever rows them. Its shape says where they are.</summary>
	public sealed record Rowing
	{
		/// <summary>What they can keep up, in watts, and the strokes a minute that takes.</summary>
		public required float Watts { get; init; }
		public required float StrokeRate { get; init; }
		/// <summary>How far back and forth the oars swing in a stroke, and tip to lift the blades out, in degrees.</summary>
		public float Sweep { get; init; } = 15;
		public float Lift { get; init; } = 11;
		/// <summary>How deep the real boat is in the water with all its load, in feet.</summary>
		public required float Draft { get; init; }
	}

	/// <summary>The middle of the open end of its exhaust, and which way that points.</summary>
	public readonly record struct Pipe( Vector3 End, Vector3 Direction );

	public required string Name { get; init; }
	public required string Title { get; init; }
	public required VehicleShape Shape { get; init; }
	public required Vector3 MassCenter { get; init; }

	// What the real one does. Speeds are in miles per hour.
	public required float Horsepower { get; init; }
	/// <summary>The share of it that gets to the wheels. An engine's power is measured without what its fan, the gears and the axles take.</summary>
	public float WheelPower { get; init; } = 1;
	/// <summary>The engine speed that it has all that power at, which is also as fast as it turns.</summary>
	public required float MaxRpm { get; init; }
	/// <summary>The engine speed at the most that the manual allows in each gear.</summary>
	public required float ShiftRpm { get; init; }
	public required List<float> Gears { get; init; }
	/// <summary>How much slower and stronger the gears for steep ground are.</summary>
	public float LowRange { get; init; } = 1;
	/// <summary>How many times harder it pulls from a standstill with a torque converter, and what share of its weight it takes to keep tracks turning.</summary>
	public float Stall { get; init; } = 1;
	public float RollingResistance { get; init; }
	public required float AxleRatio { get; init; }
	/// <summary>Whether its front wheels pull too.</summary>
	public bool FrontDrive { get; init; } = true;
	/// <summary>The radius of a real tyre, or of the wheel that pulls a track, in inches. A model's are often bigger, and would gear it higher.</summary>
	public required float TyreRadius { get; init; }
	public required float TopSpeed { get; init; }
	public required float ReverseSpeed { get; init; }
	/// <summary>How wide the tightest circle is that its outer front wheel goes round, in feet.</summary>
	public required float TurningCircle { get; init; }
	/// <summary>How hard it brakes, as a share of gravity.</summary>
	public required float Braking { get; init; }
	/// <summary>In square meters.</summary>
	public required float DragArea { get; init; }

	public JetDrive Jets { get; init; }
	public Rowing Oars { get; init; }
	/// <summary>For one that runs on land and swims too, its top speed in the water, in miles per hour. Its jets are what push it there.</summary>
	public float WaterSpeed { get; init; }
	/// <summary>Whether it only goes on water.</summary>
	bool IsBoat => Shape.Hull is not null && Shape.Tracks is null;

	/// <summary>The height of its roof, for one with something thin that stands much higher.</summary>
	public float Roof { get; init; }
	/// <summary>Whether it has no roof, so that whoever rides next to the driver can hold their gun up.</summary>
	public bool IsOpen { get; init; }
	public required Seat Driver { get; init; }
	public Seat[] Passengers { get; init; } = [];
	/// <summary>Whoever sits at its guns comes before the passengers, as the second one in and the third.</summary>
	public TurretDrive Turret { get; init; }
	/// <summary>One for each that its shape has.</summary>
	public MountDrive[] Mounts { get; init; } = [];
	/// <summary>Seats in a closed hold, for whoever presses use at this hatch behind it.</summary>
	public Seat[] Inside { get; init; } = [];
	public BBox Hatch { get; init; }
	/// <summary>The left one. The right one mirrors it, unless it is somewhere else.</summary>
	public required Vector3 Headlight { get; init; }
	public Vector3? OtherHeadlight { get; init; }
	/// <summary>Nothing for a model that has none.</summary>
	public Pipe? Exhaust { get; init; }
	/// <summary>Whether it has no lamps at all.</summary>
	public bool IsDark { get; init; }
	public bool IsDiesel { get; init; }
	/// <summary>What is heard of its engine: how many cylinders that has, and whether each fires every time round or every other time.</summary>
	public int Cylinders { get; init; } = 4;
	public bool IsTwoStroke { get; init; }
	/// <summary>How fast it turns when the driver leaves it alone. A share of the most for most of them.</summary>
	public float IdleRpm { get; init; }
	/// <summary>For a tractor, the middle of the plate that a semi-trailer lies on.</summary>
	public Vector3? FifthWheel { get; init; }
	/// <summary>What the facts say about one that is towed.</summary>
	public string Load { get; init; }
	/// <summary>What one wheel weighs, in kilograms.</summary>
	public float WheelMass { get; init; } = 40;
	/// <summary>How many times stiffer than those of a truck its springs are.</summary>
	public float Stiffness { get; init; } = 1;

	const string Vehicle = "FourWheelVehicle", Camera = "VehicleCamera", Sounds = "VehicleSounds", Lights = "VehicleLights";
	/// <summary>The vehicle that Sandbox comes with. All but its engine is heard of it: the horn, the tyres, what it bumps into.</summary>
	const string Stock = "vehicles/buggy/buggy.prefab";

	/// <summary>Whether the game that is running has what they drive with. Only the Sandbox game does.</summary>
	static bool CanDrive => Game.TypeLibrary.GetType<Component>( Vehicle ) is not null;

	/// <summary>Only its guns with their seats, to be put on something else. It isn't listed anywhere.</summary>
	internal EntityDefinition GunEntity( string mount ) => new( mount, EntityKind.Building, Name, Title, Shape.Path, null )
	{
		Build = p =>
		{
			for ( var i = 0; i < Mounts.Length; i++ ) AddMount( p.Root, mount, i, new BBox( new Vector3( -40, -40, 0 ), new Vector3( 40, 40, 60 ) ) );
			VehicleGunSettings.AddTo( p.Root );
		}
	};

	internal EntityDefinition Entity( string mount ) => new( mount, EntityKind.Building, Name, Title, Shape.Whole.Path, null )
	{
		Build = p =>
	{
		if ( CanDrive )
		{
			Build( p.Root, mount );
			FinishBike( p.Root, mount );
		}
		// It's only parked in any other.
		else p.Root.AddComponent<Prop>().Model = Model.Load( $"mount://{mount}/{Shape.Whole.Path}.vmdl" );
	}
	};

	/// <summary>One that has no engine and nobody to drive it, only wheels and something to pull it by.</summary>
	void BuildTrailer( GameObject root, string mount )
	{
		root.NetworkMode = NetworkMode.Object;
		var model = Model.Load( $"mount://{mount}/{Shape.Path}.vmdl" );
		root.AddComponent<Prop>().Model = model;
		var renderer = root.AddComponent<SkinnedModelRenderer>();
		renderer.Model = model;
		renderer.UseAnimGraph = false;
		renderer.CreateBoneObjects = true;
		root.AddComponent<ModelCollider>().Model = model;
		var body = root.AddComponent<Rigidbody>();
		body.MassOverride = Shape.Mass;
		root.AddComponent<PropDamage>();
		var health = root.AddComponent<VehicleHealth>();
		health.WreckYaw = Shape.Yaw;
		health.Charred = [.. Shape.Wreck.Where( piece => piece.Charred ).Select( piece => $"mount://{mount}/{piece.Path}.vmdl" )];

		if ( Shape.Trailer.IsFixed )
		{
			AddGuns();
			return;
		}
		var trailer = root.AddComponent<VehicleTrailer>();
		trailer.MassCenter = MassCenter;
		var isSingle = Shape.FrontWheel == Shape.RearWheel;
		trailer.Axles = isSingle ? [Shape.RearWheel] : [Shape.FrontWheel, Shape.RearWheel];
		trailer.Bones = isSingle ? ["wheel_rl", "wheel_rr"] : ["wheel_fl", "wheel_fr", "wheel_rl", "wheel_rr"];
		(trailer.Radius, trailer.Width, trailer.Eye, trailer.IsSemi) = (Shape.WheelRadius, Shape.WheelWidth, Shape.Trailer.Eye, Shape.Trailer.IsSemi);
		(trailer.Body, trailer.Title) = (renderer, Load is null ? Title : $"{Title}, {Load}");
		trailer.TowHeight = Shape.Trailer.TowHeight > 0 ? Shape.Trailer.TowHeight : Shape.Trailer.Eye.z;
		if ( Shape.Trailer.FoldsPath is { } folds )
		{
			var legs = AddWorks( root, "legs", Shape.Trailer.FoldBones, $"mount://{mount}/{folds}.vmdl" );
			trailer.Legs = [.. Shape.Trailer.Folds.Select( ( _, i ) => legs.Bones[TrailerShape.FoldBone( i )] )];
			trailer.Folds = [.. Shape.Trailer.Folds.Select( fold => new Vector4( fold.Axis, fold.Degrees ) )];
			trailer.Feet = [.. Shape.Trailer.Feet];
			trailer.Raises = [.. Shape.Trailer.Folds.Select( fold => fold.Up )];
		}
		AddGuns();
		if ( Shape.Trailer.Path is { } path )
			trailer.Drawbar = AddWorks( root, "drawbar_model", Shape.Trailer.Bones, $"mount://{mount}/{path}.vmdl" ).Bones[TrailerShape.DrawbarBone];

		// A gun, which somebody can stand at.
		void AddGuns()
		{
			if ( Turret is null && Mounts.Length == 0 ) return;
			var crew = root.AddComponent<VehicleCrew>();
			crew.Passengers = [.. Turret is null ? [] : AddTurret( root, mount, null, model.Bounds ), .. Mounts.Select( ( _, i ) => AddMount( root, mount, i, model.Bounds ) )];
			health.Crew = crew;
			VehicleGunSettings.AddTo( root );
		}
	}

	void Build( GameObject root, string mount )
	{
		if ( Shape.Trailer is not null )
		{
			BuildTrailer( root, mount );
			return;
		}
		root.NetworkMode = NetworkMode.Object;
		// The renderer takes these on as the model's bones, if they are there before it is. What is in them moves along.
		var steering = AddPoint( AddPoint( root, VehicleShape.Body, Transform.Zero ), VehicleShape.Steering, Transform.Zero );
		var model = Model.Load( $"mount://{mount}/{Shape.Path}.vmdl" );
		// The wheels can hang lower than the ground.
		var bounds = model.Bounds;
		root.AddComponent<Prop>().Model = model;
		var renderer = root.AddComponent<SkinnedModelRenderer>();
		renderer.Model = model;
		renderer.UseAnimGraph = false;
		renderer.CreateBoneObjects = true;
		var solid = root.AddComponent<ModelCollider>();
		solid.Model = model;
		// Wet and smooth, a boat slides back off a bank that it ran up.
		if ( IsBoat ) solid.Friction = 0.05f;
		var body = root.AddComponent<Rigidbody>();
		body.MassOverride = Shape.Mass;
		body.EnhancedCcd = true;

		var crew = root.AddComponent<VehicleCrew>();
		// Whoever steers a long-tail walks its tiller round as it swings, so their place goes with that.
		var cycle = Shape.Cycle is { } half ? AddWorks( root, "cycle", half.Bones, $"mount://{mount}/{half.Path}.vmdl" ) : null;
		var swinging = Shape.Motor is { } turns ? AddPoint( root, "motor", new( turns.Pivot ) ) : cycle?.Bones[CycleShape.Frame];
		crew.Driver = AddSeat( root, "driver_seat", "Drive", Driver, bounds, on: swinging is null ? null : AddPoint( swinging, "driver_seat", new( -(Shape.Cycle?.Pivot ?? Shape.Motor.Pivot) ) ) );
		crew.Passengers = [.. Turret is null ? [] : AddTurret( root, mount, crew.Driver, bounds ),
			.. Mounts.Select( ( _, i ) => AddMount( root, mount, i, bounds ) ), .. Passengers.Select( ( seat, i ) => AddSeat( root, $"passenger_seat_{i + 1}", "Ride", seat, bounds ) )];
		VehicleGunSettings.AddTo( root );
		crew.Inside = [.. Inside.Select( ( seat, i ) => AddSeat( root, $"inside_seat_{i + 1}", "Ride inside", seat, bounds, true ) )];
		crew.Hatch = Hatch;
		// Anything with four wheels or tracks can pull something. Its frame ends where it does.
		(crew.CanTow, crew.FifthWheel) = (!IsBoat && Bike is null && Shape.Cycle is null, FifthWheel);
		crew.Hitch = new( bounds.Mins.x - 1, 0, 0 );

		if ( Shape.Paint is { } coat )
		{
			var paint = root.AddComponent<VehiclePaint>();
			paint.PaintColor = paint.Own = coat.Own;
			paint.Base = coat.Base;
			paint.Material = coat.Panels.Length > 0 ? coat.Material + VehiclePaint.PanelSuffix : coat.Material;
			paint.Repainted = coat.Repainted is null ? null : $"mount://{mount}/materials/models/props_vehicles/{coat.Repainted}.vmt.vmat";
		}

		root.AddComponent<PropDamage>();
		var health = root.AddComponent<VehicleHealth>();
		health.Crew = crew;
		health.WreckYaw = Shape.Yaw;
		health.Charred = [.. Shape.Wreck.Where( piece => piece.Charred ).Select( piece => $"mount://{mount}/{piece.Path}.vmdl" )];

		var stock = GameObject.GetPrefab( Stock );
		var vehicle = new Part( root, Vehicle );
		AddTuning( vehicle );
		vehicle.Set( "Seat", crew.Driver );
		// No button for it either, so that nothing comes of it when somebody turns it up in the settings.
		vehicle.SetButton( "Boost", "" );
		var hull = Shape.Hull is null ? null : AddHull( root, vehicle, mount );
		var (motor, hands) = Oars is not null ? (null, AddOars( root, hull, mount )) : Shape.Motor is not null ? AddMotor( root, swinging, hull, mount ) : default;
		if ( Shape.Tracks is not null ) AddTracks( root, vehicle, mount );
		else if ( hull is null ) AddRunningGear( root, vehicle );
		if ( Shape.Spade is not null ) AddSpade( root, vehicle, crew, mount );
		if ( Shape.Lift is not null ) AddLift( root, crew, mount );
		var display = root.AddComponent<VehicleDisplay>();
		display.Vehicle = vehicle.Component;
		display.Crew = crew;
		display.Health = health;
		display.Name = Title;
		display.Facts = Facts;
		display.MaxRpm = MaxRpm;
		display.RedLine = ShiftRpm;
		display.Hull = hull;
		AddGrips( vehicle, root, steering, hands );
		if ( Shape.TandemWheels is { Length: > 0 } wheels )
		{
			var tandem = root.AddComponent<VehicleTandem>();
			tandem.Radius = Shape.WheelRadius;
			tandem.Wheels = wheels.ToDictionary( wheel => wheel.Name, wheel => wheel.Hub );
		}
		// The stock one has a jeep's size. The camera goes further back for anything longer or higher.
		var (longer, higher) = (MathF.Max( bounds.Size.x - 150, 0 ), MathF.Max( (Roof > 0 ? Roof : bounds.Maxs.z) - 76, 0 ));
		new Part( root, Camera ).CopyFrom( stock ).Set( "Distance", 230 + longer ).Set( "Height", 120 + higher + longer * 0.2f ).Set( "LookHeight", 75 + higher * 0.6f );
		// Oars make no sound but where they go in and out of the water, and nothing on the boat gives light.
		if ( Oars is not null ) return;
		// The stock one is a racing engine that bangs whenever it changes up or slows down. These only do when their exhaust says so. Belts and water don't screech.
		var sounds = new Part( root, Sounds ).CopyFrom( stock, HasTyres ? ["States"] : ["States", "SkidSound"] ).Set( "Vehicle", vehicle.Component ).Set( "Exhaust", root )
			.Set( "ShiftPops", false ).Set( "LimiterRate", 0f ).Set( "CrackleRate", 0f );
		if ( cycle is not null )
		{
			FinishCycle( root, cycle );
			return;
		}
		AddEngine( root, mount, vehicle, hull );
		if ( Exhaust is { } pipe )
		{
			var exhaust = root.AddComponent<VehicleExhaust>();
			exhaust.Vehicle = vehicle.Component;
			exhaust.Sounds = sounds.Component;
			exhaust.Hull = hull;
			// On a motor that swings round, it goes with that.
			exhaust.Pipe = AddPoint( motor ?? root, "exhaust", new( pipe.End - (motor is null ? Vector3.Zero : Shape.Motor.Pivot), Rotation.LookAt( pipe.Direction ) ) );
			exhaust.MountName = mount;
			exhaust.IsDiesel = IsDiesel;
			exhaust.MaxRpm = MaxRpm;
			exhaust.Size = MathF.Sqrt( Horsepower / 60 ).Clamp( 0.7f, 1.6f );
			sounds.Set( "Exhaust", exhaust.Pipe );
		}
		// The button of the stock one's horn fires the guns.
		if ( Turret is not null || Mounts.Length > 0 ) sounds.SetButton( "Horn", "Reload" );
		if ( IsDark ) return;
		new Part( root, Lights ).CopyFrom( stock ).Set( "Vehicle", vehicle.Component )
			.Set( "LowBeams", AddHeadlights( root, "headlight", shadows: true ) ).Set( "HighBeams", AddHeadlights( root, "high_beam", shadows: false ) );
	}

	void AddEngine( GameObject root, string mount, Part vehicle, VehicleHull hull )
	{
		var engine = root.AddComponent<VehicleEngine>();
		(engine.Vehicle, engine.Hull, engine.MountName, engine.MaxRpm) = (vehicle.Component, hull, mount, MaxRpm);
		engine.IdleRpm = IdleRpm > 0 ? IdleRpm : MathF.Max( MaxRpm * (IsDiesel ? 0.24f : 0.18f), IsDiesel ? 450 : 600 );
		// A big engine has two pipes, with half of its cylinders in each.
		var beats = MaxRpm * Cylinders / (IsTwoStroke ? 60 : 120);
		while ( beats > 190 ) beats /= 2;
		engine.Beats = beats;
		engine.Kind = Cylinders == 1 ? IsTwoStroke ? VehicleEngine.Kinds.TwoStroke : VehicleEngine.Kinds.Single
			: IsDiesel ? VehicleEngine.Kinds.Diesel : Cylinders > 4 ? VehicleEngine.Kinds.Truck : VehicleEngine.Kinds.Car;
		engine.Volume = MathF.Pow( Horsepower / 100, 0.2f ).Clamp( 0.5f, 1.3f );
		engine.HasTracks = Shape.Tracks is not null;
	}

	Dictionary<string, string> Facts
	{
		get
		{
			var facts = Drives;
			if ( WaterSpeed > 0 && Jets is { } swimming ) facts["In water"] = $"{WaterSpeed:0.#} mph ({WaterSpeed * 1.609f:0.#} km/h), {swimming.Kind ?? "water jets"}";
			foreach ( var (name, gun) in Mounts.Select( mount => (mount.Name, mount.Main) ) )
			{
				facts[name] = $"{gun.Title}, {gun.Capacity:N0} {(gun.BlastRadius > 0 ? "shells" : "rounds")}";
				if ( gun.Load == 1 ) facts["Reloading"] = $"{gun.LoadTime:0.#} s";
			}
			if ( Turret is not { } turret ) return facts;
			facts["Main gun"] = $"{turret.Main.Title}, {turret.Main.Capacity} {(turret.Main.FlameReach > 0 ? "gallons" : "shells")}";
			if ( turret.Main.FlameReach > 0 ) facts["Burns for"] = $"{turret.Main.Capacity / turret.Main.FireRate:0} s";
			else if ( Shape.Turret.Muzzles.Length > 0 ) facts["Reloading"] = $"{turret.Main.LoadTime:0.#} s for all {turret.Main.Load}";
			else if ( turret.Main.Load == 1 ) facts["Reloading"] = $"{turret.Main.LoadTime:0.#} s";
			else facts["Rate of fire"] = $"{turret.Main.FireRate * 60:0} a minute";
			var across = turret.Yaw.y - turret.Yaw.x;
			facts["Turret"] = across >= 360 ? $"{360 / turret.TurnSpeed:0} s to go round" : $"{across / turret.TurnSpeed:0} s across its {across:0} degrees";
			return facts;
		}
	}

	/// <summary>Whether it runs on wheels that can be seen.</summary>
	bool HasTyres => Shape.Tracks is null && Shape.Hull is null;

	/// <summary>In miles per hour.</summary>
	const float Knot = 1.1508f;

	Dictionary<string, string> Drives => Oars is { } oars ? new()
	{
		["Rowed by"] = "One standing at the stern, with two crossed oars",
		["Power"] = $"About {oars.Watts:0} W ({oars.Watts / 745.7f:0.0#} hp), {oars.StrokeRate:0} strokes a minute",
		["Weight"] = $"{MathF.Round( Shape.Mass / 4.5359f ) * 10:N0} lb ({Shape.Mass:N0} kg)",
		["Top speed"] = $"{TopSpeed / Knot:0.#} knots ({TopSpeed:0.#} mph)",
		["Stopping"] = "Within its length, holding water",
		["Turning"] = "Where it is, one oar backwards",
		["Draft"] = $"{oars.Draft:0.#} ft ({oars.Draft * 0.3048f:0.0} m)"
	} : Jets is { } jets && IsBoat ? new()
	{
		["Power"] = $"{jets.Engines} x {Horsepower / jets.Engines:0} hp at {MaxRpm:N0} rpm",
		["Weight"] = $"{MathF.Round( Shape.Mass / 4.5359f ) * 10:N0} lb ({Shape.Mass:N0} kg)",
		["Top speed"] = $"{TopSpeed / Knot:0.#} knots ({TopSpeed:0} mph)",
		["Drive"] = jets.Kind ?? $"{jets.Engines} water jets",
		["Stopping"] = jets.Stopping,
		["Turning"] = jets.Turning,
		["Draft"] = $"{jets.Draft:0.#} ft ({jets.Draft * 0.3048f:0.0} m)"
	} : new()
	{
		["Power"] = $"{Horsepower:0} hp at {MaxRpm:N0} rpm",
		["Weight"] = $"{MathF.Round( Shape.Mass / 4.5359f ) * 10:N0} lb ({Shape.Mass:N0} kg)",
		["Top speed"] = $"{TopSpeed:0} mph ({TopSpeed * 1.609f:0} km/h)",
		["In reverse"] = $"{ReverseSpeed:0} mph ({ReverseSpeed * 1.609f:0} km/h)",
		["Gears"] = $"{Gears.Count} forward, 1 reverse{(LowRange > 1 ? ", low range" : "")}",
		["Drive"] = Shape.Tracks is not null ? "Tracks" : FrontDrive ? Shape.Tandem > 0 ? "All six wheels" : "All four wheels" : "Rear wheels",
		["Turning circle"] = $"{TurningCircle:0} ft ({TurningCircle * 0.3048f:0.0} m)"
	};

	/// <summary>The sideways pull that tyres hold on a dry road, and that they keep up while they slide, as shares of gravity.</summary>
	const float Grip = 0.75f, SlidingGrip = 0.55f;
	/// <summary>The friction of most ground, which a tyre's own is multiplied by.</summary>
	const float GroundFriction = 0.8f;
	/// <summary>In inches per second squared. The Sandbox's vehicles fall faster than anything real, which no real engine could pull uphill.</summary>
	const float Gravity = 386.1f;
	/// <summary>For each kilogram on them, in newtons per meter. Four of them bounce a little under twice a second, as a truck's leaf springs do.</summary>
	const float Springs = 30;

	/// <summary>How hard the engine pulls in a gear of 1 to 1, in meters per second squared.</summary>
	float Pull
	{
		get
		{
			// Power is turning force times speed. One horsepower is 745.7 watts, and there are 39.37 inches to a meter.
			var torque = Horsepower * WheelPower * 745.7f / (MaxRpm / 60 * MathF.Tau);
			return torque * AxleRatio / (TyreRadius / 39.37f) / Shape.Mass;
		}
	}

	void AddRunningGear( GameObject root, Part vehicle )
	{
		var gear = root.AddComponent<VehicleRunningGear>();
		gear.Vehicle = vehicle.Component;
		gear.DragArea = DragArea;
		gear.Gears = Gears.ToList();
		gear.LowRange = LowRange;
		gear.FrontDrive = FrontDrive;
		gear.Pull = Pull;
		var wheelbase = Shape.FrontWheel.x - Shape.RearWheel.x;
		gear.FrontLoad = (MassCenter.x - Shape.RearWheel.x) / wheelbase;
		gear.Height = MassCenter.z / wheelbase;
	}

	VehicleHull AddHull( GameObject root, Part vehicle, string mount )
	{
		root.Tags.Add( VehicleHull.NoWaterTag );
		var hull = root.AddComponent<VehicleHull>();
		hull.Vehicle = vehicle.Component;
		hull.Sections = [.. Shape.Hull.Sections];
		hull.Nozzles = [.. Shape.Hull.Nozzles];
		hull.Intake = Shape.Hull.Intake;
		(hull.Skims, hull.Grip, hull.FormDrag, hull.Keel) = (Shape.Hull.Skims, Shape.Hull.Grip, Shape.Hull.FormDrag, Shape.Hull.Keel);
		(hull.IsAmphibious, hull.WaterSpeed, hull.ModelScale) = (!IsBoat, WaterSpeed, Shape.Hull.ModelScale);
		(hull.Horsepower, hull.MaxRpm, hull.DragArea) = (Horsepower, MaxRpm, DragArea);
		if ( Jets is { } jets )
			(hull.Flow, hull.PumpShare, hull.Deflection, hull.AsternShare, hull.TurnsWhereItIs) = (jets.Flow, jets.PumpShare, jets.Deflection, jets.Astern, jets.TurnsWhereItIs);
		if ( Oars is { } oars )
		{
			var shape = Shape.Oars;
			(hull.RowingPower, hull.StrokeRate) = (oars.Watts, oars.StrokeRate);
			hull.Blades = [.. new[] { 0, 1 }.Select( side => shape.Turning( side ) + shape.Lying( side ).Forward * shape.Reach )];
		}
		var wake = root.AddComponent<VehicleWake>();
		wake.Hull = hull;
		wake.MountName = mount;
		return hull;
	}

	/// <summary>The oars, each where it turns, and the hands that row them: the left one, which rows the right oar, and the right one.</summary>
	(GameObject Left, GameObject Right) AddOars( GameObject root, VehicleHull hull, string mount )
	{
		var shape = Shape.Oars;
		var model = Model.Load( $"mount://{mount}/{shape.Path}.vmdl" );
		var oars = root.AddComponent<VehicleOars>();
		(oars.Hull, oars.Wake, oars.MountName) = (hull, root.GetComponent<VehicleWake>(), mount);
		(oars.Sweep, oars.Lift, oars.Tip) = (Oars.Sweep, Oars.Lift, shape.Length - shape.Back);
		foreach ( var side in new[] { 0, 1 } )
		{
			var rest = shape.Lying( side );
			var oar = AddPoint( root, side == 0 ? "oar_left" : "oar_right", new( shape.Turning( side ), rest ) );
			var renderer = oar.AddComponent<SkinnedModelRenderer>();
			renderer.Model = model;
			renderer.UseAnimGraph = false;
			oars.Oars.Add( oar );
			oars.Rest.Add( rest );
			oars.Inboard.Add( shape.Inboard( side ) );
			// Gripped from above, pushing ahead.
			oars.Hands.Add( AddPoint( root, side == 0 ? "hand_right" : "hand_left", new( shape.Holding( side ), Rotation.FromRoll( 90 ) * Rotation.LookAt( new( 0.985f, -0.174f, 0.171f ), new( -0.174f, -0.985f, 0 ) ) ) ) );
		}
		return (oars.Hands[1], oars.Hands[0]);
	}

	/// <summary>The motor that swings round on the stern, its propeller, and the hands on its tiller.</summary>
	(GameObject Motor, (GameObject Left, GameObject Right) Hands) AddMotor( GameObject root, GameObject motor, VehicleHull hull, string mount )
	{
		var shape = Shape.Motor;
		SkinnedModelRenderer Show( GameObject holder, string path )
		{
			var renderer = holder.AddComponent<SkinnedModelRenderer>();
			renderer.Model = Model.Load( $"mount://{mount}/{path}.vmdl" );
			renderer.UseAnimGraph = false;
			return renderer;
		}
		Show( motor, shape.Path );
		var propeller = AddPoint( motor, "propeller", new( shape.Hub - shape.Pivot, Rotation.LookAt( shape.Shaft ) ) );
		Show( propeller, shape.PropellerPath );
		var turning = root.AddComponent<VehicleMotor>();
		(turning.Hull, turning.Motor, turning.Propeller, turning.Hub) = (hull, motor, propeller, shape.Hub);
		if ( shape.Fuel is { } fuel )
		{
			var hose = new GameObject( root, true, "fuel_hose" );
			var line = hose.AddComponent<LineRenderer>();
			line.UseVectorPoints = true;
			line.VectorPoints = [fuel.Start, fuel.End];
			// Each side of it is this far from its middle.
			line.Width = fuel.Thickness / 2;
			line.Color = fuel.Color;
			line.Opaque = true;
			line.CastShadows = true;
			line.Face = SceneLineObject.FaceMode.Camera;
			var sagging = hose.AddComponent<VehicleHose>();
			(sagging.From, sagging.Start, sagging.Leaving) = (motor, fuel.Start - shape.Pivot, fuel.Leaving);
			(sagging.End, sagging.Entering, sagging.Length) = (fuel.End, fuel.Entering, fuel.Length);
		}
		// Gripped from above, as a handlebar.
		var grip = Rotation.FromRoll( 90 ) * Rotation.LookAt( new( 0.985f, -0.174f, 0.171f ), new( -0.174f, -0.985f, 0 ) );
		return (motor, (AddPoint( motor, "hand_left", new( shape.LeftHand - shape.Pivot, grip ) ), AddPoint( motor, "hand_right", new( shape.RightHand - shape.Pivot, grip ) )));
	}

	void AddTracks( GameObject root, Part vehicle, string mount )
	{
		var shape = Shape.Tracks;
		var belts = AddPoint( root, "tracks", Transform.Zero ).AddComponent<SkinnedModelRenderer>();
		belts.Model = Model.Load( $"mount://{mount}/{shape.Path}.vmdl" );
		belts.UseAnimGraph = false;
		var tracks = root.AddComponent<VehicleTracks>();
		tracks.Vehicle = vehicle.Component;
		tracks.Belts = belts;
		tracks.RoadWheels = shape.RoadWheels.ToList();
		tracks.RoadWheelRadius = Shape.WheelRadius;
		tracks.BeltWidth = shape.BeltWidth;
		tracks.Sprocket = shape.Sprocket;
		tracks.SprocketRadius = shape.SprocketRadius;
		tracks.SprocketTeeth = shape.SprocketTeeth;
		tracks.Idler = shape.Idler ?? shape.RoadWheels[^1];
		tracks.IsIdlerSprung = shape.Idler is null;
		// The belt is as thick there as under the wheels.
		tracks.IdlerRadius = shape.Idler is null ? Shape.WheelRadius : shape.IdlerRadius + Shape.WheelRadius - shape.RoadWheelRadius;
		tracks.Sag = TrackSag;
		tracks.Jounce = TrackJounce;
		tracks.Pull = Pull;
		tracks.Horsepower = Horsepower * WheelPower;
		tracks.Stall = Stall;
		tracks.Gears = Gears.ToList();
		tracks.TopSpeed = TopSpeed;
		tracks.RollingResistance = RollingResistance;
		tracks.Braking = Braking;
		tracks.Grip = Grip;
		tracks.DragArea = DragArea;

		// Nothing solid is there for shots to meet, as it would catch on the ground. At both ends the belts are off it.
		var (front, rear, radius, half) = (Shape.FrontWheel, Shape.RearWheel, Shape.WheelRadius, shape.BeltWidth / 2);
		var top = MathF.Max( shape.Sprocket.z + shape.SprocketRadius, tracks.Idler.z + tracks.IdlerRadius );
		var (first, last) = (MathF.Max( shape.Sprocket.x + shape.SprocketRadius, tracks.Idler.x + tracks.IdlerRadius ),
			MathF.Min( shape.Sprocket.x - shape.SprocketRadius, tracks.Idler.x - tracks.IdlerRadius ));
		foreach ( var y in new[] { front.y, -front.y } )
		{
			AddTarget( root, new( new Vector3( rear.x - radius, y - half, 0 ), new Vector3( front.x + radius, y + half, top ) ) );
			AddTarget( root, new( new Vector3( last, y - half, radius ), new Vector3( first, y + half, top ) ) );
		}
	}

	/// <summary>The spade that holds it while it fires.</summary>
	void AddSpade( GameObject root, Part vehicle, VehicleCrew crew, string mount )
	{
		var shape = Shape.Spade;
		var works = AddWorks( root, "spade", shape.Bones, $"mount://{mount}/{shape.Path}.vmdl" );
		var spade = root.AddComponent<VehicleSpade>();
		(spade.MountName, spade.Vehicle, spade.Crew, spade.Blade) = (mount, vehicle.Component, crew, works.Bones[SpadeShape.Blade]);
		spade.Tubes = [.. SpadeShape.Tubes.Select( bone => works.Bones[bone] )];
		spade.Rods = [.. SpadeShape.Rods.Select( bone => works.Bones[bone] )];
		(spade.Hinge, spade.Cylinder, spade.Pin, spade.Angle, spade.Edge) = (shape.Hinge, shape.Cylinder, shape.Pin, shape.Angle, shape.Edge);
		foreach ( var part in shape.Solids )
		{
			AddTarget( root, part, spade.Blade, shape.Hinge );
			var solid = AddPoint( root, "spade_solid", new( part.Center ) ).AddComponent<BoxCollider>();
			solid.Scale = part.Size;
			spade.Solids.Add( solid );
		}
		// It is still switched off while it is put together.
		if ( root.Components.Get<VehicleTurret>( FindMode.EverythingInSelf ) is { } turret ) (spade.Turret, turret.Spade) = (turret, spade);
		if ( root.Components.Get<VehicleTracks>( FindMode.EverythingInSelf ) is { } tracks ) tracks.Spade = spade;
	}

	/// <summary>The forks of a forklift, and what raises them.</summary>
	void AddLift( GameObject root, VehicleCrew crew, string mount )
	{
		var shape = Shape.Lift;
		var works = AddWorks( root, "lift", shape.Bones, $"mount://{mount}/{shape.Path}.vmdl" );
		var lift = root.AddComponent<VehicleLift>();
		(lift.Crew, lift.Forks, lift.Mast, lift.Most) = (crew, works.Bones[LiftShape.ForkBone], works.Bones[LiftShape.MastBone], shape.Most);
		var tines = BBox.FromPoints( shape.Solids.SkipLast( 1 ).SelectMany( part => part.Corners ) );
		lift.Load = new( tines.Mins.WithZ( tines.Maxs.z ), tines.Maxs + Vector3.Up * 3 );
		foreach ( var part in shape.Solids ) works.On( LiftShape.ForkBone, "fork_solid", part.Center ).AddComponent<BoxCollider>().Scale = part.Size;
	}

	/// <summary>How far ahead the lines of a turret's many barrels cross, in inches.</summary>
	const float Crossing = 6000;

	/// <summary>The turret with its guns, which turns on every machine as the host says, and the seats of whoever points them.</summary>
	VehicleSeat[] AddTurret( GameObject root, string mount, VehicleSeat driver, BBox vehicle )
	{
		var shape = Shape.Turret;
		var works = AddWorks( root, "turret", shape.Bones, $"mount://{mount}/{shape.Path}.vmdl" );
		var bones = works.Bones;

		var turret = root.AddComponent<VehicleTurret>();
		turret.Gunner = AddGunner( root, "gunner_seat", Turret.Gunner, vehicle, turret, works.On( TurretShape.Turn, "gunner_seat", Vector3.Zero ) );
		turret.StandIn = driver;
		(turret.Turn, turret.Tilt, turret.Barrel) = (bones[TurretShape.Turn], bones[TurretShape.Gun], bones[TurretShape.Barrel]);
		(turret.TurnSpeed, turret.TiltSpeed, turret.PitchRange, turret.YawRange) = (Turret.TurnSpeed, Turret.TiltSpeed, Turret.Pitch, Turret.Yaw);
		(turret.RearYaw, turret.RearPitch, turret.FrontYaw, turret.FrontPitch) = (Turret.RearYaw, Turret.RearPitch, Turret.FrontYaw, Turret.FrontPitch);
		(turret.Recoil, turret.ReturnTime, turret.Above) = (Turret.Recoil, Turret.ReturnTime, shape.Muzzle.z - shape.Trunnion.z);
		if ( shape.Tray is not null ) (turret.Tray, turret.TrayAside) = (bones[TurretShape.LoadingTray], Turret.TrayAside);
		turret.Sight = works.On( TurretShape.Gun, "sight", Turret.Sight );
		turret.Zoom = Turret.Zoom;
		if ( !Turret.IsOpenSight ) turret.Hull = works.Renderer;
		turret.OutsideDistance = 380;
		var main = AddGun( root, mount, turret, Turret.Main, works.On( TurretShape.Barrel, "muzzle", shape.Muzzle ), "attack1" );
		if ( shape.OtherMuzzle is { } other )
		{
			turret.OtherBarrel = bones[TurretShape.OtherBarrel];
			main.OtherMuzzle = works.On( TurretShape.OtherBarrel, "other_muzzle", other );
		}
		// They cross a little way off, or those far out to the sides would go past what is between them.
		main.Barrels = [.. shape.Muzzles.Select( ( end, i ) => works.On( TurretShape.Gun, $"muzzle_{i + 1}", end ) )];
		foreach ( var barrel in main.Barrels )
			barrel.LocalRotation = Rotation.LookAt( shape.Muzzle + Vector3.Forward * Crossing - (barrel.LocalPosition + shape.Trunnion) );
		foreach ( var plate in shape.Plates ) AddTarget( root, plate, turret.Turn, shape.Ring );
		var crew = Turret.Crew.Select( ( seat, i ) => AddSeat( root, $"crew_seat_{i + 1}", "Ride", seat, vehicle, on: works.On( TurretShape.Turn, $"crew_seat_{i + 1}", Vector3.Zero ) ) );
		if ( Turret.Beside is { } beside ) AddGun( root, mount, turret, beside, works.On( TurretShape.Gun, "muzzle_beside", shape.BesideMuzzle ), "attack2" );
		if ( shape.Top is null || Turret.Top is null ) return [turret.Gunner, .. crew];

		// The one on the roof is pushed round by hand.
		var top = root.AddComponent<VehicleTurret>();
		top.Gunner = AddGunner( root, "top_gunner_seat", Turret.TopGunner, vehicle, top, works.On( TurretShape.TopTurn, "top_gunner_seat", Vector3.Zero ) );
		(top.Turn, top.Tilt, top.Lid) = (bones[TurretShape.TopTurn], bones[TurretShape.TopGun], bones[TurretShape.Lid]);
		(top.TurnSpeed, top.TiltSpeed, top.PitchRange, top.YawRange, top.Above) = (90, 60, Turret.TopPitch, Turret.TopYaw, shape.Top.Muzzle.z - shape.Top.Trunnion.z);
		(top.ArmLength, top.Floor) = (Turret.TopArmLength, Turret.TopFloor.Translate( -shape.Ring ));
		AddHands( top, works, TurretShape.TopGun, shape.Top.LeftHand, shape.Top.RightHand );
		var roof = AddGun( root, mount, top, Turret.Top, works.On( TurretShape.TopGun, "muzzle_top", shape.Top.Muzzle ), "attack1" );
		roof.Ejector = works.On( TurretShape.TopGun, "ejector_top", shape.Top.Ejector );
		roof.Ejector.LocalRotation = Rotation.FromYaw( -90 );
		roof.Belt = AddBelt( root, mount, works, shape.Top.Added, 0, shape.Top.Trunnion );
		return [turret.Gunner, top.Gunner, .. crew];
	}

	/// <summary>A gun out in the open, and the seat of whoever stands at it. The driver can't point it from where they are.</summary>
	VehicleSeat AddMount( GameObject root, string mount, int index, BBox vehicle )
	{
		var (shape, drive, name) = (Shape.Mounts[index], Mounts[index], $"mount_{index + 1}");
		var works = AddWorks( root, name, shape.Bones, $"mount://{mount}/{shape.Path}.vmdl" );
		var turret = root.AddComponent<VehicleTurret>();
		turret.Gunner = AddGunner( root, $"{name}_seat", drive.Gunner, vehicle, turret, drive.IsSeated ? null : works.On( MountShape.Turn, $"{name}_seat", Vector3.Zero ) );
		(turret.Turn, turret.Tilt) = (works.Bones[MountShape.Turn], works.Bones[MountShape.Tilt]);
		(turret.TurnSpeed, turret.TiltSpeed, turret.PitchRange, turret.YawRange) = (drive.TurnSpeed, drive.TiltSpeed, drive.Pitch, drive.Yaw);
		(turret.FrontYaw, turret.FrontPitch, turret.Above) = (drive.FrontYaw, drive.FrontPitch, shape.Muzzle.z - shape.Trunnion.z);
		(turret.RearYaw, turret.RearPitch, turret.RestYaw) = (drive.RearYaw, drive.RearPitch, shape.Facing);
		(turret.ArmLength, turret.Floor) = (drive.ArmLength, drive.Floor);
		if ( drive.HasHands ) AddHands( turret, works, MountShape.Tilt, shape.LeftHand, shape.RightHand );
		if ( drive.Sight is { } sight )
		{
			turret.Sight = works.On( MountShape.Tilt, "sight", sight );
			turret.Zoom = drive.Zoom;
			turret.Hull = works.Renderer;
		}
		var slides = shape.Sliding.Length > 0;
		if ( slides ) (turret.Barrel, turret.Recoil, turret.ReturnTime) = (works.Bones[MountShape.Barrel], drive.Recoil, drive.ReturnTime);
		var main = AddGun( root, mount, turret, drive.Main, works.On( slides ? MountShape.Barrel : MountShape.Tilt, "muzzle", shape.Muzzle ), "attack1" );
		if ( shape.OtherMuzzle is { } other ) main.OtherMuzzle = works.On( MountShape.Tilt, "other_muzzle", other );
		if ( shape.Following.Length > 0 )
			(turret.Rod, turret.RodEnd, turret.RodRaised) = (works.Bones[MountShape.Rod], shape.SlidingEnd - shape.Trunnion, shape.Raised);
		if ( shape.Missiles is { } missiles )
		{
			main.Barrels = [.. missiles.Tips.Select( ( tip, i ) => works.On( MountShape.Tilt, $"missile_{i + 1}", tip ) )];
			main.Missiles = [.. main.Barrels.Select( rail =>
			{
				var missile = rail.AddComponent<ModelRenderer>();
				missile.Model = Model.Load( $"mount://{mount}/{missiles.Path}.vmdl" );
				return missile;
			} )];
		}
		main.Ejector = works.On( MountShape.Tilt, "ejector", shape.Ejector );
		main.Ejector.LocalRotation = Rotation.FromYaw( -90 );
		main.Belt = AddBelt( root, mount, works, shape.Added, 0, shape.Trunnion, shape.Facing, shape.Axis );
		main.OtherBelt = AddBelt( root, mount, works, shape.Added, 1, shape.Trunnion, shape.Facing, shape.Axis );
		if ( drive.Beside is { } beside ) AddGun( root, mount, turret, beside, works.On( MountShape.Tilt, "muzzle_beside", shape.BesideMuzzle ), "attack2" );
		foreach ( var shield in shape.Shields ) AddTarget( root, shield, works.Bones[MountShape.Turn], shape.Axis );
		return turret.Gunner;
	}

	/// <summary>What moves the rounds of a gun's belt, or null if it has none that moves.</summary>
	static VehicleGunBelt AddBelt( GameObject root, string mount, Works works, VehicleShape.Piece[] guns, int index, Vector3 trunnion, float facing = 0, Vector3 axis = default )
	{
		if ( index >= guns.Length || guns[index].Belt is not { } bones ) return null;
		var place = guns[index].Ahead( facing, axis );
		var belt = root.AddComponent<VehicleGunBelt>();
		(belt.MountName, belt.Gun, belt.Bones) = (mount, guns[index].Path, [.. bones]);
		belt.Links = [.. bones.Select( ( _, link ) => works.Bones[VehicleShape.BeltBone( index, link )] )];
		belt.Place = place.WithPosition( place.Position - trunnion );
		return belt;
	}

	/// <summary>As the hands of the game's own gunners are on the grips of its guns.</summary>
	static void AddHands( VehicleTurret turret, Works works, string bone, Vector3 left, Vector3 right )
	{
		turret.LeftHand = works.On( bone, "hand_left", left );
		turret.LeftHand.LocalRotation = Rotation.FromYaw( 74 );
		turret.RightHand = works.On( bone, "hand_right", right );
		turret.RightHand.LocalRotation = Rotation.FromYaw( 109 );
	}

	/// <summary>Something that moves by itself, with a model of its own.</summary>
	sealed record Works( SkinnedModelRenderer Renderer, Dictionary<string, GameObject> Bones, Dictionary<string, Vector3> Rest )
	{
		/// <summary>A point that goes along with a bone, where it is on the vehicle.</summary>
		public GameObject On( string bone, string name, Vector3 place ) => AddPoint( Bones[bone], name, new( place - Rest[bone] ) );
	}

	static Works AddWorks( GameObject root, string name, VehicleShape.Bone[] shape, string model )
	{
		var holder = AddPoint( root, name, Transform.Zero );
		// As with the steering wheel, the renderer takes these on as the bones of its model.
		var bones = new Dictionary<string, GameObject>();
		var rest = shape.ToDictionary( bone => bone.Name, bone => bone.Rest.Position );
		foreach ( var bone in shape )
			bones[bone.Name] = AddPoint( bone.Parent is null ? holder : bones[bone.Parent], bone.Name, new( bone.Rest.Position - (bone.Parent is null ? Vector3.Zero : rest[bone.Parent]) ) );
		var renderer = holder.AddComponent<SkinnedModelRenderer>();
		renderer.Model = Model.Load( model );
		renderer.UseAnimGraph = false;
		renderer.CreateBoneObjects = true;
		return new( renderer, bones, rest );
	}

	static VehicleGun AddGun( GameObject root, string mount, VehicleTurret turret, Gun gun, GameObject muzzle, string action )
	{
		var part = root.AddComponent<VehicleGun>();
		(part.MountName, part.Turret, part.Muzzle, part.Action) = (mount, turret, muzzle, action);
		part.Boom = gun.Boom;
		(part.FlameReach, part.LoopSound, part.StopSound) = (gun.FlameReach, gun.LoopSound, gun.StopSound);
		(part.Title, part.FireSound, part.LoadSound, part.Flash, part.Casings) = (gun.Title, gun.FireSound, gun.LoadSound, gun.Flash, gun.Casings);
		(part.Capacity, part.Load, part.LoadTime, part.FireRate) = (gun.Capacity, gun.Load, gun.LoadTime, gun.FireRate);
		(part.Damage, part.Spread, part.Kick) = (gun.Damage, gun.Spread, gun.Kick);
		(part.BlastRadius, part.ShellSpeed, part.ShellsFall, part.Piercing) = (gun.BlastRadius, gun.ShellSpeed * 39.37f, gun.ShellsFall, gun.Piercing);
		(part.ShellModel, part.BlastFamily, part.ShellsGlow) = (gun.ShellModel, gun.BlastFamily, gun.ShellsGlow);
		(part.Thrust, part.BurnTime, part.ShellTrail) = (gun.Thrust * 39.37f, gun.BurnTime, gun.ShellTrail);
		turret?.Guns.Add( part );
		return part;
	}

	VehicleSeat AddGunner( GameObject root, string name, Seat place, BBox vehicle, VehicleTurret turret, GameObject on )
	{
		var seat = AddSeat( root, name, "Ride as gunner", place, vehicle, on: on );
		seat.Aims = turret;
		// Nobody holds a gun of their own here, and they can look all the way round.
		seat.AllowWeapons = false;
		seat.YawRange = new( -100000, 100000 );
		seat.PitchRange = new( -85, 70 );
		return seat;
	}

	/// <summary>Where shots hit it without anything else touching it, on a part that moves if that is so.</summary>
	static void AddTarget( GameObject root, BBox box, GameObject on = null, Vector3 rest = default )
	{
		var target = AddPoint( on ?? root, "target", new( box.Center - rest ) ).AddComponent<ManualHitbox>();
		target.Shape = ManualHitbox.HitboxShape.Box;
		target.CenterB = box.Size;
		target.Target = root;
	}

	/// <summary>In inches: how far the torsion bars of a tracked vehicle give under its weight, and how much further its wheels can go up.</summary>
	const float TrackSag = 3, TrackJounce = 6;

	void AddTuning( Part vehicle )
	{
		// Wheels that steer at the back turn the other way.
		var behind = Shape.FrontWheel.x < Shape.RearWheel.x ? -1 : 1;
		// The springs are at rest where the model has its wheels.
		var sag = Gravity / (4 * Springs * Stiffness);
		var rearWheelMass = Shape.Tandem > 0 ? WheelMass * 2 : WheelMass;
		vehicle.Set( "Gravity", Gravity ).Set( "Body.AddGravity", 0f )
			.Set( "Body.MassOverride", Shape.Mass - 2 * (WheelMass + rearWheelMass) ).Set( "Body.MassCenterOverride", MassCenter )
			.Set( "Engine.Horsepower", Horsepower * WheelPower ).Set( "Engine.MaxRpm", MaxRpm ).Set( "Engine.GearRatios", Gears.ToList() )
			.Set( "Engine.AxleRatio", AxleRatio * Shape.WheelRadius / TyreRadius )
			.Set( "Engine.ShiftUpRpm", ShiftRpm ).Set( "Engine.ShiftDownRpm", ShiftRpm * 0.45f )
			.Set( "Engine.MaxSpeed", TopSpeed ).Set( "Engine.MaxReverseSpeed", ReverseSpeed )
			// No turbo. The settings show these two whatever there is.
			.Set( "Engine.BoostMaxSpeed", 0f ).Set( "Engine.BoostForce", 0f ).Set( "Engine.BoostDuration", 0f ).Set( "Engine.BoostDelay", 0f )
			// Fast, the tyres slide long before the wheels are turned all the way.
			.Set( "Steering.DegreesSlow", SteeringAngle ).Set( "Steering.DegreesFast", 8f * behind ).Set( "Steering.DegreesBoost", 8f * behind )
			.Set( "Steering.SpeedSlow", 10f ).Set( "Steering.SpeedFast", 35f )
			// The handbrake only locks the wheels. Nothing else swings it round.
			.Set( "Steering.PowerSlideAccel", 0f ).Set( "Steering.BurnoutSpinAccel", 0f )
			.Set( "WheelObstacleCollisions", true );
		// The drag of the tyres is all at the back, for what the front ones have of it too. When those slide sideways in a tight turn, the road can't keep
		// them rolling against any, and they would stand still.
		const float tyreDrag = 0.02f;
		var onRear = ((Shape.FrontWheel.x - MassCenter.x) / (Shape.FrontWheel.x - Shape.RearWheel.x)).Clamp( 0.25f, 1 );
		vehicle.Set( "FrontAxle.RollingResistance", 0f ).Set( "RearAxle.RollingResistance", tyreDrag / onRear );
		var pull = FrontDrive ? 0.5f : 0;
		foreach ( var (axle, share, drive, width, mass) in new[] { ("FrontAxle", 0.55f, pull, Shape.WheelWidth, WheelMass), ("RearAxle", 0.45f, 1 - pull, Shape.RearWheelWidth, rearWheelMass) } )
			vehicle.Set( $"{axle}.WheelRadius", axle == "FrontAxle" ? Shape.FrontWheelRadius : Shape.WheelRadius ).Set( $"{axle}.TyreWidth", width ).Set( $"{axle}.WheelMass", mass )
				.Set( $"{axle}.Friction", Grip / GroundFriction ).Set( $"{axle}.BrakeFriction", SlidingGrip / GroundFriction )
				.Set( $"{axle}.SkidFriction", SlidingGrip / GroundFriction )
				.Set( $"{axle}.TorqueFactor", drive ).Set( $"{axle}.BrakeFactor", Braking * share )
				.Set( $"{axle}.SpringAdditionalLength", sag ).Set( $"{axle}.MaximumCompression", 5f ).Set( $"{axle}.SpringConstant", Springs * Stiffness )
				.Set( $"{axle}.SpringDamping", 1.5f * MathF.Sqrt( Stiffness ) ).Set( $"{axle}.SpringDampingCompression", 1.5f * MathF.Sqrt( Stiffness ) ).Set( $"{axle}.StabilizerConstant", 4f );
		if ( !HasTyres ) FreeWheels( vehicle );
	}

	/// <summary>
	/// With tracks, nothing that the Sandbox game's wheels do should be felt. They weigh nothing and are only pressed down by a few newtons, so they just
	/// roll along, and the game knows from them how fast the engine turns and when to change gear. In a boat they don't touch anything.
	/// </summary>
	void FreeWheels( Part vehicle )
	{
		foreach ( var axle in new[] { "FrontAxle", "RearAxle" } )
			vehicle.Set( $"{axle}.WheelMass", 0f ).Set( $"{axle}.TorqueFactor", 0f ).Set( $"{axle}.BrakeFactor", 0f ).Set( $"{axle}.RollingResistance", 0f )
				.Set( $"{axle}.SpringAdditionalLength", TrackSag ).Set( $"{axle}.MaximumCompression", TrackJounce ).Set( $"{axle}.SpringConstant", 0.02f )
				.Set( $"{axle}.SpringDamping", 0f ).Set( $"{axle}.SpringDampingCompression", 0f ).Set( $"{axle}.StabilizerConstant", 0f );
		// The steering keys count the same at any speed. The tracks know how tight a turn they can take.
		foreach ( var degrees in new[] { "DegreesSlow", "DegreesFast", "DegreesBoost" } ) vehicle.Set( $"Steering.{degrees}", VehicleTracks.SteeringDegrees );
		vehicle.Set( "Steering.SteeringExponent", 1f ).Set( "Steering.SteeringRateFast", 3f ).Set( "Steering.SteeringRestRateFast", 4f )
			.Set( "Body.MassOverride", Shape.Mass ).Set( "WheelObstacleCollisions", false );
	}

	/// <summary>How far the front wheels turn for the turning circle.</summary>
	float SteeringAngle
	{
		get
		{
			var wheelbase = Shape.FrontWheel.x - Shape.RearWheel.x;
			var outer = TurningCircle * 12 / 2;
			var middle = MathF.Sqrt( outer * outer - wheelbase * wheelbase ) - Shape.FrontWheel.y;
			return MathF.Atan2( wheelbase, middle ).RadianToDegree();
		}
	}

	/// <summary>What the driver holds and stands on, as their wrists and ankles are then.</summary>
	void AddGrips( Part vehicle, GameObject root, GameObject steering, (GameObject Left, GameObject Right) oars )
	{
		if ( oars.Left is not null )
		{
			vehicle.Set( "DriverTilt", 0f ).Set( "ClutchFootThreshold", 0f ).Set( "LeftHand", oars.Left ).Set( "RightHand", oars.Right );
			return;
		}
		var rest = Shape.SteeringRest;
		var tilt = MathF.Atan2( -rest.Forward.z, rest.Forward.x ).RadianToDegree();
		var grip = rest.Rotation.Inverse * Rotation.FromPitch( tilt ) * Rotation.LookAt( new( 0.985f, -0.174f, 0.171f ), new( -0.174f, -0.985f, 0 ) );
		var reach = Shape.SteeringWheelRadius * 0.9f;
		vehicle.Set( "SteeringWheelAxis", rest.Backward ).Set( "DriverTilt", Driver.Periscope is null && !Driver.IsStanding ? 12f : 0f ).Set( "ClutchFootThreshold", 0f )
			.Set( "LeftHand", AddPoint( steering, "hand_left", new( new( -2.7f, reach, -1.5f ), grip ) ) )
			.Set( "RightHand", AddPoint( steering, "hand_right", new( new( -2.7f, -reach, -1.5f ), grip ) ) );
		// Whoever stands at it needs no pedals.
		if ( Driver.IsStanding ) return;

		var sole = Rotation.LookAt( new( 0.866f, 0, 0.5f ), Vector3.Right );
		foreach ( var (property, name, place) in new[] { ("RightFoot", "foot_gas", new Vector3( 0, -7.65f, 0.5f )), ("BrakeFoot", "foot_brake", new( 0, -2.15f, 1.7f )), ("LeftFoot", "foot_clutch", new( 0, 3.85f, 1.7f )) } )
			vehicle.Set( property, AddPoint( root, name, new( Driver.Feet + place, sole ) ) );
	}

	/// <summary>One on a part that moves goes along with that, but whoever gets out does so beside the vehicle.</summary>
	VehicleSeat AddSeat( GameObject root, string name, string title, Seat place, BBox vehicle, bool isInside = false, GameObject on = null )
	{
		var holder = on ?? AddPoint( root, name, Transform.Zero );
		var ways = on is null ? holder : AddPoint( root, $"{name}_ways_out", Transform.Zero );
		var seat = holder.AddComponent<VehicleSeat>();
		seat.Hips = place.Hips;
		seat.Feet = place.Feet;
		seat.Facing = place.Yaw;
		// A player sits on a chair of one height. They lean back on a lower one, as far as their feet are on the floor then.
		var facing = Rotation.FromYaw( place.Yaw );
		var above = place.Hips.z - place.Feet.z + 4.5f;
		var lean = place.IsFloor ? 0 : (MathF.Acos( (above / 28.7f).Clamp( -1, 1 ) ).RadianToDegree() - 35.7f).Clamp( 0, 30 );
		var sitting = facing * Rotation.FromPitch( -lean );
		// Their hips are this far from where they are put.
		seat.SeatPosition = AddPoint( holder, "sit", place.IsStanding ? new( place.Hips.WithZ( place.Feet.z - 4.5f ), facing ) : new( place.Hips - sitting * (place.IsFloor ? new Vector3( 0, 0, 4.8f ) : new Vector3( -4.15f, 0, 23.3f )), sitting ) );
		seat.EyePosition = AddPoint( holder, "eye", new( place.Periscope ?? place.Hips + facing * new Vector3( -2, 0, place.IsStanding ? 27 : 23 ), facing ) );
		// They get out at whichever is the most in front of their eyes. Looking ahead, that is the one on their own side.
		var side = place.Hips.y < 0 ? -1 : 1;
		var beside = MathF.Max( 64, vehicle.Size.y / 2 + 26 );
		// On a boat they just get up. What is solid of its decks is some inches above what can be seen of them, and whoever starts in there falls through.
		seat.ExitPoints = IsBoat || place.Exit is not null ? [AddPoint( ways, "exit_up", new( place.Exit ?? place.Feet.WithZ( place.Feet.z + 1 ) ) )] : isInside ? [.. new[] { 0, 30, -30 }.Select( y => AddPoint( ways, "exit_back", new( new Vector3( vehicle.Mins.x - 32, y, 10 ) ) ) )]
			: [AddPoint( ways, "exit_side", new( new( place.Hips.x + 26.6f, beside * side, 10 ) ) ),
			AddPoint( ways, "exit_back", new( new( vehicle.Mins.x - 32, 14 * side, 10 ) ) ), AddPoint( ways, "exit_across", new( new( place.Hips.x - 3.4f, -beside * side, 10 ) ) )];
		seat.IsStanding = place.IsStanding;
		// Guns point at the floor between people who face each other. Behind a windshield they point further down, and whoever holds one
		// leans back, or their head would be in the glass.
		var eyes = seat.SeatPosition.LocalTransform.PointToWorld( Vector3.Up * 64 );
		if ( place.Yaw == 0 && !IsOpen && !place.IsOutside ) seat.Recline = 24;
		seat.Outlook = AddPoint( holder, "outlook", new( place.IsOutside ? eyes + facing.Forward * 400 : IsOpen && place.Yaw == 0 ? place.Hips + new Vector3( 300, 360 * side, 20 )
			: eyes + facing * Rotation.FromPitch( place.Yaw == 0 ? 45 : 20 ).Forward * 100 ) );
		seat.SitPose = place.IsStanding ? BaseChair.AnimatorSitPose.Standing : place.IsFloor ? BaseChair.AnimatorSitPose.Ground : BaseChair.AnimatorSitPose.Chair;
		seat.SitHeight = place.IsFloor ? 0 : 0.115f;
		if ( isInside ) seat.AllowWeapons = false;
		seat.PitchRange = new( -90, 70 );
		seat.YawRange = new( -120, 120 );
		seat.TooltipTitle = title;
		seat.TooltipIcon = "directions_car";
		return seat;
	}

	List<SpotLight> AddHeadlights( GameObject root, string name, bool shadows ) => new[] { 1, -1 }.Select( side =>
	{
		var lamp = AddPoint( root, $"{name}_{(side > 0 ? 'l' : 'r')}", new( side < 0 && OtherHeadlight is { } other ? other : Headlight.WithY( Headlight.y * side ) ) );
		lamp.Tags.Add( "light_spot", "light" );
		var light = lamp.AddComponent<SpotLight>();
		light.Shadows = shadows;
		return light;
	} ).ToList();

	static GameObject AddPoint( GameObject parent, string name, Transform place ) => new( parent, true, name ) { LocalTransform = place };

	/// <summary>A component of the Sandbox game. Nothing happens for one that it doesn't have.</summary>
	sealed class Part
	{
		readonly TypeDescription _type;
		public Component Component { get; }

		public Part( GameObject owner, string name )
		{
			_type = Game.TypeLibrary.GetType<Component>( name );
			if ( _type is not null ) Component = owner.Components.Create( _type );
		}

		/// <summary>Sets a property, or one of an object that a property holds, such as Engine.MaxSpeed.</summary>
		public Part Set( string path, object value )
		{
			if ( Component is null ) return this;
			object target = Component;
			var names = path.Split( '.' );
			foreach ( var name in names[..^1] ) target = Game.TypeLibrary.GetPropertyValue( target, name );
			if ( target is not null && !Game.TypeLibrary.SetProperty( target, names[^1], value ) )
				Log.Trace( $"{_type.Name} has no {path} to set." );
			return this;
		}

		/// <summary>Moves something that the driver does to another button.</summary>
		public void SetButton( string input, string action )
		{
			if ( Component is null || Game.TypeLibrary.GetPropertyValue( Component, input ) is not { } button ) return;
			// It is a struct, so it has to go back in.
			Game.TypeLibrary.SetProperty( button, "Action", action );
			Game.TypeLibrary.SetProperty( Component, input, button );
		}

		/// <summary>Takes on every setting that the same component of another object has, but for one.</summary>
		public Part CopyFrom( GameObject other, params string[] except )
		{
			if ( Component is null || other?.Components.Get( _type.TargetType, FindMode.EverythingInSelf ) is not { } source ) return this;
			foreach ( var property in _type.Properties.Where( property => !except.Contains( property.Name ) && property.HasAttribute<PropertyAttribute>() && property.CanRead && property.CanWrite ) )
				property.SetValue( Component, property.GetValue( source ) );
			return this;
		}
	}
}
