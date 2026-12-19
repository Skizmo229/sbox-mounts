using System;

namespace Source1.Mcv;

/// <summary>
/// A vehicle to drive. The Sandbox game's own vehicles do the driving: it finds the ground under each wheel, and has the engine, gears, brakes,
/// steering, lights, sounds and the driver's hands and feet. Other games load this mount without having any of that, so its parts
/// are only ever asked for by name.
/// </summary>
internal sealed record VehicleDefinition
{
	/// <summary>Where somebody's hips go, and their ankles.</summary>
	public readonly record struct Seat( Vector3 Hips, Vector3 Feet );

	public required string Name { get; init; }
	public required string Title { get; init; }
	public required VehicleShape Shape { get; init; }
	public required Vector3 MassCenter { get; init; }

	// What the real one does. Speeds are in miles per hour.
	public required float Horsepower { get; init; }
	/// <summary>The engine speed that it has all that power at, which is also as fast as it turns.</summary>
	public required float MaxRpm { get; init; }
	/// <summary>The engine speed at the most that the manual allows in each gear.</summary>
	public required float ShiftRpm { get; init; }
	public required List<float> Gears { get; init; }
	/// <summary>How much slower and stronger the gears for steep ground are.</summary>
	public float LowRange { get; init; } = 1;
	public required float AxleRatio { get; init; }
	/// <summary>The radius of a real tyre, in inches. A model's are often bigger, and would gear it higher.</summary>
	public required float TyreRadius { get; init; }
	public required float TopSpeed { get; init; }
	public required float ReverseSpeed { get; init; }
	/// <summary>How wide the tightest circle is that its outer front wheel goes round, in feet.</summary>
	public required float TurningCircle { get; init; }
	/// <summary>How hard it brakes, as a share of gravity.</summary>
	public required float Braking { get; init; }
	/// <summary>In square meters.</summary>
	public required float DragArea { get; init; }

	public required Seat Driver { get; init; }
	public Seat[] Passengers { get; init; } = [];
	/// <summary>Where the driver's ankles are with a foot on each pedal.</summary>
	public required Vector3 Gas { get; init; }
	public required Vector3 Brake { get; init; }
	public required Vector3 Clutch { get; init; }
	/// <summary>The left one. The right one mirrors it.</summary>
	public required Vector3 Headlight { get; init; }
	public required Vector3 Exhaust { get; init; }

	const string Vehicle = "FourWheelVehicle", Camera = "VehicleCamera", Sounds = "VehicleSounds", Lights = "VehicleLights";
	/// <summary>The vehicle that Sandbox comes with. The game's own sounds have no engine that drives, so this one is heard.</summary>
	const string Stock = "vehicles/buggy/buggy.prefab";

	internal static bool IsSupported => Game.TypeLibrary.GetType<Component>( Vehicle ) is not null;

	internal EntityDefinition Entity( string mount ) => new( mount, EntityKind.Building, Name, Title, Shape.Path, null ) { Build = p => Build( p.Root, mount ) };

	void Build( GameObject root, string mount )
	{
		root.NetworkMode = NetworkMode.Object;
		// The renderer takes these on as the model's bones, if they are there before it is. What is in them moves along.
		var steering = AddPoint( AddPoint( root, VehicleShape.Body, Transform.Zero ), VehicleShape.Steering, Transform.Zero );
		var model = Model.Load( $"mount://{mount}/{Shape.Path}.vmdl" );
		root.AddComponent<Prop>().Model = model;
		var renderer = root.AddComponent<SkinnedModelRenderer>();
		renderer.Model = model;
		renderer.UseAnimGraph = false;
		renderer.CreateBoneObjects = true;
		root.AddComponent<ModelCollider>().Model = model;
		var body = root.AddComponent<Rigidbody>();
		body.MassOverride = Shape.Mass;
		body.EnhancedCcd = true;

		var crew = root.AddComponent<VehicleCrew>();
		crew.Driver = AddSeat( root, "driver_seat", "Drive", Driver, 1 );
		crew.Passengers = [.. Passengers.Select( ( seat, i ) => AddSeat( root, $"passenger_seat_{i + 1}", "Ride", seat, MathF.Sign( seat.Hips.y ) ) )];

		root.AddComponent<PropDamage>();
		var health = root.AddComponent<VehicleHealth>();
		health.Crew = crew;

		var stock = GameObject.GetPrefab( Stock );
		var vehicle = new Part( root, Vehicle );
		AddTuning( vehicle );
		vehicle.Set( "Seat", crew.Driver );
		var gear = root.AddComponent<VehicleRunningGear>();
		gear.Vehicle = vehicle.Component;
		gear.DragArea = DragArea;
		gear.Gears = Gears.ToList();
		gear.LowRange = LowRange;
		// Power is turning force times speed. One horsepower is 745.7 watts, and there are 39.37 inches to a meter.
		var torque = Horsepower * 745.7f / (MaxRpm / 60 * MathF.Tau);
		gear.Pull = torque * AxleRatio / (TyreRadius / 39.37f) / Shape.Mass;
		var wheelbase = Shape.FrontWheel.x - Shape.RearWheel.x;
		gear.FrontLoad = (MassCenter.x - Shape.RearWheel.x) / wheelbase;
		gear.Height = MassCenter.z / wheelbase;
		var display = root.AddComponent<VehicleDisplay>();
		display.Vehicle = vehicle.Component;
		display.Crew = crew;
		display.Health = health;
		display.Name = Title;
		display.Facts = Facts;
		display.MaxRpm = MaxRpm;
		display.RedLine = ShiftRpm;
		AddGrips( vehicle, root, steering );
		new Part( root, Camera ).CopyFrom( stock );
		new Part( root, Sounds ).CopyFrom( stock ).Set( "Vehicle", vehicle.Component )
			.Set( "Exhaust", AddPoint( root, "exhaust", new( Exhaust, Rotation.FromYaw( 180 ) ) ) );
		new Part( root, Lights ).CopyFrom( stock ).Set( "Vehicle", vehicle.Component )
			.Set( "LowBeams", AddHeadlights( root, "headlight", shadows: true ) ).Set( "HighBeams", AddHeadlights( root, "high_beam", shadows: false ) );
	}

	Dictionary<string, string> Facts => new()
	{
		["Power"] = $"{Horsepower:0} hp at {MaxRpm:N0} rpm",
		["Weight"] = $"{MathF.Round( Shape.Mass / 4.5359f ) * 10:N0} lb ({Shape.Mass:N0} kg)",
		["Top speed"] = $"{TopSpeed:0} mph ({TopSpeed * 1.609f:0} km/h)",
		["In reverse"] = $"{ReverseSpeed:0} mph ({ReverseSpeed * 1.609f:0} km/h)",
		["Gears"] = $"{Gears.Count} forward, 1 reverse{(LowRange > 1 ? ", low range" : "")}",
		["Drive"] = "All four wheels",
		["Turning circle"] = $"{TurningCircle:0} ft ({TurningCircle * 0.3048f:0.0} m)"
	};

	/// <summary>The sideways pull that tyres hold on a dry road, and that they keep up while they slide, as shares of gravity.</summary>
	const float Grip = 0.75f, SlidingGrip = 0.55f;
	/// <summary>The friction of most ground, which a tyre's own is multiplied by.</summary>
	const float GroundFriction = 0.8f;
	/// <summary>In inches per second squared. The Sandbox's vehicles fall faster than anything real, which no real engine could pull uphill.</summary>
	const float Gravity = 386.1f;
	/// <summary>In kilograms.</summary>
	const float WheelMass = 40;
	/// <summary>For each kilogram on them, in newtons per meter. Four of them bounce a little under twice a second, as a truck's leaf springs do.</summary>
	const float Springs = 30;

	void AddTuning( Part vehicle )
	{
		// The springs are at rest where the model has its wheels.
		var sag = Gravity / (4 * Springs);
		vehicle.Set( "Gravity", Gravity ).Set( "Body.AddGravity", 0f )
			.Set( "Body.MassOverride", Shape.Mass - 4 * WheelMass ).Set( "Body.MassCenterOverride", MassCenter )
			.Set( "Engine.Horsepower", Horsepower ).Set( "Engine.MaxRpm", MaxRpm ).Set( "Engine.GearRatios", Gears.ToList() )
			.Set( "Engine.AxleRatio", AxleRatio * Shape.WheelRadius / TyreRadius )
			.Set( "Engine.ShiftUpRpm", ShiftRpm ).Set( "Engine.ShiftDownRpm", ShiftRpm * 0.45f )
			.Set( "Engine.MaxSpeed", TopSpeed ).Set( "Engine.MaxReverseSpeed", ReverseSpeed )
			// No turbo.
			.Set( "Engine.BoostMaxSpeed", TopSpeed ).Set( "Engine.BoostForce", 0.5f ).Set( "Engine.BoostDuration", 0f ).Set( "Engine.BoostDelay", 0f )
			// Fast, the tyres slide long before the wheels are turned all the way.
			.Set( "Steering.DegreesSlow", SteeringAngle ).Set( "Steering.DegreesFast", 8f ).Set( "Steering.DegreesBoost", 8f )
			.Set( "Steering.SpeedSlow", 10f ).Set( "Steering.SpeedFast", 35f )
			// The handbrake only locks the wheels. Nothing else swings it round.
			.Set( "Steering.PowerSlideAccel", 0f ).Set( "Steering.BurnoutSpinAccel", 0f )
			.Set( "WheelObstacleCollisions", true );
		foreach ( var (axle, share) in new[] { ("FrontAxle", 0.55f), ("RearAxle", 0.45f) } )
			vehicle.Set( $"{axle}.WheelRadius", Shape.WheelRadius ).Set( $"{axle}.TyreWidth", Shape.WheelWidth ).Set( $"{axle}.WheelMass", WheelMass )
				.Set( $"{axle}.Friction", Grip / GroundFriction ).Set( $"{axle}.BrakeFriction", SlidingGrip / GroundFriction )
				.Set( $"{axle}.SkidFriction", SlidingGrip / GroundFriction )
				.Set( $"{axle}.TorqueFactor", 0.5f ).Set( $"{axle}.BrakeFactor", Braking * share )
				.Set( $"{axle}.SpringAdditionalLength", sag ).Set( $"{axle}.MaximumCompression", 5f ).Set( $"{axle}.SpringConstant", Springs )
				.Set( $"{axle}.SpringDamping", 1.5f ).Set( $"{axle}.SpringDampingCompression", 1.5f ).Set( $"{axle}.StabilizerConstant", 4f );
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
	void AddGrips( Part vehicle, GameObject root, GameObject steering )
	{
		var rest = Shape.SteeringRest;
		var tilt = MathF.Atan2( -rest.Forward.z, rest.Forward.x ).RadianToDegree();
		var grip = rest.Rotation.Inverse * Rotation.FromPitch( tilt ) * Rotation.LookAt( new( 0.985f, -0.174f, 0.171f ), new( -0.174f, -0.985f, 0 ) );
		var reach = Shape.SteeringWheelRadius * 0.9f;
		vehicle.Set( "SteeringWheelAxis", rest.Backward ).Set( "DriverTilt", 12f ).Set( "ClutchFootThreshold", 0f )
			.Set( "LeftHand", AddPoint( steering, "hand_left", new( new( -2.7f, reach, -1.5f ), grip ) ) )
			.Set( "RightHand", AddPoint( steering, "hand_right", new( new( -2.7f, -reach, -1.5f ), grip ) ) );

		var sole = Rotation.LookAt( new( 0.866f, 0, 0.5f ), Vector3.Right );
		foreach ( var (property, name, place) in new[] { ("RightFoot", "foot_gas", Gas), ("BrakeFoot", "foot_brake", Brake), ("LeftFoot", "foot_clutch", Clutch) } )
			vehicle.Set( property, AddPoint( root, name, new( place, sole ) ) );
	}

	static VehicleSeat AddSeat( GameObject root, string name, string title, Seat place, float side )
	{
		var holder = AddPoint( root, name, Transform.Zero );
		var seat = holder.AddComponent<VehicleSeat>();
		seat.Hips = place.Hips;
		seat.Feet = place.Feet;
		// A sitting player's hips and eyes are this far from where they are put.
		seat.SeatPosition = AddPoint( holder, "sit", new( place.Hips - new Vector3( -11.7f, 0, 20.6f ), Rotation.FromPitch( -19.5f ) ) );
		seat.EyePosition = AddPoint( holder, "eye", new( place.Hips + new Vector3( -2, 0, 23 ) ) );
		// They get out at whichever is the most in front of their eyes. Looking ahead, that is the one on their own side.
		seat.ExitPoints = [AddPoint( holder, "exit_side", new( new( 5, 64 * side, 10 ) ) ), AddPoint( holder, "exit_back", new( new( -115, 14 * side, 10 ) ) ),
			AddPoint( holder, "exit_across", new( new( -25, -64 * side, 10 ) ) )];
		seat.Outlook = AddPoint( holder, "outlook", new( place.Hips + new Vector3( 300, 360 * side, 20 ) ) );
		seat.SitPose = BaseChair.AnimatorSitPose.Chair;
		seat.SitHeight = 0.115f;
		seat.PitchRange = new( -90, 70 );
		seat.YawRange = new( -120, 120 );
		seat.TooltipTitle = title;
		seat.TooltipIcon = "directions_car";
		return seat;
	}

	List<SpotLight> AddHeadlights( GameObject root, string name, bool shadows ) => new[] { 1, -1 }.Select( side =>
	{
		var lamp = AddPoint( root, $"{name}_{(side > 0 ? 'l' : 'r')}", new( Headlight.WithY( Headlight.y * side ) ) );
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

		/// <summary>Takes on every setting that the same component of another object has.</summary>
		public Part CopyFrom( GameObject other )
		{
			if ( Component is null || other?.Components.Get( _type.TargetType, FindMode.EverythingInSelf ) is not { } source ) return this;
			foreach ( var property in _type.Properties.Where( property => property.HasAttribute<PropertyAttribute>() && property.CanRead && property.CanWrite ) )
				property.SetValue( Component, property.GetValue( source ) );
			return this;
		}
	}
}
