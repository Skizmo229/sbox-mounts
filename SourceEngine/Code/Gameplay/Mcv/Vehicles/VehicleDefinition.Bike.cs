using System;

namespace Source1.Mcv;

internal sealed partial record VehicleDefinition
{
	/// <summary>What a vehicle with two wheels in a line does that one with four doesn't. Its shape says how it goes together.</summary>
	public sealed record BikeDrive
	{
		/// <summary>What the facts say of its power, its gears and what turns its rear wheel.</summary>
		public required string Power { get; init; }
		public required string Gearing { get; init; }
		public required string Drive { get; init; }
		/// <summary>Whether its rider pedals it along, and how many times the cranks go round for each time that the rear wheel does.</summary>
		public bool IsPedalled { get; init; }
		public float CrankRatio { get; init; } = 1;
		/// <summary>What its rider adds to its engine with its pedals, in watts, up to the speed that their legs keep up with.</summary>
		public float PedalPower { get; init; }
		/// <summary>For one without pedals, where the rider's left foot is. The right one mirrors it.</summary>
		public Vector3? Foot { get; init; }
		/// <summary>Where the rider's left foot goes on the ground when it stands, as high as their ankle.</summary>
		public required Vector3 FootDown { get; init; }
		/// <summary>How far forward the rider leans from their hips, in degrees.</summary>
		public float Tilt { get; init; } = 10;
		/// <summary>How much smoke its exhaust gives, against a jeep's.</summary>
		public float Smoke { get; init; } = 0.5f;
		/// <summary>How far it can lean in a turn, in degrees.</summary>
		public float MaxLean { get; init; } = 40;
	}

	public BikeDrive Bike { get; init; }

	/// <summary>
	/// The sideways pull that a rider turns it with at speed, as a share of gravity. Its tyres hold more, but its rear one is driven and carries most of
	/// the weight, and at 0.6 it slid round.
	/// </summary>
	const float BikeCornering = 0.45f;
	/// <summary>Slower than this, in miles per hour, the bars turn all the way.</summary>
	const float BikeSlow = 5;

	/// <summary>
	/// After it has been put together as any vehicle is: it balances on two wheels, its bars turn about its steering head, the rider's hands are on
	/// the grips and their feet on the pedals or the floor, and it has one headlight.
	/// </summary>
	void FinishBike( GameObject root, string mount )
	{
		if ( Bike is not { } drive || Shape.Bike is not { } frame ) return;
		var vehicle = Find( root, Vehicle );
		var body = root.Children.FirstOrDefault( child => child.Name == VehicleShape.Body );
		var steering = body?.Children.FirstOrDefault( child => child.Name == VehicleShape.Steering );
		if ( vehicle is null || steering is null ) return;

		// The bars turn as far as the front wheel does on the ground, which is less for a fork that slants back. Fast, no more than the tyres hold.
		var head = frame.HeadAxis.Normal;
		var wheelbase = Shape.FrontWheel.x - Shape.RearWheel.x;
		var fast = TopSpeed * 0.8f;
		var speed = fast * 17.6f;
		var tight = MathF.Atan( wheelbase * BikeCornering * Gravity / (speed * speed) ).RadianToDegree();
		Set( vehicle, "Steering.DegreesFast", tight );
		Set( vehicle, "Steering.DegreesBoost", tight );
		Set( vehicle, "Steering.SpeedSlow", BikeSlow );
		Set( vehicle, "Steering.SpeedFast", MathF.Max( fast, BikeSlow + 1 ) );
		// Its rider keeps the throttle open in a turn. The Sandbox game's cars close it, which took a small engine's speed away in every bend.
		Set( vehicle, "Steering.TurnThrottleReduceSlow", 0f );
		Set( vehicle, "Steering.TurnThrottleReduceFast", 0f );
		Set( vehicle, "SteeringWheelAxis", head );
		Set( vehicle, "SteeringWheelAngle", SteeringAngle / MathF.Max( head.z, 0.5f ) );
		// The rider sits up and doesn't sway: the whole bike leans.
		Set( vehicle, "DriverTilt", drive.Tilt );
		Set( vehicle, "MaxSway", 0f );
		Set( vehicle, "FootPressAngle", 0f );

		// Gripped from above, as the handlebars go across.
		var grip = Rotation.FromRoll( 90 ) * Rotation.LookAt( new( 0.985f, -0.174f, 0.171f ), new( -0.174f, -0.985f, 0 ) );
		foreach ( var (name, place) in new[] { ("hand_left", frame.LeftGrip), ("hand_right", frame.RightGrip) } )
			if ( steering.Children.FirstOrDefault( child => child.Name == name ) is { } hand ) hand.LocalTransform = new( place - frame.Head, grip );

		// The feet lean with it, and the right one brakes where it is.
		GameObject Foot( string name ) => root.Children.FirstOrDefault( child => child.Name == name );
		var (right, brake, left) = (Foot( "foot_gas" ), Foot( "foot_brake" ), Foot( "foot_clutch" ));
		foreach ( var foot in new[] { right, brake, left }.Where( foot => foot is not null ) ) foot.SetParent( body, false );
		if ( drive.Foot is { } floor && right is not null && left is not null )
		{
			left.LocalPosition = floor;
			right.LocalPosition = floor.WithY( -floor.y );
		}
		if ( right is not null ) Set( vehicle, "BrakeFoot", right );

		var bike = root.AddComponent<VehicleBike>();
		(bike.Vehicle, bike.Crew, bike.Body) = (vehicle, Own<VehicleCrew>( root ), Own<SkinnedModelRenderer>( root ));
		(bike.HeadAxis, bike.Height, bike.MaxLean) = (head, MassCenter.z, drive.MaxLean);
		(bike.Wheelbase, bike.Cornering) = (wheelbase, BikeCornering);
		// What the Sandbox game's vehicle has for its body, without its wheels.
		(bike.Mass, bike.MassCenter) = (Shape.Mass - 4 * WheelMass, MassCenter);
		(bike.IsPedalled, bike.CrankRatio, bike.CrankTurn) = (drive.IsPedalled, drive.CrankRatio, frame.CrankTurn);
		(bike.PedalPower, bike.WheelRadius) = (drive.PedalPower, Shape.WheelRadius);
		if ( frame.Crank is { } crank && frame.Pedals.Length == 2 )
		{
			bike.Crank = crank;
			bike.Pedals = [frame.Pedal( 0 ), frame.Pedal( 1 )];
		}
		(bike.LeftFoot, bike.RightFoot, bike.FootDown) = (left, right, drive.FootDown);

		if ( Own<VehicleDisplay>( root ) is { } display ) display.Facts = BikeFacts( drive );
		if ( Own<VehicleExhaust>( root ) is { } exhaust ) exhaust.Size = drive.Smoke;
		// Much closer than for a jeep.
		if ( Find( root, Camera ) is { } camera )
		{
			Set( camera, "Distance", 160f );
			Set( camera, "Height", 85f );
			Set( camera, "LookHeight", 55f );
		}
		// Nothing to hear but the tyres.
		if ( !HasEngine && Find( root, Sounds ) is { } sounds ) sounds.Enabled = false;
		if ( Find( root, Lights ) is { } lights ) OneHeadlight( root, steering, frame, lights );
	}

	/// <summary>Whether it has an engine, or is pedalled.</summary>
	bool HasEngine => Bike is not { IsPedalled: true } && Shape.Cycle is null;

	/// <summary>The rider's half of a cyclo, once the rest has been put together.</summary>
	void FinishCycle( GameObject root, Works works )
	{
		var shape = Shape.Cycle;
		var cycle = root.AddComponent<VehicleCycle>();
		(cycle.Vehicle, cycle.Body, cycle.CrankRatio) = (Find( root, Vehicle ), Own<SkinnedModelRenderer>( root ), shape.CrankRatio);
		(cycle.Frame, cycle.Wheel, cycle.Crank) = (works.Bones[CycleShape.Frame], works.Bones[CycleShape.Wheel], works.Bones[CycleShape.CrankBone]);
		cycle.Pedals = [.. CycleShape.PedalBones.Select( bone => works.Bones[bone] )];
		var vehicle = cycle.Vehicle;
		if ( vehicle is null ) return;
		// Their hands push the platform, which doesn't turn under them, and their feet go round.
		var grip = Rotation.FromRoll( 90 ) * Rotation.LookAt( new( 0.985f, -0.174f, 0.171f ), new( -0.174f, -0.985f, 0 ) );
		Set( vehicle, "LeftHand", AddPoint( root, "grip_left", new( shape.LeftGrip, grip ) ) );
		Set( vehicle, "RightHand", AddPoint( root, "grip_right", new( shape.LeftGrip.WithY( -shape.LeftGrip.y ), grip ) ) );
		Set( vehicle, "DriverTilt", 10f );
		Set( vehicle, "MaxSway", 0f );
		Set( vehicle, "FootPressAngle", 0f );
		GameObject Foot( string name ) => root.Children.FirstOrDefault( child => child.Name == name );
		if ( (Foot( "foot_clutch" ), Foot( "foot_gas" )) is ({ } left, { } right) )
		{
			Set( vehicle, "BrakeFoot", right );
			cycle.Feet = [left, right];
		}
		// Nothing to hear but the tyres.
		if ( Find( root, Sounds ) is { } sounds ) sounds.Enabled = false;
		if ( Own<VehicleDisplay>( root ) is not { } display ) return;
		display.Facts["Power"] = "What its rider's legs have";
		display.Facts["Gears"] = "One, with a freewheel";
		display.Facts["Drive"] = "Rear wheel, by a chain";
	}

	/// <summary>The lamp on its bars, which turns with them. A car's two are each where the bike's one is.</summary>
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

	Dictionary<string, string> BikeFacts( BikeDrive drive ) => new()
	{
		["Power"] = drive.Power,
		["Weight"] = $"{MathF.Round( Shape.Mass / 4.5359f ) * 10:N0} lb ({Shape.Mass:N0} kg)",
		["Top speed"] = $"{TopSpeed:0} mph ({TopSpeed * 1.609f:0} km/h)",
		["Gears"] = drive.Gearing,
		["Drive"] = drive.Drive,
		["Turning circle"] = $"{TurningCircle:0} ft ({TurningCircle * 0.3048f:0.0} m)"
	};

	/// <summary>One that it already has. While it is being put together, they all count as off.</summary>
	static T Own<T>( GameObject root ) where T : Component => root.Components.Get<T>( FindMode.EverythingInSelf );

	/// <summary>A component of the Sandbox game that it already has.</summary>
	static Component Find( GameObject root, string name ) =>
		Game.TypeLibrary.GetType<Component>( name ) is { } type ? root.Components.Get( type.TargetType, FindMode.EverythingInSelf ) : null;

	/// <summary>Sets a property of one, or of an object that a property holds, such as Steering.DegreesFast.</summary>
	static void Set( object target, string path, object value )
	{
		var names = path.Split( '.' );
		foreach ( var name in names[..^1] ) target = target is null ? null : Game.TypeLibrary.GetPropertyValue( target, name );
		if ( target is not null && !Game.TypeLibrary.SetProperty( target, names[^1], value ) ) Log.Trace( $"There is no {path} to set." );
	}
}
