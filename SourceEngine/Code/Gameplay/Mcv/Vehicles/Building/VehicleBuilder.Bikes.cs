using System;

namespace Source1.Mcv;

/// <summary>Turns a vehicle that has been built like any other into a bike or a cyclo.</summary>
internal sealed partial class VehicleBuilder
{
	/// <summary>
	/// Sideways pull that a rider turns a bike with at speed, as a share of gravity. The tires hold more, but the rear one is driven and
	/// carries most of the weight, and at 0.6 the bike slid around.
	/// </summary>
	const float MaxBikeCornering = 0.45f;
	/// <summary>How far the drawn bars turn at most, in degrees.</summary>
	const float MaxBarAngle = 38;
	/// <summary>Speed below which the bars turn all the way. A cyclo's too.</summary>
	const float BikeFullSteeringSpeedMph = 5;

	/// <summary>
	/// Makes a bike of the vehicle: it balances on two wheels, its bars turn about its steering head, the rider's hands are on the grips
	/// and their feet on the pedals or the floor, and it has one headlight.
	/// </summary>
	void FinishBike( VehicleDefinition.BikeDefinition definition )
	{
		var shape = _shape.Bike;
		TuneBike( definition, shape );
		PutHandsOnBars( shape );
		var (left, right) = PutFeetOnBike( definition );
		AddBike( definition, shape, left, right );

		if ( _exhaust is not null ) _exhaust.Size = definition.SmokeScale;
		// Much closer than for a jeep.
		_camera.Set( "Distance", 160f )
			.Set( "Height", 85f )
			.Set( "LookHeight", 55f );
		// A bike without an engine only has the sounds of its tires.
		if ( !_definition.HasEngine ) _sounds.Disable();
		if ( _lights?.Component is not null ) MoveHeadlightToBars( shape );
	}

	/// <summary>Changes the settings of the Sandbox game's vehicle to those of a bike.</summary>
	void TuneBike( VehicleDefinition.BikeDefinition definition, BikeShape shape )
	{
		// At speed, the bars turn no farther than the tires hold.
		var axis = shape.SteeringAxis.Normal;
		var wheelbase = _shape.FrontWheel.x - _shape.RearWheel.x;
		var fastSpeedMph = _definition.TopSpeedMph * 0.8f;
		var fastSpeed = fastSpeedMph * Units.InchesPerSecondPerMph;
		var fastSteeringAngle =
			MathF.Atan( wheelbase * MaxBikeCornering * Units.Gravity / (fastSpeed * fastSpeed) ).RadianToDegree();
		_vehicle.Set( "Steering.DegreesFast", fastSteeringAngle )
			.Set( "Steering.DegreesBoost", fastSteeringAngle )
			.Set( "Steering.SpeedSlow", BikeFullSteeringSpeedMph )
			.Set( "Steering.SpeedFast", MathF.Max( fastSpeedMph, BikeFullSteeringSpeedMph + 1 ) )
			// A rider keeps the throttle open in a turn. The Sandbox game's cars close it, which would slow a small engine down in every
			// bend.
			.Set( "Steering.TurnThrottleReduceSlow", 0f )
			.Set( "Steering.TurnThrottleReduceFast", 0f )
			.Set( "SteeringWheelAxis", axis )
			// With a raked fork, the front wheel turns less on the ground than the bars do, so the bars have to turn farther.
			// No farther than the rider's arms reach, though.
			.Set( "SteeringWheelAngle", MathF.Min( MaxSteeringAngle / MathF.Max( axis.z, 0.5f ), MaxBarAngle ) )
			// The rider sits up and doesn't sway: the whole bike leans.
			.Set( "DriverTilt", definition.RiderTilt )
			.Set( "MaxSway", 0f )
			.Set( "FootPressAngle", 0f );
	}

	/// <summary>Moves the driver's hands from a steering wheel to the grips.</summary>
	void PutHandsOnBars( BikeShape shape )
	{
		foreach ( var (name, place) in new[] { ("hand_left", shape.LeftGrip), ("hand_right", shape.RightGrip) } )
			if ( _steeringBone.Children.FirstOrDefault( child => child.Name == name ) is { } hand )
				hand.LocalTransform = new( place - shape.SteeringHead, OverhandGrip );
	}

	/// <summary>
	/// Has the rider's feet lean with the bike, and the right one brake where it is. The points of the feet are called after the pedals of
	/// a car.
	/// </summary>
	(GameObject Left, GameObject Right) PutFeetOnBike( VehicleDefinition.BikeDefinition definition )
	{
		var (right, brake, left) = (FindChild( "foot_gas" ), FindChild( "foot_brake" ), FindChild( "foot_clutch" ));
		foreach ( var foot in new[] { right, brake, left }.Where( foot => foot is not null ) ) foot.SetParent( _bodyBone, false );
		if ( definition.LeftFootRest is { } rest && right is not null && left is not null )
		{
			left.LocalPosition = rest;
			right.LocalPosition = rest.WithY( -rest.y );
		}
		if ( right is not null ) _vehicle.Set( "BrakeFoot", right );
		return (left, right);
	}

	void AddBike( VehicleDefinition.BikeDefinition definition, BikeShape shape, GameObject leftFoot, GameObject rightFoot )
	{
		var bike = _root.AddComponent<VehicleBike>();
		bike.Vehicle = _vehicle.Component;
		bike.Crew = _crew;
		bike.Renderer = _renderer;
		bike.SteeringAxis = shape.SteeringAxis.Normal;
		bike.MassCenterHeight = _definition.MassCenter.z;
		bike.MaxLean = definition.MaxLean;
		bike.Wheelbase = _shape.FrontWheel.x - _shape.RearWheel.x;
		bike.MaxCorneringG = MaxBikeCornering;
		// The mass of the body in the Sandbox game's vehicle, which counts the wheels separately.
		bike.Mass = _shape.Mass - 4 * _definition.WheelMass;
		bike.MassCenter = _definition.MassCenter;
		bike.IsPedalDriven = definition.IsPedalDriven;
		bike.CrankRatio = definition.CrankRatio;
		bike.CrankRestAngle = shape.CrankRestAngle;
		bike.PedalPower = definition.PedalPower;
		bike.WheelRadius = _shape.WheelRadius;
		if ( shape.CrankCenter is { } crank && shape.Pedals.Length == 2 )
		{
			bike.CrankCenter = crank;
			bike.Pedals = [shape.PedalCenter( 0 ), shape.PedalCenter( 1 )];
		}
		bike.LeftFoot = leftFoot;
		bike.RightFoot = rightFoot;
		bike.FootDown = definition.FootDown;
		bike.RestLean = definition.RestLean;
		bike.StandingShift = definition.StandingShift;
		bike.RiderTilt = definition.RiderTilt;
		if ( definition.LeftFootRest is { } rest )
			bike.FootRests = [rest - VehicleBike.AnkleFromSole, rest.WithY( -rest.y ) - VehicleBike.AnkleFromSole];
	}

	/// <summary>Puts the lamp on the bars, and takes away the second one, which is at the same place.</summary>
	void MoveHeadlightToBars( BikeShape shape )
	{
		foreach ( var (name, property) in new[] { ("headlight", "LowBeams"), ("high_beam", "HighBeams") } )
		{
			var lamp = FindChild( $"{name}_l" );
			if ( FindChild( $"{name}_r" ) is { } second ) second.Destroy();
			if ( lamp is null ) continue;
			lamp.SetParent( _steeringBone, false );
			lamp.LocalPosition = _definition.Headlight.WithY( 0 ) - shape.SteeringHead;
			_lights.Set( property, lamp.Components.GetAll<SpotLight>( FindMode.EverythingInSelf ).ToList() );
		}
	}

	/// <summary>Adds what moves the half of a cyclo that the rider sits on.</summary>
	/// <param name="moving">The rider's half.</param>
	void FinishCyclo( MovingModel moving )
	{
		var (shape, bones) = (_shape.Cyclo, moving.Bones);
		var cyclo = _root.AddComponent<VehicleCyclo>();
		cyclo.Vehicle = _vehicle.Component;
		cyclo.Renderer = _renderer;
		cyclo.CrankRatio = shape.CrankRatio;
		cyclo.Wheelbase = MathF.Abs( _shape.FrontWheel.x - _shape.RearWheel.x );
		cyclo.Frame = bones[CycloShape.FrameBone];
		cyclo.Wheel = bones[CycloShape.WheelBone];
		cyclo.Crank = bones[CycloShape.CrankBone];
		cyclo.Crew = _crew;
		cyclo.Pedals = [.. CycloShape.PedalBones.Select( bone => bones[bone] )];
		// The rider's hands push the platform, which doesn't turn under them, and their feet go around with the pedals.
		var rightGrip = shape.LeftGrip.WithY( -shape.LeftGrip.y );
		_vehicle.Set( "LeftHand", AddPoint( _root, "grip_left", new( shape.LeftGrip, OverhandGrip ) ) )
			.Set( "RightHand", AddPoint( _root, "grip_right", new( rightGrip, OverhandGrip ) ) )
			.Set( "Steering.SpeedSlow", BikeFullSteeringSpeedMph )
			.Set( "DriverTilt", 10f )
			.Set( "MaxSway", 0f )
			.Set( "FootPressAngle", 0f );
		if ( (FindChild( "foot_clutch" ), FindChild( "foot_gas" )) is ({ } left, { } right) )
		{
			_vehicle.Set( "BrakeFoot", right );
			cyclo.Feet = [left, right];
		}
		// A cyclo only has the sounds of its tires.
		_sounds.Disable();
	}
}
