using System;

namespace Source1.Mcv;

/// <summary>Gives the Sandbox game's vehicle the settings of this one, and adds the gears, axles and tracks that it lacks.</summary>
internal sealed partial class VehicleBuilder
{
	/// <summary>Sideways pull that tires hold on a dry road, as a share of gravity.</summary>
	const float TireGrip = 0.75f;
	/// <summary>The same for tires that slide.</summary>
	const float SkidGrip = 0.55f;
	/// <summary>Friction of most ground, which the engine multiplies by that of a tire.</summary>
	const float GroundFriction = 0.8f;
	/// <summary>
	/// Newtons per meter for each kilogram on the springs. On four of them a vehicle bounces a little under twice a second, as a truck does
	/// on its leaf springs.
	/// </summary>
	const float SpringStiffnessPerKilogram = 30;
	/// <summary>How far the torsion bars of a tracked vehicle give under its weight, in inches.</summary>
	const float TrackSag = 3;
	/// <summary>How much farther its road wheels can go up, in inches.</summary>
	const float TrackJounce = 6;

	/// <summary>Acceleration of the vehicle by the engine's full torque in a gear of 1 to 1, in meters per second squared.</summary>
	float DirectDriveAcceleration
	{
		get
		{
			// Torque is power divided by angular speed.
			var watts = _definition.Horsepower * _definition.DrivetrainEfficiency * Units.WattsPerHorsepower;
			var torque = watts / (_definition.MaxRpm / 60 * MathF.Tau);
			return torque * _definition.AxleRatio / (_definition.DriveWheelRadius / Units.InchesPerMeter) / _shape.Mass;
		}
	}

	/// <summary>Degrees that the steered wheels turn for the turning circle. Negative if they are at the back.</summary>
	float MaxSteeringAngle
	{
		get
		{
			var wheelbase = _shape.FrontWheel.x - _shape.RearWheel.x;
			var outerRadius = _definition.TurningCircleFeet * 12 / 2;
			var rearAxleRadius = MathF.Sqrt( outerRadius * outerRadius - wheelbase * wheelbase ) - _shape.FrontWheel.y;
			return MathF.Atan2( wheelbase, rearAxleRadius ).RadianToDegree();
		}
	}

	void TuneVehicle()
	{
		var wheelMass = _definition.WheelMass;
		var rearWheelMass = _shape.TandemSpacing > 0 ? wheelMass * 2 : wheelMass;
		// Steered wheels at the back turn the other way.
		var steeringSign = _shape.FrontWheel.x < _shape.RearWheel.x ? -1 : 1;
		// The Sandbox game's vehicles fall faster than anything real, and no real engine could pull that uphill.
		_vehicle.Set( "Gravity", Units.Gravity )
			.Set( "Body.AddGravity", 0f )
			.Set( "Body.MassOverride", _shape.Mass - 2 * (wheelMass + rearWheelMass) )
			.Set( "Body.MassCenterOverride", _definition.MassCenter )
			.Set( "Engine.Horsepower", _definition.Horsepower * _definition.DrivetrainEfficiency )
			.Set( "Engine.MaxRpm", _definition.MaxRpm )
			.Set( "Engine.GearRatios", _definition.Gears.ToList() )
			.Set( "Engine.AxleRatio", _definition.AxleRatio * _shape.WheelRadius / _definition.DriveWheelRadius )
			.Set( "Engine.ShiftUpRpm", _definition.ShiftRpm )
			.Set( "Engine.ShiftDownRpm", _definition.ShiftRpm * 0.45f )
			.Set( "Engine.MaxSpeed", _definition.TopSpeedMph )
			.Set( "Engine.MaxReverseSpeed", _definition.ReverseSpeedMph )
			// No turbo. The game shows the first two of these in a vehicle's settings in any case.
			.Set( "Engine.BoostMaxSpeed", 0f )
			.Set( "Engine.BoostForce", 0f )
			.Set( "Engine.BoostDuration", 0f )
			.Set( "Engine.BoostDelay", 0f )
			// At speed, the tires slide long before the wheels are turned all the way.
			.Set( "Steering.DegreesSlow", MaxSteeringAngle )
			.Set( "Steering.DegreesFast", 8f * steeringSign )
			.Set( "Steering.DegreesBoost", 8f * steeringSign )
			.Set( "Steering.SpeedSlow", 10f )
			.Set( "Steering.SpeedFast", 35f )
			// The handbrake only locks the wheels. Nothing else swings the vehicle around.
			.Set( "Steering.PowerSlideAccel", 0f )
			.Set( "Steering.BurnoutSpinAccel", 0f )
			.Set( "WheelObstacleCollisions", true );

		// The rolling resistance of all tires is at the back. When the front ones slide sideways in a tight turn, the road can't keep them
		// rolling against any drag, and they would stand still.
		const float tireDrag = 0.02f;
		var rearWeightFraction =
			((_shape.FrontWheel.x - _definition.MassCenter.x) / (_shape.FrontWheel.x - _shape.RearWheel.x)).Clamp( 0.25f, 1 );
		_vehicle.Set( "FrontAxle.RollingResistance", 0f ).Set( "RearAxle.RollingResistance", tireDrag / rearWeightFraction );

		var frontTorque = _definition.HasFrontDrive ? 0.5f : 0;
		var braking = _definition.Braking;
		TuneAxle( "FrontAxle", _shape.FrontWheelRadius, _shape.WheelWidth, wheelMass, frontTorque, braking * 0.55f );
		TuneAxle( "RearAxle", _shape.WheelRadius, _shape.RearWheelWidth, rearWheelMass, 1 - frontTorque, braking * 0.45f );
		if ( !_definition.HasTires ) DisableWheels();
	}

	/// <summary>Gives one axle its settings.</summary>
	/// <param name="axle">Name of the property that holds the axle's settings.</param>
	/// <param name="mass">Mass of one of its wheels.</param>
	/// <param name="torqueFraction">Share of the engine's torque that the axle gets.</param>
	/// <param name="braking">Deceleration by its brakes, as a share of gravity.</param>
	void TuneAxle( string axle, float radius, float width, float mass, float torqueFraction, float braking )
	{
		// The model has its wheels where the loaded springs hold them, so the springs are longer by what they give under the vehicle's
		// weight.
		var stiffness = SpringStiffnessPerKilogram * _definition.SpringStiffnessScale;
		var sag = Units.Gravity / (4 * SpringStiffnessPerKilogram * _definition.SpringStiffnessScale);
		var damping = 1.5f * MathF.Sqrt( _definition.SpringStiffnessScale );
		_vehicle.Set( $"{axle}.WheelRadius", radius )
			.Set( $"{axle}.TyreWidth", width )
			.Set( $"{axle}.WheelMass", mass )
			.Set( $"{axle}.Friction", TireGrip / GroundFriction )
			.Set( $"{axle}.BrakeFriction", SkidGrip / GroundFriction )
			.Set( $"{axle}.SkidFriction", SkidGrip / GroundFriction )
			.Set( $"{axle}.TorqueFactor", torqueFraction )
			.Set( $"{axle}.BrakeFactor", braking )
			.Set( $"{axle}.SpringAdditionalLength", sag )
			.Set( $"{axle}.MaximumCompression", 5f )
			.Set( $"{axle}.SpringConstant", stiffness )
			.Set( $"{axle}.SpringDamping", damping )
			.Set( $"{axle}.SpringDampingCompression", damping )
			.Set( $"{axle}.StabilizerConstant", 4f );
	}

	/// <summary>
	/// Leaves the Sandbox game's wheels without any effect, for a vehicle on tracks or a boat. On tracks they weigh nothing and are only
	/// pressed down by a few newtons. They still roll along, which tells the game how fast the engine turns and when to shift. On a boat
	/// they don't touch anything.
	/// </summary>
	void DisableWheels()
	{
		foreach ( var axle in new[] { "FrontAxle", "RearAxle" } )
			_vehicle.Set( $"{axle}.WheelMass", 0f )
				.Set( $"{axle}.TorqueFactor", 0f )
				.Set( $"{axle}.BrakeFactor", 0f )
				.Set( $"{axle}.RollingResistance", 0f )
				.Set( $"{axle}.SpringAdditionalLength", TrackSag )
				.Set( $"{axle}.MaximumCompression", TrackJounce )
				.Set( $"{axle}.SpringConstant", 0.02f )
				.Set( $"{axle}.SpringDamping", 0f )
				.Set( $"{axle}.SpringDampingCompression", 0f )
				.Set( $"{axle}.StabilizerConstant", 0f );
		// The steering keys count the same at any speed. The tracks know how tight a turn they can take.
		foreach ( var degrees in new[] { "DegreesSlow", "DegreesFast", "DegreesBoost" } )
			_vehicle.Set( $"Steering.{degrees}", VehicleTracks.MaxSteeringDegrees );
		_vehicle.Set( "Steering.SteeringExponent", 1f )
			.Set( "Steering.SteeringRateFast", 3f )
			.Set( "Steering.SteeringRestRateFast", 4f )
			.Set( "Body.MassOverride", _shape.Mass )
			.Set( "WheelObstacleCollisions", false );
	}

	/// <summary>Adds what the Sandbox game's vehicles lack on wheels, such as a low range.</summary>
	void AddDrivetrain()
	{
		var drivetrain = _root.AddComponent<VehicleDrivetrain>();
		drivetrain.Vehicle = _vehicle.Component;
		drivetrain.DragArea = _definition.DragArea;
		drivetrain.Gears = _definition.Gears.ToList();
		drivetrain.LowRange = _definition.LowRange;
		drivetrain.FrontDrive = _definition.HasFrontDrive;
		drivetrain.DirectDriveAcceleration = DirectDriveAcceleration;
		var wheelbase = _shape.FrontWheel.x - _shape.RearWheel.x;
		drivetrain.FrontWeightFraction = (_definition.MassCenter.x - _shape.RearWheel.x) / wheelbase;
		drivetrain.MassCenterHeightRatio = _definition.MassCenter.z / wheelbase;
	}

	/// <summary>Adds what moves the wheels of two rear axles.</summary>
	void AddTandemAxles()
	{
		if ( _shape.TandemWheels is not { Length: > 0 } wheels ) return;
		var tandem = _root.AddComponent<VehicleTandemAxles>();
		tandem.WheelRadius = _shape.WheelRadius;
		tandem.Wheels = wheels.ToDictionary( wheel => wheel.Bone, wheel => wheel.SandboxWheel );
	}

	/// <summary>Adds the tracks that move the vehicle.</summary>
	void AddTracks()
	{
		var shape = _shape.Tracks;
		var belts = AddRenderer( AddPoint( _root, "tracks", Transform.Zero ), shape.Path );
		_tracks = _root.AddComponent<VehicleTracks>();
		_tracks.Vehicle = _vehicle.Component;
		_tracks.Renderer = belts;
		_tracks.RoadWheels = shape.RoadWheels.ToList();
		_tracks.RoadWheelRadius = _shape.WheelRadius;
		_tracks.BeltWidth = shape.BeltWidth;
		_tracks.Sprocket = shape.Sprocket;
		_tracks.SprocketRadius = shape.SprocketRadius;
		_tracks.SprocketTeeth = shape.SprocketTeeth;
		_tracks.Idler = shape.Idler ?? shape.RoadWheels[^1];
		_tracks.IsIdlerSprung = shape.Idler is null;
		// The belt is as thick around the idler as it is under the road wheels.
		_tracks.IdlerRadius = shape.Idler is null ? _shape.WheelRadius
			: shape.IdlerRadius + _shape.WheelRadius - shape.RoadWheelRadius;
		_tracks.Sag = TrackSag;
		_tracks.Jounce = TrackJounce;
		_tracks.DirectDriveAcceleration = DirectDriveAcceleration;
		_tracks.Horsepower = _definition.Horsepower * _definition.DrivetrainEfficiency;
		_tracks.StallTorqueRatio = _definition.StallTorqueRatio;
		_tracks.Gears = _definition.Gears.ToList();
		_tracks.TopSpeedMph = _definition.TopSpeedMph;
		_tracks.RollingResistance = _definition.RollingResistance;
		_tracks.Braking = _definition.Braking;
		_tracks.Grip = TireGrip;
		_tracks.DragArea = _definition.DragArea;

		AddTrackHitboxes();
	}

	/// <summary>
	/// Adds boxes around the belts for shots to hit. They aren't solid, as that would catch on the ground. At both ends the belts are off
	/// the ground, so the boxes are too.
	/// </summary>
	void AddTrackHitboxes()
	{
		var shape = _shape.Tracks;
		var (front, rear, radius, halfWidth) = (_shape.FrontWheel, _shape.RearWheel, _shape.WheelRadius, shape.BeltWidth / 2);
		var top = MathF.Max( shape.Sprocket.z + shape.SprocketRadius, _tracks.Idler.z + _tracks.IdlerRadius );
		var frontEnd = MathF.Max( shape.Sprocket.x + shape.SprocketRadius, _tracks.Idler.x + _tracks.IdlerRadius );
		var rearEnd = MathF.Min( shape.Sprocket.x - shape.SprocketRadius, _tracks.Idler.x - _tracks.IdlerRadius );
		foreach ( var y in new[] { front.y, -front.y } )
		{
			AddHitbox( new( new Vector3( rear.x - radius, y - halfWidth, 0 ), new Vector3( front.x + radius, y + halfWidth, top ) ) );
			AddHitbox( new( new Vector3( rearEnd, y - halfWidth, radius ), new Vector3( frontEnd, y + halfWidth, top ) ) );
		}
	}
}
