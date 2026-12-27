using System;

namespace Source1.Mcv;

/// <summary>
/// Drives a tracked vehicle: sprung road wheels press a belt to the ground on each side, and the belts grip wherever they touch.
/// </summary>
/// <remarks>
/// The Sandbox game's own vehicle stays on the object for the engine, the gears, the driver's keys, the lights and the sounds, but its four
/// wheels carry next to nothing. The host simulates in inches, kilograms and seconds. The other machines only find out where the wheels
/// are. A side is 1 for left and -1 for right, and a belt 0 for left and 1 for right.
/// </remarks>
[Title( "Vehicle Tracks" )]
[Category( "Military Conflict: Vietnam" )]
public sealed partial class VehicleTracks : Component
{
	/// <summary>Full lock of the Sandbox game's front wheels. Their angle only tells how far the driver steers.</summary>
	internal const float MaxSteeringDegrees = 10;
	/// <summary>Highest lateral acceleration that the driver asks for, in g. Any more, and the vehicle would slide.</summary>
	const float MaxCorneringG = 0.42f;
	/// <summary>Fraction of a gear's top speed from which the torque converter multiplies no more torque.</summary>
	const float CouplingPointFraction = 0.7f;
	/// <summary>Inertia of a belt and all that turns with it, as a fraction of the vehicle's mass.</summary>
	const float BeltInertiaFraction = 0.08f;
	/// <summary>Engine braking without throttle, as a fraction of the vehicle's weight.</summary>
	const float EngineBrakingFraction = 0.02f;
	/// <summary>Highest force of the steering gear, as a fraction of the vehicle's weight.</summary>
	const float MaxSteeringForceFraction = 0.8f;
	/// <summary>Speed of the outside belt in a turn about the standing inside one, with only a steering key held.</summary>
	const float PivotTurnSpeedMph = 2.5f;
	/// <summary>
	/// Fraction of a tick's gravity that isn't in the body's velocity yet, but that the ground has to cancel. Measured: with this value,
	/// the vehicle stands still on level ground. It is below 1 because the engine splits a tick into smaller steps.
	/// </summary>
	const float PendingGravityFraction = 0.5625f;

	/// <summary>The Sandbox game's component that has the engine and reads the driver's keys.</summary>
	[Property] public Component Vehicle { get; set; }
	/// <summary>Draws the wheels and belts.</summary>
	[Property] public SkinnedModelRenderer Renderer { get; set; }

	/// <summary>Centers of the left road wheels, which carry the vehicle, from front to back. The right ones mirror them.</summary>
	[Property] public List<Vector3> RoadWheels { get; set; } = [];
	/// <summary>Radius of a road wheel with the belt around it, in inches.</summary>
	[Property] public float RoadWheelRadius { get; set; }
	/// <summary>In inches.</summary>
	[Property] public float BeltWidth { get; set; }
	/// <summary>Center of the left drive sprocket, the toothed wheel that pulls the belt.</summary>
	[Property] public Vector3 Sprocket { get; set; }
	/// <summary>In inches.</summary>
	[Property] public float SprocketRadius { get; set; }
	/// <summary>Number of teeth on a sprocket.</summary>
	[Property] public int SprocketTeeth { get; set; }
	/// <summary>Center of the left idler, the wheel at the other end of the belt.</summary>
	[Property] public Vector3 Idler { get; set; }
	/// <summary>Radius of an idler with the belt around it, in inches.</summary>
	[Property] public float IdlerRadius { get; set; }
	/// <summary>Whether the last road wheel is the idler too, so that this end of the belt goes up and down with it.</summary>
	[Property] public bool IsIdlerSprung { get; set; }
	/// <summary>The spade that holds the vehicle in place while it is lowered.</summary>
	[Property] public VehicleSpade Spade { get; set; }
	/// <summary>Compression of the springs under the vehicle's own weight, in inches.</summary>
	[Property] public float Sag { get; set; } = 3;
	/// <summary>Travel of a wheel above that, in inches.</summary>
	[Property] public float Jounce { get; set; } = 6;

	/// <summary>Acceleration in a gear with a ratio of 1 at the full <see cref="Horsepower"/>, in meters per second squared.</summary>
	[Property] public float DirectDriveAcceleration { get; set; }
	/// <summary>Power that gets to the tracks, in horsepower.</summary>
	[Property] public float Horsepower { get; set; }
	/// <summary>Torque multiplication of the torque converter at a standstill. 1 for a vehicle without one.</summary>
	[Property] public float StallTorqueRatio { get; set; } = 1;
	/// <summary>Ratios of the forward gears, the lowest gear first.</summary>
	[Property] public List<float> Gears { get; set; } = [];
	/// <summary>Top speed in the last gear, in miles per hour.</summary>
	[Property] public float TopSpeedMph { get; set; }
	/// <summary>Force to keep the belts and wheels turning, as a fraction of the load on them.</summary>
	[Property] public float RollingResistance { get; set; } = 0.04f;
	/// <summary>Force of the brakes, as a fraction of the vehicle's weight.</summary>
	[Property] public float Braking { get; set; } = 0.35f;
	/// <summary>Friction coefficient of the belts on a dry road.</summary>
	[Property] public float Grip { get; set; } = 0.75f;
	/// <summary>Drag coefficient in air times frontal area, in square meters.</summary>
	[Property] public float DragArea { get; set; }

	/// <summary>Speed of the left belt in inches per second. Negative in reverse.</summary>
	[Sync( SyncFlags.FromHost )] public float LeftSpeed { get; set; }
	/// <summary>Speed of the right belt in inches per second. Negative in reverse.</summary>
	[Sync( SyncFlags.FromHost )] public float RightSpeed { get; set; }

	/// <summary>In inches per second.</summary>
	readonly float[] _beltSpeed = new float[2];

	protected override void OnFixedUpdate()
	{
		if ( RoadWheels.Count < 2 || GetComponent<Rigidbody>() is not { PhysicsBody: { } physics } rigidbody ) return;
		if ( _wheelOffsets.Length != RoadWheels.Count * 2 ) _wheelOffsets = new float[RoadWheels.Count * 2];
		if ( !Networking.IsHost )
		{
			// Everybody else only needs the wheels' offsets.
			_contacts.Clear();
			FindContacts();
			return;
		}

		// The Sandbox game puts a parked vehicle to sleep. Any impulse would wake it up again.
		if ( physics.Sleeping )
		{
			LeftSpeed = RightSpeed = 0;
			return;
		}
		Simulate( physics, Scene.PhysicsWorld.Gravity * rigidbody.GravityScale, Time.Delta );
	}

	/// <summary>Moves the vehicle by one tick.</summary>
	/// <param name="gravity">In inches per second squared.</param>
	void Simulate( PhysicsBody physics, Vector3 gravity, float dt )
	{
		var solverBody = new SolverBody( physics, physics.Velocity + gravity * (dt * PendingGravityFraction) );
		var weight = physics.Mass * gravity.Length;
		_contacts.Clear();
		FindContacts();
		ApplySuspension( solverBody, gravity, weight, dt );

		var controls = DriverControls.Read( Vehicle );
		if ( Spade.IsValid() && Spade.IsHolding ) controls = controls with { IsLocked = true };
		var beltMass = BeltInertiaFraction * physics.Mass;
		var speed = (_beltSpeed[0] + _beltSpeed[1]) / 2;
		var driveForce = ComputeDriveForce( controls, speed, physics.Mass );
		var beltLoad = new float[2];
		foreach ( var contact in _contacts ) beltLoad[contact.Belt] += contact.NormalImpulse;
		var maxBrakeImpulse = new float[2];
		for ( var belt = 0; belt < 2; belt++ )
		{
			_beltSpeed[belt] += driveForce / 2 * dt / beltMass;
			var brakeFraction = controls.IsLocked ? 1 : Braking * controls.Brake + (controls.IsThrottleDown ? 0 : EngineBrakingFraction);
			maxBrakeImpulse[belt] = RollingResistance * beltLoad[belt] + brakeFraction * weight / 2 * dt;
		}

		var speedDifference = controls.IsEngineOn && !controls.IsLocked
			? ComputeSpeedDifference( controls.Steering, speed, gravity.Length )
			: 0;
		var steeringGear = new SteeringGear(
			LeftFactor: 1 - speedDifference,
			RightFactor: 1 + speedDifference,
			MaxImpulse: controls.IsEngineOn ? MaxSteeringForceFraction * weight * dt : 0 );
		if ( controls.IsLocked ) HoldParked( solverBody, physics, beltMass, dt );
		else _parkedPosition = null;
		// The belts turn the body by their grip along the length that is on the ground.
		var maxTwist = _contacts.Sum( contact => contact.NormalImpulse * contact.Friction ) * (RoadWheels[0].x - RoadWheels[^1].x) / 4;
		var twist = SolveImpulses( solverBody, beltMass, maxBrakeImpulse, steeringGear, maxTwist );
		if ( twist != 0 ) physics.ApplyAngularImpulse( WorldRotation.Up * twist );

		foreach ( var contact in _contacts )
		{
			physics.ApplyImpulseAt( contact.Point, contact.Impulse );
			// The full load would shoot away something light.
			if ( contact.GroundBody.IsValid() && contact.GroundBody.BodyType == PhysicsBodyType.Dynamic )
				contact.GroundBody.ApplyImpulseAt( contact.Point, -contact.Impulse.ClampLength( contact.GroundBody.Mass * 100 ) );
		}

		// In meters per second.
		var airVelocity = physics.Velocity / Units.InchesPerMeter;
		if ( airVelocity.Length > 1 )
			physics.ApplyImpulse(
				airVelocity * (-0.5f * Units.AirDensity * DragArea * airVelocity.Length * dt * Units.InchesPerMeter) );
		(LeftSpeed, RightSpeed) = (_beltSpeed[0], _beltSpeed[1]);
	}

	/// <summary>Force of the engine on both belts together.</summary>
	/// <param name="speed">Mean speed of the belts in inches per second.</param>
	/// <param name="mass">Mass of the vehicle in kilograms.</param>
	float ComputeDriveForce( DriverControls controls, float speed, float mass )
	{
		if ( !controls.IsEngineOn || Gears.Count == 0 ) return 0;
		var isPulling = controls.IsThrottleDown;
		var maxSpeed = MathF.Max( controls.TopSpeedMph, 1 ) * Units.InchesPerSecondPerMph;
		// The Sandbox game locks the wheels both for the handbrake, with the engine in neutral, and to hold a vehicle on a hill.
		if ( controls.IsLocked && speed * (controls.IsReversing ? -1 : 1) >= 0 ) return 0;
		var isOnlySteering = !isPulling && controls.Brake == 0 && !controls.IsLocked && MathF.Abs( controls.Steering ) > 0.3f;
		if ( isOnlySteering && MathF.Abs( speed ) < PivotTurnSpeedMph * Units.InchesPerSecondPerMph )
		{
			isPulling = true;
			maxSpeed = PivotTurnSpeedMph / 2 * Units.InchesPerSecondPerMph;
		}
		if ( !isPulling ) return 0;

		var ratio = Gears[controls.Gear.Clamp( 0, Gears.Count - 1 )];
		var speedFraction = MathF.Abs( speed ) / (TopSpeedMph * Units.InchesPerSecondPerMph * Gears[^1] / ratio);
		var torqueMultiplier = 1 + (StallTorqueRatio - 1) * MathF.Max( 0, 1 - speedFraction / CouplingPointFraction );
		var governor = ((maxSpeed - MathF.Abs( speed )) / (maxSpeed * 0.04f)).Clamp( 0, 1 );
		// Players can change the engine's power in the settings of the Sandbox game's vehicle.
		var powerScale = controls.Horsepower / MathF.Max( Horsepower, 1 );
		return DirectDriveAcceleration * powerScale * Units.InchesPerMeter * mass
			* ratio * torqueMultiplier * governor * (controls.IsReversing ? -1 : 1);
	}

	/// <summary>
	/// How much slower the inside belt runs than the vehicle, and how much faster the outside one, as a fraction. At 1, the inside belt
	/// stands still. Positive for a right turn.
	/// </summary>
	/// <param name="speed">In inches per second.</param>
	/// <param name="gravity">In inches per second squared.</param>
	float ComputeSpeedDifference( float steering, float speed, float gravity )
	{
		var tread = RoadWheels[0].y * 2;
		var maxCurvature = MathF.Min( 2 / tread, MaxCorneringG * gravity / MathF.Max( speed * speed, 1 ) );
		return steering * maxCurvature * tread / 2;
	}

	/// <summary>World position of a point that is given for the left side.</summary>
	Vector3 SidePointToWorld( Vector3 left, int side ) => WorldTransform.PointToWorld( left.WithY( left.y * side ) );

	/// <summary>A side's letter in the names of bones.</summary>
	internal static string SideLetter( int side ) => side > 0 ? "l" : "r";
	internal static string RoadWheelBone( int side, int wheel ) => $"road_wheel_{SideLetter( side )}{wheel + 1}";
	internal static string SprocketBone( int side ) => $"sprocket_{SideLetter( side )}";
	internal static string IdlerBone( int side ) => $"idler_{SideLetter( side )}";
	internal static string LinkBone( int side, int link ) => $"link_{SideLetter( side )}{link + 1}";

	/// <summary>Points x along a direction by pitch alone, through all 360 degrees, so that nothing on a belt flips over.</summary>
	internal static Rotation PitchToward( Vector3 direction ) =>
		Rotation.FromPitch( -MathF.Atan2( direction.z, direction.x ).RadianToDegree() );
}
