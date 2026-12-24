using System;

namespace Source1.Mcv;

/// <summary>
/// Drives a vehicle that runs on tracks. The Sandbox game only has vehicles with four wheels. Its own vehicle is still there for the
/// engine, the gears, the driver's keys, the lights and the sounds, but its wheels carry next to nothing. What moves the vehicle is here:
/// sprung road wheels that press a belt to the ground on each side, belts that grip wherever they touch, and a driver who turns by slowing
/// down the belt on the inside. Everything is in inches, kilograms and seconds. A side is 1 for the left and -1 for the right, and a belt 0
/// for the left and 1 for the right.
/// </summary>
[Title( "Vehicle Tracks" )]
[Category( "Military Conflict: Vietnam" )]
public sealed partial class VehicleTracks : Component
{
	/// <summary>The component of the Sandbox game that has the engine.</summary>
	[Property] public Component Vehicle { get; set; }
	/// <summary>The model of the wheels and belts.</summary>
	[Property] public SkinnedModelRenderer Belts { get; set; }

	/// <summary>Centers of the left road wheels, which carry the vehicle, from the front to the back. The right ones mirror them.</summary>
	[Property] public List<Vector3> RoadWheels { get; set; } = [];
	/// <summary>Radius of a road wheel with the belt around it, where that meets the ground, in inches.</summary>
	[Property] public float RoadWheelRadius { get; set; }
	/// <summary>Width of a belt in inches.</summary>
	[Property] public float BeltWidth { get; set; }
	/// <summary>Center of the left sprocket, the toothed wheel that pulls the belt.</summary>
	[Property] public Vector3 Sprocket { get; set; }
	/// <summary>Radius of a sprocket in inches.</summary>
	[Property] public float SprocketRadius { get; set; }
	/// <summary>How many teeth a sprocket has.</summary>
	[Property] public int SprocketTeeth { get; set; }
	/// <summary>Center of the left idler, the wheel at the other end of the belt.</summary>
	[Property] public Vector3 Idler { get; set; }
	/// <summary>Radius of an idler with the belt around it, in inches.</summary>
	[Property] public float IdlerRadius { get; set; }
	/// <summary>Whether the idler is the last road wheel, so that it goes up and down, and that end of the belt with it.</summary>
	[Property] public bool IsIdlerSprung { get; set; }
	/// <summary>The spade that keeps the vehicle where it is while it is down.</summary>
	[Property] public VehicleSpade Spade { get; set; }
	/// <summary>How far the springs give under the vehicle's weight, in inches.</summary>
	[Property] public float Sag { get; set; } = 3;
	/// <summary>How much further up a wheel can go, in inches.</summary>
	[Property] public float Jounce { get; set; } = 6;

	/// <summary>
	/// How hard the engine pulls in a gear of 1 to 1, in meters per second squared, when it has the power of <see cref="Horsepower"/>.
	/// </summary>
	[Property] public float Pull { get; set; }
	/// <summary>Power of the engine that gets to the tracks, in horsepower.</summary>
	[Property] public float Horsepower { get; set; }
	/// <summary>How many times harder the vehicle pulls from a standstill with its torque converter.</summary>
	[Property] public float Stall { get; set; } = 1;
	/// <summary>Ratios of the forward gears, the lowest gear first.</summary>
	[Property] public List<float> Gears { get; set; } = [];
	/// <summary>Top speed in the last gear, in miles per hour.</summary>
	[Property] public float TopSpeed { get; set; }
	/// <summary>What it takes to keep the belts and wheels turning, as a share of the vehicle's weight.</summary>
	[Property] public float RollingResistance { get; set; } = 0.04f;
	/// <summary>What the brakes hold, as a share of the vehicle's weight.</summary>
	[Property] public float Braking { get; set; } = 0.35f;
	/// <summary>How hard the belts hold on to a dry road, as a share of the weight on them.</summary>
	[Property] public float Grip { get; set; } = 0.75f;
	/// <summary>Size of the vehicle seen from ahead, times how badly the air flows around it, in square meters.</summary>
	[Property] public float DragArea { get; set; }

	/// <summary>Speed of the left belt in inches per second. It is negative going back.</summary>
	[Sync( SyncFlags.FromHost )] public float LeftSpeed { get; set; }
	/// <summary>Speed of the right belt in inches per second. It is negative going back.</summary>
	[Sync( SyncFlags.FromHost )] public float RightSpeed { get; set; }

	/// <summary>
	/// Degrees that the wheels of the Sandbox game's vehicle turn at most. Their angle only tells how far the driver steers.
	/// </summary>
	internal const float SteeringDegrees = 10;

	const float InchesPerMeter = 39.37f, Mph = 17.6f, AirDensity = 1.2f;
	/// <summary>
	/// The hardest that the vehicle turns, as a share of gravity. A tighter turn would have it slide, so the driver doesn't ask for one.
	/// </summary>
	const float Cornering = 0.42f;
	/// <summary>The share of the top speed in a gear at which the torque converter has nothing left to add.</summary>
	const float Coupled = 0.7f;
	/// <summary>
	/// How heavy a belt with everything that turns with it is for the engine to speed up, as a share of the vehicle's mass.
	/// </summary>
	const float BeltInertia = 0.08f;
	/// <summary>
	/// How much the engine holds the vehicle back with nobody on the gas, and the most that its steering can do, as shares of its weight.
	/// </summary>
	const float EngineBraking = 0.02f, SteeringForce = 0.8f;
	/// <summary>
	/// Speed at which the vehicle swings around with only a steering key held, in miles per hour. It turns about the belt that stands
	/// still.
	/// </summary>
	const float SwingSpeed = 2.5f;
	/// <summary>
	/// The share of a tick's fall that isn't in the speed that can be read yet, and that the ground takes away again. It is measured: with
	/// this much, the vehicle stays where it is on level ground. It would be all of the fall if the engine didn't move the vehicle in
	/// smaller steps than a tick.
	/// </summary>
	const float Falling = 0.5625f;

	/// <summary>The letter that a side has in the names of bones.</summary>
	internal static string Side( int side ) => side > 0 ? "l" : "r";
	internal static string RoadWheelBone( int side, int wheel ) => $"road_wheel_{Side( side )}{wheel + 1}";
	internal static string SprocketBone( int side ) => $"sprocket_{Side( side )}";
	internal static string IdlerBone( int side ) => $"idler_{Side( side )}";
	internal static string LinkBone( int side, int link ) => $"link_{Side( side )}{link + 1}";

	/// <summary>
	/// The rotation of something on a belt that points ahead in a direction. It works for a belt that runs either way around.
	/// </summary>
	internal static Rotation Facing( Vector3 direction ) => Rotation.FromPitch( -MathF.Atan2( direction.z, direction.x ).RadianToDegree() );

	/// <summary>
	/// What the Sandbox game's own vehicle makes of the driver's keys, and the power and speed that its settings allow. Players can change
	/// those.
	/// </summary>
	/// <param name="IsOn">Whether the engine runs.</param>
	/// <param name="IsPulling">Whether the driver is on the gas.</param>
	/// <param name="IsReversing">Whether the gears are in reverse.</param>
	/// <param name="IsLocked">Whether the handbrake or the spade keeps the belts from running.</param>
	/// <param name="Brake">How hard the driver brakes, from 0 to 1.</param>
	/// <param name="Steering">How far the driver steers, from -1 to 1. To the right is positive.</param>
	/// <param name="Gear">Number of the gear, from 0.</param>
	/// <param name="Power">The engine's power as a share of <see cref="Horsepower"/>.</param>
	/// <param name="Limit">Top speed in miles per hour.</param>
	readonly record struct Controls(
		bool IsOn,
		bool IsPulling,
		bool IsReversing,
		bool IsLocked,
		float Brake,
		float Steering,
		int Gear,
		float Power,
		float Limit );

	/// <summary>Speed of each belt in inches per second.</summary>
	readonly float[] _speed = new float[2];

	/// <summary>The place in the world of a point on the vehicle, which is given for the left side.</summary>
	Vector3 Place( Vector3 left, int side ) => WorldTransform.PointToWorld( left.WithY( left.y * side ) );

	protected override void OnFixedUpdate()
	{
		if ( RoadWheels.Count < 2 || GetComponent<Rigidbody>() is not { PhysicsBody: { } physics } rigidbody ) return;
		if ( _offset.Length != RoadWheels.Count * 2 ) _offset = new float[RoadWheels.Count * 2];
		if ( !Networking.IsHost )
		{
			// The other players' machines only need to know where the wheels are.
			_contacts.Clear();
			FindGround();
			return;
		}

		// The Sandbox game puts the vehicle to sleep once it is parked and still. A push would wake it up again.
		if ( physics.Sleeping )
		{
			LeftSpeed = RightSpeed = 0;
			return;
		}
		Simulate( physics, Scene.PhysicsWorld.Gravity * rigidbody.GravityScale, Time.Delta );
	}

	/// <summary>Moves the vehicle by one tick.</summary>
	/// <param name="physics">The vehicle's body.</param>
	/// <param name="gravity">The pull of gravity in inches per second squared.</param>
	/// <param name="dt">Length of the tick in seconds.</param>
	void Simulate( PhysicsBody physics, Vector3 gravity, float dt )
	{
		var motion = new Motion( physics, physics.Velocity + gravity * (dt * Falling) );
		var weight = physics.Mass * gravity.Length;
		_contacts.Clear();
		FindGround();
		Spring( motion, gravity, weight, dt );

		var controls = ReadControls();
		var beltMass = BeltInertia * physics.Mass;
		// How fast the vehicle runs, as the average of its belts.
		var run = (_speed[0] + _speed[1]) / 2;
		var drive = DriveForce( controls, run, physics.Mass );
		var load = new float[2];
		foreach ( var contact in _contacts ) load[contact.Belt] += contact.Load;
		var brake = new float[2];
		for ( var belt = 0; belt < 2; belt++ )
		{
			_speed[belt] += drive / 2 * dt / beltMass;
			var share = controls.IsLocked ? 1 : Braking * controls.Brake + (controls.IsPulling ? 0 : EngineBraking);
			brake[belt] = RollingResistance * load[belt] + share * weight / 2 * dt;
		}

		// The steering gears make one belt faster than the other. In the tightest turn, the inside one stands still.
		var turn = controls.IsOn && !controls.IsLocked ? Turning( controls.Steering, run, gravity.Length ) : 0;
		var (left, right) = (1 - turn, 1 + turn);
		var gears = (left, right, controls.IsOn ? SteeringForce * weight * dt : 0);
		if ( controls.IsLocked ) Hold( motion, physics, beltMass, dt );
		else _parked = null;
		// For the body to turn as fast as the belts make it, their grip has to work over the length that is on the ground.
		var mostTwist = _contacts.Sum( contact => contact.Load * contact.Friction ) * (RoadWheels[0].x - RoadWheels[^1].x) / 4;
		var twist = Solve( motion, beltMass, brake, gears, mostTwist );
		if ( twist != 0 ) physics.ApplyAngularImpulse( WorldRotation.Up * twist );

		foreach ( var contact in _contacts )
		{
			physics.ApplyImpulseAt( contact.Point, contact.Push );
			// Something light would be shot away by a load that it can't carry.
			if ( contact.Ground.IsValid() && contact.Ground.BodyType == PhysicsBodyType.Dynamic )
				contact.Ground.ApplyImpulseAt( contact.Point, -contact.Push.ClampLength( contact.Ground.Mass * 100 ) );
		}

		var wind = physics.Velocity / InchesPerMeter;
		if ( wind.Length > 1 )
			physics.ApplyImpulse( wind * (-0.5f * AirDensity * DragArea * wind.Length * dt * InchesPerMeter) );
		(LeftSpeed, RightSpeed) = (_speed[0], _speed[1]);
	}

	/// <summary>Reads what the driver does from the Sandbox game's vehicle.</summary>
	Controls ReadControls()
	{
		if ( !Vehicle.IsValid() ) return new() { IsLocked = true };
		var engine = Vehicle.Read<object>( "Engine" );
		var isReversing = Vehicle.Read<bool>( "Reversing" );
		return new(
			IsOn: Vehicle.Read<bool>( "IsEngineOn" ),
			IsPulling: Vehicle.Read<bool>( "ThrottleDown" ),
			IsReversing: isReversing,
			IsLocked: Vehicle.Read<bool>( "WheelsLocked" ) || Spade.IsValid() && Spade.IsHolding,
			Brake: Vehicle.Read<float>( "BrakeInput" ),
			Steering: (Vehicle.Read<float>( "SteerAngle" ) / SteeringDegrees).Clamp( -1, 1 ),
			Gear: Vehicle.Read<int>( "Gear" ),
			Power: SandboxVehicle.ReadFrom<float>( engine, "Horsepower" ) / MathF.Max( Horsepower, 1 ),
			Limit: SandboxVehicle.ReadFrom<float>( engine, isReversing ? "MaxReverseSpeed" : "MaxSpeed" ) );
	}

	/// <summary>The force that the engine pulls both belts with together.</summary>
	/// <param name="controls">What the driver does.</param>
	/// <param name="run">How fast the vehicle runs, in inches per second.</param>
	/// <param name="mass">Mass of the vehicle in kilograms.</param>
	float DriveForce( Controls controls, float run, float mass )
	{
		if ( !controls.IsOn || Gears.Count == 0 ) return 0;
		var isPulling = controls.IsPulling;
		var limit = MathF.Max( controls.Limit, 1 ) * Mph;
		// To the Sandbox game, holding a vehicle on a hill is the same as the handbrake, with which the engine is in neutral.
		if ( controls.IsLocked && run * (controls.IsReversing ? -1 : 1) >= 0 ) return 0;
		var isOnlySteering = !isPulling && controls.Brake == 0 && !controls.IsLocked && MathF.Abs( controls.Steering ) > 0.3f;
		if ( isOnlySteering && MathF.Abs( run ) < SwingSpeed * Mph )
		{
			isPulling = true;
			limit = SwingSpeed / 2 * Mph;
		}
		if ( !isPulling ) return 0;

		var ratio = Gears[controls.Gear.Clamp( 0, Gears.Count - 1 )];
		var share = MathF.Abs( run ) / (TopSpeed * Mph * Gears[^1] / ratio);
		var converter = 1 + (Stall - 1) * MathF.Max( 0, 1 - share / Coupled );
		var governor = ((limit - MathF.Abs( run )) / (limit * 0.04f)).Clamp( 0, 1 );
		return Pull * controls.Power * InchesPerMeter * mass * ratio * converter * governor * (controls.IsReversing ? -1 : 1);
	}

	/// <summary>
	/// How much slower than the vehicle the inside belt runs, and how much faster the outside one, as a share of its speed. At 1, the
	/// inside belt stands still. To the right is positive.
	/// </summary>
	/// <param name="steering">How far the driver steers, from -1 to 1.</param>
	/// <param name="run">How fast the vehicle runs, in inches per second.</param>
	/// <param name="gravity">Gravity in inches per second squared.</param>
	float Turning( float steering, float run, float gravity )
	{
		var tread = RoadWheels[0].y * 2;
		var tightest = MathF.Min( 2 / tread, Cornering * gravity / MathF.Max( run * run, 1 ) );
		return steering * tightest * tread / 2;
	}
}
