using System;

namespace Source1.Mcv;

/// <summary>Finishes what a vehicle with two wheels in a line and a cyclo have, and others don't.</summary>
internal sealed partial record VehicleDefinition
{
	/// <summary>
	/// What a vehicle with two wheels in a line does that one with four doesn't. <see cref="BikeShape"/> says how it goes together.
	/// </summary>
	public sealed record BikeDrive
	{
		/// <summary>What the facts say of its power.</summary>
		public required string Power { get; init; }
		/// <summary>What the facts say of its gears.</summary>
		public required string Gearing { get; init; }
		/// <summary>What the facts say turns its rear wheel.</summary>
		public required string Drive { get; init; }
		/// <summary>Whether the rider pedals it along.</summary>
		public bool IsPedalled { get; init; }
		/// <summary>How many times the cranks go around for each turn of the rear wheel.</summary>
		public float CrankRatio { get; init; } = 1;
		/// <summary>
		/// Power that the rider adds to the engine with the pedals, in watts, up to the speed that their legs keep up with.
		/// </summary>
		public float PedalPower { get; init; }
		/// <summary>Where the rider's left ankle is on a bike without pedals. The right one mirrors it.</summary>
		public Vector3? Foot { get; init; }
		/// <summary>Where the rider's left ankle is when they put that foot on the ground.</summary>
		public required Vector3 FootDown { get; init; }
		/// <summary>Degrees that the rider leans forward from their hips.</summary>
		public float Tilt { get; init; } = 10;
		/// <summary>How much smoke the exhaust gives. A jeep's gives 1.</summary>
		public float Smoke { get; init; } = 0.5f;
		/// <summary>The furthest that the bike leans in a turn, in degrees.</summary>
		public float MaxLean { get; init; } = 40;
	}

	/// <summary>What the vehicle does as a bike, for one with two wheels in a line.</summary>
	public BikeDrive Bike { get; init; }

	/// <summary>
	/// The sideways pull that a rider turns a bike with at speed, as a share of gravity. The tires hold more, but the rear one is driven
	/// and carries most of the weight, and at 0.6 the bike slid around.
	/// </summary>
	const float BikeCornering = 0.45f;
	/// <summary>Speed below which the bars turn all the way, in miles per hour.</summary>
	const float BikeSlow = 5;

	/// <summary>
	/// Makes a bike of a vehicle that has been put together like any other. It balances on two wheels, its bars turn about its steering
	/// head, the rider's hands are on the grips and their feet on the pedals or the floor, and it has one headlight.
	/// </summary>
	void FinishBike( GameObject root, string mount )
	{
		if ( Bike is not { } drive || Shape.Bike is not { } frame ) return;
		var vehicle = Find( root, Vehicle );
		var body = root.Children.FirstOrDefault( child => child.Name == VehicleShape.Body );
		var steering = body?.Children.FirstOrDefault( child => child.Name == VehicleShape.Steering );
		if ( vehicle is null || steering is null ) return;

		TuneBike( vehicle, drive, frame );
		PutHandsOnBars( steering, frame );
		var (left, right) = PutFeetOnBike( root, body, vehicle, drive );
		AddBike( root, vehicle, drive, frame, left, right );

		if ( Own<VehicleDisplay>( root ) is { } display ) display.Facts = BikeFacts( drive );
		if ( Own<VehicleExhaust>( root ) is { } exhaust ) exhaust.Size = drive.Smoke;
		// The camera is much closer than for a jeep.
		if ( Find( root, Camera ) is { } camera )
		{
			Set( camera, "Distance", 160f );
			Set( camera, "Height", 85f );
			Set( camera, "LookHeight", 55f );
		}
		// A bike without an engine only has the sounds of its tires.
		if ( !HasEngine && Find( root, Sounds ) is { } sounds ) sounds.Enabled = false;
		if ( Find( root, Lights ) is { } lights ) OneHeadlight( root, steering, frame, lights );
	}

	/// <summary>Whether the vehicle has an engine.</summary>
	bool HasEngine => Bike is not { IsPedalled: true } && Shape.Cycle is null;

	/// <summary>Changes the settings of the Sandbox game's vehicle to those of a bike.</summary>
	void TuneBike( Component vehicle, BikeDrive drive, BikeShape frame )
	{
		// When the bike goes fast, the bars turn no further than its tires hold.
		var head = frame.HeadAxis.Normal;
		var wheelbase = Shape.FrontWheel.x - Shape.RearWheel.x;
		var fast = TopSpeed * 0.8f;
		var speed = fast * 17.6f;
		var tight = MathF.Atan( wheelbase * BikeCornering * Gravity / (speed * speed) ).RadianToDegree();
		Set( vehicle, "Steering.DegreesFast", tight );
		Set( vehicle, "Steering.DegreesBoost", tight );
		Set( vehicle, "Steering.SpeedSlow", BikeSlow );
		Set( vehicle, "Steering.SpeedFast", MathF.Max( fast, BikeSlow + 1 ) );
		// A rider keeps the throttle open in a turn. The Sandbox game's cars close it, which would slow a small engine down in every bend.
		Set( vehicle, "Steering.TurnThrottleReduceSlow", 0f );
		Set( vehicle, "Steering.TurnThrottleReduceFast", 0f );
		Set( vehicle, "SteeringWheelAxis", head );
		// With a fork that slants back, the front wheel turns less on the ground than the bars do, so the bars have to turn further.
		Set( vehicle, "SteeringWheelAngle", SteeringAngle / MathF.Max( head.z, 0.5f ) );
		// The rider sits up and doesn't sway: the whole bike leans.
		Set( vehicle, "DriverTilt", drive.Tilt );
		Set( vehicle, "MaxSway", 0f );
		Set( vehicle, "FootPressAngle", 0f );
	}

	/// <summary>Moves the driver's hands from a steering wheel to the grips.</summary>
	static void PutHandsOnBars( GameObject steering, BikeShape frame )
	{
		foreach ( var (name, place) in new[] { ("hand_left", frame.LeftGrip), ("hand_right", frame.RightGrip) } )
			if ( steering.Children.FirstOrDefault( child => child.Name == name ) is { } hand )
				hand.LocalTransform = new( place - frame.Head, GripFromAbove );
	}

	/// <summary>One of the points that the driver's feet are at. They are called after the pedals of a car.</summary>
	static GameObject FindFoot( GameObject root, string name ) => root.Children.FirstOrDefault( child => child.Name == name );

	/// <summary>Has the rider's feet lean with the bike, and the right one brake where it is.</summary>
	static (GameObject Left, GameObject Right) PutFeetOnBike( GameObject root, GameObject body, Component vehicle, BikeDrive drive )
	{
		var (right, brake, left) = (FindFoot( root, "foot_gas" ), FindFoot( root, "foot_brake" ), FindFoot( root, "foot_clutch" ));
		foreach ( var foot in new[] { right, brake, left }.Where( foot => foot is not null ) ) foot.SetParent( body, false );
		if ( drive.Foot is { } floor && right is not null && left is not null )
		{
			left.LocalPosition = floor;
			right.LocalPosition = floor.WithY( -floor.y );
		}
		if ( right is not null ) Set( vehicle, "BrakeFoot", right );
		return (left, right);
	}

	/// <summary>Adds what rides the bike.</summary>
	void AddBike( GameObject root, Component vehicle, BikeDrive drive, BikeShape frame, GameObject left, GameObject right )
	{
		var bike = root.AddComponent<VehicleBike>();
		(bike.Vehicle, bike.Crew, bike.Body) = (vehicle, Own<VehicleCrew>( root ), Own<SkinnedModelRenderer>( root ));
		(bike.HeadAxis, bike.Height, bike.MaxLean) = (frame.HeadAxis.Normal, MassCenter.z, drive.MaxLean);
		(bike.Wheelbase, bike.Cornering) = (Shape.FrontWheel.x - Shape.RearWheel.x, BikeCornering);
		// This is the mass that the body has in the Sandbox game's vehicle, which counts the wheels separately.
		(bike.Mass, bike.MassCenter) = (Shape.Mass - 4 * WheelMass, MassCenter);
		(bike.IsPedalled, bike.CrankRatio, bike.CrankTurn) = (drive.IsPedalled, drive.CrankRatio, frame.CrankTurn);
		(bike.PedalPower, bike.WheelRadius) = (drive.PedalPower, Shape.WheelRadius);
		if ( frame.Crank is { } crank && frame.Pedals.Length == 2 )
		{
			bike.Crank = crank;
			bike.Pedals = [frame.Pedal( 0 ), frame.Pedal( 1 )];
		}
		(bike.LeftFoot, bike.RightFoot, bike.FootDown) = (left, right, drive.FootDown);
	}

	/// <summary>
	/// Finishes a cyclo that has been put together like any other vehicle: adds what moves the half that the rider sits on.
	/// </summary>
	/// <param name="root">The vehicle.</param>
	/// <param name="moving">The rider's half.</param>
	void FinishCycle( GameObject root, MovingModel moving )
	{
		var (shape, bones) = (Shape.Cycle, moving.Bones);
		var cycle = root.AddComponent<VehicleCycle>();
		(cycle.Vehicle, cycle.Body, cycle.CrankRatio) = (Find( root, Vehicle ), Own<SkinnedModelRenderer>( root ), shape.CrankRatio);
		(cycle.Frame, cycle.Wheel, cycle.Crank) = (bones[CycleShape.Frame], bones[CycleShape.Wheel], bones[CycleShape.CrankBone]);
		cycle.Pedals = [.. CycleShape.PedalBones.Select( bone => bones[bone] )];
		var vehicle = cycle.Vehicle;
		if ( vehicle is null ) return;
		// The rider's hands push the platform, which doesn't turn under them, and their feet go around with the pedals.
		Set( vehicle, "LeftHand", AddPoint( root, "grip_left", new( shape.LeftGrip, GripFromAbove ) ) );
		Set( vehicle, "RightHand", AddPoint( root, "grip_right", new( shape.LeftGrip.WithY( -shape.LeftGrip.y ), GripFromAbove ) ) );
		Set( vehicle, "DriverTilt", 10f );
		Set( vehicle, "MaxSway", 0f );
		Set( vehicle, "FootPressAngle", 0f );
		if ( (FindFoot( root, "foot_clutch" ), FindFoot( root, "foot_gas" )) is ({ } left, { } right) )
		{
			Set( vehicle, "BrakeFoot", right );
			cycle.Feet = [left, right];
		}
		// A cyclo only has the sounds of its tires.
		if ( Find( root, Sounds ) is { } sounds ) sounds.Enabled = false;
		if ( Own<VehicleDisplay>( root ) is not { } display ) return;
		display.Facts["Power"] = "What its rider's legs have";
		display.Facts["Gears"] = "One, with a freewheel";
		display.Facts["Drive"] = "Rear wheel, by a chain";
	}

	/// <summary>
	/// Puts the lamp on the bars, which turn it with them, and takes the second one away. Before that, both are where the bike's one is.
	/// </summary>
	void OneHeadlight( GameObject root, GameObject steering, BikeShape frame, Component lights )
	{
		foreach ( var (kind, list) in new[] { ("headlight", "LowBeams"), ("high_beam", "HighBeams") } )
		{
			var lamp = root.Children.FirstOrDefault( child => child.Name == $"{kind}_l" );
			if ( root.Children.FirstOrDefault( child => child.Name == $"{kind}_r" ) is { } other ) other.Destroy();
			if ( lamp is null ) continue;
			lamp.SetParent( steering, false );
			lamp.LocalPosition = Headlight.WithY( 0 ) - frame.Head;
			Set( lights, list, lamp.Components.GetAll<SpotLight>( FindMode.EverythingInSelf ).ToList() );
		}
	}

	/// <summary>The facts about a bike.</summary>
	Dictionary<string, string> BikeFacts( BikeDrive drive ) => new()
	{
		["Power"] = drive.Power,
		["Weight"] = WeightFact,
		["Top speed"] = TopSpeedFact,
		["Gears"] = drive.Gearing,
		["Drive"] = drive.Drive,
		["Turning circle"] = TurningCircleFact
	};
}
