using System;

namespace Source1.Mcv;

/// <summary>
/// Drives a vehicle that runs on tracks. The Sandbox game only has vehicles with four wheels. Its own one is still there for the engine, the gears, the
/// driver's keys, the lights and the sounds, but its wheels carry next to nothing. What moves this is here: sprung road wheels that press
/// a belt to the ground on each side, grip wherever it touches, and a driver who turns by slowing down the belt on the inside. Everything is in
/// inches, kilograms and seconds.
/// </summary>
[Title( "Vehicle Tracks" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleTracks : Component
{
	/// <summary>The part of the Sandbox game that has the engine.</summary>
	[Property] public Component Vehicle { get; set; }
	/// <summary>The wheels and belts.</summary>
	[Property] public SkinnedModelRenderer Belts { get; set; }

	/// <summary>The middles of the wheels that carry it, on the left. The right ones mirror them.</summary>
	[Property] public List<Vector3> RoadWheels { get; set; } = [];
	/// <summary>These reach to the outside of the belt, where it meets the ground.</summary>
	[Property] public float RoadWheelRadius { get; set; }
	[Property] public float BeltWidth { get; set; }
	[Property] public Vector3 Sprocket { get; set; }
	[Property] public float SprocketRadius { get; set; }
	[Property] public int SprocketTeeth { get; set; }
	[Property] public Vector3 Idler { get; set; }
	[Property] public float IdlerRadius { get; set; }
	/// <summary>Whether that is the last road wheel, so that it goes up and down and the end of the belt with it.</summary>
	[Property] public bool IsIdlerSprung { get; set; }
	/// <summary>Keeps it where it is while it is down.</summary>
	[Property] public VehicleSpade Spade { get; set; }
	/// <summary>How far the springs give under its weight, and how much further a wheel goes up and down.</summary>
	[Property] public float Sag { get; set; } = 3;
	[Property] public float Jounce { get; set; } = 6;

	/// <summary>How hard the engine pulls in a gear of 1 to 1, in meters per second squared, when it has this much power.</summary>
	[Property] public float Pull { get; set; }
	[Property] public float Horsepower { get; set; }
	/// <summary>How many times harder it pulls from a standstill, through its torque converter.</summary>
	[Property] public float Stall { get; set; } = 1;
	[Property] public List<float> Gears { get; set; } = [];
	/// <summary>How fast the last gear goes, in miles per hour.</summary>
	[Property] public float TopSpeed { get; set; }
	/// <summary>What it takes to keep the belts and wheels turning, and what the brakes hold, as shares of its weight.</summary>
	[Property] public float RollingResistance { get; set; } = 0.04f;
	[Property] public float Braking { get; set; } = 0.35f;
	/// <summary>How hard the belts hold on to a dry road, as a share of the weight on them.</summary>
	[Property] public float Grip { get; set; } = 0.75f;
	/// <summary>In square meters.</summary>
	[Property] public float DragArea { get; set; }

	/// <summary>How fast each belt runs, ahead or back.</summary>
	[Sync( SyncFlags.FromHost )] public float LeftSpeed { get; set; }
	[Sync( SyncFlags.FromHost )] public float RightSpeed { get; set; }

	/// <summary>How far the wheels of the Sandbox game turn at most. They only tell how far the driver steers.</summary>
	internal const float SteeringDegrees = 10;

	const float InchesPerMeter = 39.37f, Mph = 17.6f, AirDensity = 1.2f;
	/// <summary>As a share of gravity. A tighter turn than this would have it slide, so the driver doesn't ask for one.</summary>
	const float Cornering = 0.42f;
	/// <summary>The share of the top speed in a gear at which the torque converter has nothing left to add.</summary>
	const float Coupled = 0.7f;
	/// <summary>What a belt with everything that turns with it weighs on the engine, as a share of the vehicle.</summary>
	const float BeltInertia = 0.08f;
	/// <summary>How much the engine holds it back with nobody on the gas, and the most that its steering can do, as shares of its weight.</summary>
	const float EngineBraking = 0.02f, SteeringForce = 0.8f;
	/// <summary>Belts give way sideways more easily than along themselves. Their pads bend as they turn on the spot, or it would take the grip of both belts to do so.</summary>
	const float SideGrip = 0.7f;
	/// <summary>With only a steering key held it swings round at this speed, in miles per hour, about the belt that stands still.</summary>
	const float SwingSpeed = 2.5f;
	/// <summary>How much of the bouncing the shock absorbers take out: all of it at 1. They are on the first and last wheels, and rubbing does the rest.</summary>
	const float Damping = 0.5f, EndShare = 0.35f;
	const int Iterations = 12;
	/// <summary>How level something has to be for a road wheel to go up on it: the share of it that faces up.</summary>
	const float Climbable = 0.5f;
	/// <summary>
	/// The share of a tick's fall that isn't in the speed that can be read yet, and that the ground takes away again. It is measured: with this much, it
	/// stays where it is on level ground. The engine moves it in smaller steps than a tick, or it would be all of it.
	/// </summary>
	const float Falling = 0.5625f;
	/// <summary>How far it can be from where it was parked before that is its new place, in inches, and how fast it goes back there.</summary>
	const float ParkedRange = 1, ParkedSpeed = 3;
	static readonly string[] NoGround = ["player", "npc", "trigger", "projectile", "playerclip"];

	internal static string Side( int side ) => side > 0 ? "l" : "r";
	internal static string RoadWheelBone( int side, int wheel ) => $"road_wheel_{Side( side )}{wheel + 1}";
	internal static string SprocketBone( int side ) => $"sprocket_{Side( side )}";
	internal static string IdlerBone( int side ) => $"idler_{Side( side )}";
	internal static string LinkBone( int side, int link ) => $"link_{Side( side )}{link + 1}";

	/// <summary>Turned so that ahead is that way, whichever way round the belt that is.</summary>
	internal static Rotation Facing( Vector3 direction ) => Rotation.FromPitch( -MathF.Atan2( direction.z, direction.x ).RadianToDegree() );

	/// <summary>The body, as everything that has pushed it in this tick leaves it.</summary>
	sealed class Motion( PhysicsBody body, Vector3 velocity )
	{
		readonly Vector3 _center = body.MassCenter, _inertia = body.Inertia;
		readonly Rotation _axes = body.Rotation * body.InertiaRotation;
		readonly float _mass = body.Mass;
		Vector3 _velocity = velocity, _spin = body.AngularVelocity;

		Vector3 Turn( Vector3 torque )
		{
			var about = _axes.Inverse * torque;
			return _axes * new Vector3( about.x / _inertia.x, about.y / _inertia.y, about.z / _inertia.z );
		}

		public Vector3 Velocity => _velocity;

		public Vector3 At( Vector3 point ) => _velocity + _spin.Cross( point - _center );

		/// <summary>How much faster that point gets that way from a push there of one.</summary>
		public float Give( Vector3 point, Vector3 direction )
		{
			var torque = (point - _center).Cross( direction );
			return 1 / _mass + Turn( torque ).Dot( torque );
		}

		public void Push( Vector3 point, Vector3 impulse )
		{
			_velocity += impulse / _mass;
			_spin += Turn( (point - _center).Cross( impulse ) );
		}

		/// <summary>The same for turning about an axis.</summary>
		public float SpinAbout( Vector3 axis ) => _spin.Dot( axis );
		public float GiveSpin( Vector3 axis ) => Turn( axis ).Dot( axis );
		public void Twist( Vector3 impulse ) => _spin += Turn( impulse );
	}

	/// <summary>A place where a belt touches something.</summary>
	sealed class Contact
	{
		public int Belt;
		/// <summary>The one that presses the belt down there, how far it is pushed up, and whether a shock absorber is on it.</summary>
		public float Offset;
		public bool IsEnd;
		public Vector3 Point, Normal, Along, Across, GroundSpeed;
		public PhysicsBody Ground;
		public float Friction;
		/// <summary>Where no spring gives, the push that it takes to keep out of the ground, and how fast it may or has to go away from it.</summary>
		public bool IsHard;
		public float Parting;
		public float GiveOut, GiveAlong, GiveAcross;
		/// <summary>What has been pushed there in this tick.</summary>
		public float Load, Pulled, Held;

		public Vector3 Push => Normal * Load + Along * Pulled + Across * Held;
	}

	/// <summary>What the Sandbox game's own vehicle makes of the driver's keys, and the power and speed that its settings allow. Players can change those.</summary>
	readonly record struct Controls( bool IsOn, bool IsPulling, bool IsReversing, bool IsLocked, float Brake, float Steering, int Gear, float Power, float Limit );

	readonly List<Contact> _contacts = [];
	readonly float[] _speed = new float[2];
	float[] _offset = [];
	Vector3? _parked;

	/// <summary>Whether the toothed wheel is the one at the front.</summary>
	bool IsPulledAhead => Sprocket.x > Idler.x;

	Vector3 Place( Vector3 left, int side ) => WorldTransform.PointToWorld( left.WithY( left.y * side ) );

	protected override void OnFixedUpdate()
	{
		if ( RoadWheels.Count < 2 || GetComponent<Rigidbody>() is not { PhysicsBody: { } physics } rigidbody ) return;
		if ( _offset.Length != RoadWheels.Count * 2 ) _offset = new float[RoadWheels.Count * 2];
		if ( !Networking.IsHost )
		{
			// The others only need to know where the wheels are.
			_contacts.Clear();
			FindGround();
			return;
		}

		// The Sandbox game puts it to sleep once it is parked and still. A push would wake it up again.
		if ( physics.Sleeping )
		{
			LeftSpeed = RightSpeed = 0;
			return;
		}
		Simulate( physics, Scene.PhysicsWorld.Gravity * rigidbody.GravityScale, Time.Delta );
	}

	void Simulate( PhysicsBody physics, Vector3 gravity, float dt )
	{
		var motion = new Motion( physics, physics.Velocity + gravity * (dt * Falling) );
		var weight = physics.Mass * gravity.Length;
		_contacts.Clear();
		FindGround();
		Spring( motion, gravity, weight, dt );

		var controls = ReadControls();
		var beltMass = BeltInertia * physics.Mass;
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

		// One belt over the other is as fast as the steering gears make it, which is nothing for the inside one in the tightest turn.
		var turn = controls.IsOn && !controls.IsLocked ? Turning( controls.Steering, run, gravity.Length ) : 0;
		var (left, right) = (1 - turn, 1 + turn);
		// That the body turns as fast as the belts make it takes their grip over the length that is on the ground.
		if ( controls.IsLocked ) Hold( motion, physics, beltMass, dt );
		else _parked = null;
		var twist = Solve( motion, beltMass, brake, (left, right, controls.IsOn ? SteeringForce * weight * dt : 0),
			_contacts.Sum( contact => contact.Load * contact.Friction ) * (RoadWheels[0].x - RoadWheels[^1].x) / 4 );
		if ( twist != 0 ) physics.ApplyAngularImpulse( WorldRotation.Up * twist );

		foreach ( var contact in _contacts )
		{
			physics.ApplyImpulseAt( contact.Point, contact.Push );
			// Something light would be shot away by a load that it couldn't carry.
			if ( contact.Ground.IsValid() && contact.Ground.BodyType == PhysicsBodyType.Dynamic )
				contact.Ground.ApplyImpulseAt( contact.Point, -contact.Push.ClampLength( contact.Ground.Mass * 100 ) );
		}

		var wind = physics.Velocity / InchesPerMeter;
		if ( wind.Length > 1 ) physics.ApplyImpulse( wind * (-0.5f * AirDensity * DragArea * wind.Length * dt * InchesPerMeter) );
		(LeftSpeed, RightSpeed) = (_speed[0], _speed[1]);
	}

	Controls ReadControls()
	{
		if ( !Vehicle.IsValid() ) return new() { IsLocked = true };
		T Read<T>( object from, string name ) => from is not null && Game.TypeLibrary.GetPropertyValue( from, name ) is T value ? value : default;
		var engine = Read<object>( Vehicle, "Engine" );
		var isReversing = Read<bool>( Vehicle, "Reversing" );
		return new( Read<bool>( Vehicle, "IsEngineOn" ), Read<bool>( Vehicle, "ThrottleDown" ), isReversing, Read<bool>( Vehicle, "WheelsLocked" ) || Spade.IsValid() && Spade.IsHolding,
			Read<float>( Vehicle, "BrakeInput" ), (Read<float>( Vehicle, "SteerAngle" ) / SteeringDegrees).Clamp( -1, 1 ), Read<int>( Vehicle, "Gear" ),
			Read<float>( engine, "Horsepower" ) / MathF.Max( Horsepower, 1 ), Read<float>( engine, isReversing ? "MaxReverseSpeed" : "MaxSpeed" ) );
	}

	/// <summary>What the engine pulls both belts with together.</summary>
	float DriveForce( Controls controls, float run, float mass )
	{
		if ( !controls.IsOn || Gears.Count == 0 ) return 0;
		var isPulling = controls.IsPulling;
		var limit = MathF.Max( controls.Limit, 1 ) * Mph;
		// Holding it on a hill is the same to the Sandbox game as the handbrake, with which the engine is in neutral.
		if ( controls.IsLocked && run * (controls.IsReversing ? -1 : 1) >= 0 ) return 0;
		if ( !isPulling && controls.Brake == 0 && !controls.IsLocked && MathF.Abs( controls.Steering ) > 0.3f && MathF.Abs( run ) < SwingSpeed * Mph )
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

	/// <summary>How much slower than their middle the inside belt runs, and the outside one faster. At 1 it stands still. To the right is positive.</summary>
	float Turning( float steering, float run, float gravity )
	{
		var tread = RoadWheels[0].y * 2;
		var tightest = MathF.Min( 2 / tread, Cornering * gravity / MathF.Max( run * run, 1 ) );
		return steering * tightest * tread / 2;
	}

	/// <summary>What is under the belts, from one end to the other.</summary>
	void FindGround()
	{
		foreach ( var side in new[] { 1, -1 } )
		{
			for ( var i = 0; i < RoadWheels.Count; i++ ) FindUnderWheel( side, i );
			for ( var i = 1; i < RoadWheels.Count; i++ ) FindUnderBelt( side, i );
			FindAtEnd( side, RoadWheels[0], IsPulledAhead ? Sprocket : Idler, IsPulledAhead ? SprocketRadius : IdlerRadius, 1 );
			if ( IsIdlerSprung ) FindBehind( side );
			else FindAtEnd( side, RoadWheels[^1], IsPulledAhead ? Idler : Sprocket, IsPulledAhead ? IdlerRadius : SprocketRadius, -1 );
		}
	}

	int Index( int side, int wheel ) => wheel + (side > 0 ? 0 : RoadWheels.Count);

	/// <summary>A wheel goes down from as high as its springs let it until the belt under it lies on something.</summary>
	void FindUnderWheel( int side, int wheel )
	{
		ref var offset = ref _offset[Index( side, wheel )];
		offset = -Sag;
		var up = WorldRotation.Up;
		var rest = Place( RoadWheels[wheel], side );
		// It can be in the side of something up there, which it isn't further down.
		for ( var lift = Jounce + 4; lift >= 0; lift -= (Jounce + 4) / 2 )
		{
			var hit = Sweep( rest + up * lift, rest - up * Sag, RoadWheelRadius );
			if ( hit.StartedSolid ) continue;
			if ( !hit.Hit || hit.Normal.Dot( up ) < Climbable ) return;
			offset = lift - hit.Distance;
			var contact = AddContact( side, hit, rest + up * offset );
			contact.Offset = offset;
			contact.IsEnd = wheel == 0 || wheel == RoadWheels.Count - 1;
			return;
		}
	}

	/// <summary>The belt is taut between two wheels, so the edge of something lifts both of them.</summary>
	void FindUnderBelt( int side, int wheel )
	{
		const float Slack = 1, Share = 0.8f;
		var up = WorldRotation.Up;
		var offset = (_offset[Index( side, wheel - 1 )] + _offset[Index( side, wheel )]) / 2;
		var middle = Place( (RoadWheels[wheel - 1] + RoadWheels[wheel]) / 2, side ) + up * (offset - RoadWheelRadius * (1 - Share) + Slack);
		FindHard( side, middle, RoadWheelRadius * Share, -up, RoadWheelRadius * Share );
	}

	/// <summary>From the last wheel on the ground up to the wheel that the belt goes round, and that one itself.</summary>
	void FindAtEnd( int side, Vector3 from, Vector3 to, float radius, int ahead )
	{
		var (forward, up) = (WorldRotation.Forward * ahead, WorldRotation.Up);
		FindHard( side, Place( (from + to) / 2, side ), (RoadWheelRadius + radius) / 2, (forward * 0.4f - up).Normal, RoadWheelRadius );
		FindHard( side, Place( to, side ), radius, (forward - up).Normal, RoadWheelRadius );
		FindHard( side, Place( to, side ), radius, forward, RoadWheelRadius );
	}

	/// <summary>The same where the belt goes round the last road wheel. What that can roll up on lifts it by its spring, so only what is steeper counts here.</summary>
	void FindBehind( int side )
	{
		var (back, up) = (WorldRotation.Backward, WorldRotation.Up);
		var center = Place( RoadWheels[^1], side ) + up * _offset[Index( side, RoadWheels.Count - 1 )];
		FindHard( side, center, RoadWheelRadius, (back - up).Normal, RoadWheelRadius, Climbable );
		FindHard( side, center, RoadWheelRadius, back, RoadWheelRadius, Climbable );
	}

	/// <summary>Feels for something in one direction, from further back inside of the vehicle, that isn't more level than so much.</summary>
	void FindHard( int side, Vector3 center, float radius, Vector3 direction, float back, float level = float.MaxValue )
	{
		const float Skin = 2;
		var hit = Sweep( center - direction * back, center + direction * Skin, radius );
		var facing = -direction.Dot( hit.Normal );
		if ( !hit.Hit || hit.StartedSolid || facing < 0.3f || hit.Normal.Dot( WorldRotation.Up ) >= level ) return;
		var depth = (back - hit.Distance) * facing;
		var contact = AddContact( side, hit, center - direction * (back - hit.Distance) );
		contact.IsHard = true;
		// It comes out of what it is in gently, and may go as far as what it isn't in yet.
		contact.Parting = depth > 0 ? MathF.Min( MathF.Max( depth - 0.3f, 0 ) * 0.2f / Time.Delta, 40 ) : depth / Time.Delta;
	}

	SceneTraceResult Sweep( Vector3 from, Vector3 to, float radius ) => Scene.Trace.Cylinder( BeltWidth, radius, from, to )
		.Rotated( Rotation.LookAt( WorldRotation.Forward, WorldRotation.Left ) ).IgnoreGameObjectHierarchy( GameObject.Root ).WithoutTags( NoGround ).Run();

	Contact AddContact( int side, SceneTraceResult hit, Vector3 center )
	{
		var axle = WorldRotation.Left;
		var tilt = hit.Normal.Dot( axle );
		// All of its width lies on flat ground, and the sweep names any point of it. On a slant it is the edge on that side.
		var point = hit.HitPosition + axle * ((center - hit.HitPosition).Dot( axle ) - (tilt * 5).Clamp( -1, 1 ) * BeltWidth / 2);
		var across = (axle - hit.Normal * tilt).Normal;
		var contact = new Contact
		{
			Belt = side > 0 ? 0 : 1,
			Point = point,
			Normal = hit.Normal,
			Across = across,
			Along = across.Cross( hit.Normal ).Normal,
			Ground = hit.Body,
			GroundSpeed = hit.Body.IsValid() ? hit.Body.GetVelocityAtPoint( point ) : Vector3.Zero,
			Friction = Grip * (hit.Surface?.Friction ?? 0.8f) / 0.8f
		};
		_contacts.Add( contact );
		return contact;
	}

	/// <summary>The springs and shock absorbers of the road wheels.</summary>
	void Spring( Motion motion, Vector3 gravity, float weight, float dt )
	{
		var count = RoadWheels.Count;
		// What the ground gives back of the fall that the speed already has in it isn't a bounce.
		var falling = gravity * dt;
		var stiffness = weight / (count * 2 * Sag);
		var damping = Damping * MathF.Sqrt( gravity.Length / Sag ) * weight / gravity.Length;
		var (end, rest) = (damping * EndShare, damping * (1 - 2 * EndShare) / Math.Max( count - 2, 1 ));
		var soft = _contacts.Where( contact => !contact.IsHard ).ToArray();
		foreach ( var contact in soft )
		{
			var push = stiffness * (contact.Offset + Sag);
			// It meets the hull, or the end of its arm.
			if ( contact.Offset > Jounce ) push += stiffness * 8 * (contact.Offset - Jounce);
			var damper = contact.IsEnd ? end : rest;
			// No more than would stop it in this tick.
			damper /= 1 + damper * dt * motion.Give( contact.Point, contact.Normal );
			push -= damper * (motion.At( contact.Point ) - falling - contact.GroundSpeed).Dot( contact.Normal );
			contact.Load = MathF.Max( push, 0 ) * dt;
		}
		foreach ( var contact in soft ) motion.Push( contact.Point, contact.Normal * contact.Load );
	}

	/// <summary>
	/// With its belts locked, everything that touches the ground holds it together, where it was parked. The passes start from there. A belt weighs so
	/// little against the rest that they would never quite arrive at that, and it would creep down a hill.
	/// </summary>
	void Hold( Motion motion, PhysicsBody physics, float beltMass, float dt )
	{
		if ( _parked is not { } parked || parked.Distance( physics.MassCenter ) > ParkedRange || _contacts.Any( contact => contact.GroundSpeed.Length > 1 ) )
			_parked = parked = physics.MassCenter;
		var back = ((parked - physics.MassCenter) * (0.2f / dt)).ClampLength( ParkedSpeed );
		foreach ( var contact in _contacts ) contact.GroundSpeed += back - contact.Normal * back.Dot( contact.Normal );

		var velocity = motion.Velocity;
		var load = _contacts.Sum( contact => contact.Load );
		foreach ( var contact in _contacts.Where( contact => contact.Load > 0 ) )
		{
			var stop = (contact.GroundSpeed - velocity) * (physics.Mass * contact.Load / load);
			(contact.Pulled, contact.Held) = WithinGrip( contact, stop.Dot( contact.Along ), stop.Dot( contact.Across ) );
			motion.Push( contact.Point, contact.Along * contact.Pulled + contact.Across * contact.Held );
			_speed[contact.Belt] -= contact.Pulled / beltMass;
		}
	}

	static (float Pulled, float Held) WithinGrip( Contact contact, float pulled, float held )
	{
		var most = contact.Load * contact.Friction;
		var total = MathF.Sqrt( pulled * pulled + held * held / (SideGrip * SideGrip) );
		return total > most ? (pulled * most / total, held * most / total) : (pulled, held);
	}

	/// <summary>
	/// Finds the pushes that agree with each other, by going over all of them a few times: brakes that hold a belt, steering gears that tie one to the
	/// other, and ground that a belt neither goes into nor slides over, as far as its grip goes. What it gives back turns the body.
	/// </summary>
	float Solve( Motion motion, float beltMass, float[] brake, (float Left, float Right, float Most) gears, float mostTwist )
	{
		foreach ( var contact in _contacts )
		{
			contact.GiveOut = motion.Give( contact.Point, contact.Normal );
			contact.GiveAlong = motion.Give( contact.Point, contact.Along ) + 1 / beltMass;
			contact.GiveAcross = motion.Give( contact.Point, contact.Across );
		}

		Span<float> braked = stackalloc float[2];
		var geared = 0f;
		var givesGears = (gears.Left * gears.Left + gears.Right * gears.Right) / beltMass;
		var (up, tread) = (WorldRotation.Up, RoadWheels[0].y * 2);
		var twisted = 0f;
		var givesTwist = motion.GiveSpin( up ) + 2 / (beltMass * tread * tread);
		for ( var pass = 0; pass < Iterations; pass++ )
		{
			for ( var belt = 0; belt < 2; belt++ )
			{
				var was = braked[belt];
				braked[belt] = (was - _speed[belt] * beltMass).Clamp( -brake[belt], brake[belt] );
				_speed[belt] += (braked[belt] - was) / beltMass;
			}

			if ( gears.Most > 0 )
			{
				var was = geared;
				geared = (was - (gears.Left * _speed[0] - gears.Right * _speed[1]) / givesGears).Clamp( -gears.Most, gears.Most );
				_speed[0] += gears.Left * (geared - was) / beltMass;
				_speed[1] -= gears.Right * (geared - was) / beltMass;
			}

			if ( mostTwist > 0 )
			{
				var was = twisted;
				twisted = (was - (motion.SpinAbout( up ) - (_speed[1] - _speed[0]) / tread) / givesTwist).Clamp( -mostTwist, mostTwist );
				motion.Twist( up * (twisted - was) );
				_speed[0] += (twisted - was) / (tread * beltMass);
				_speed[1] -= (twisted - was) / (tread * beltMass);
			}

			foreach ( var contact in _contacts )
			{
				if ( contact.IsHard )
				{
					var was = contact.Load;
					var parting = (motion.At( contact.Point ) - contact.GroundSpeed).Dot( contact.Normal );
					contact.Load = MathF.Max( 0, was + (contact.Parting - parting) / contact.GiveOut );
					motion.Push( contact.Point, contact.Normal * (contact.Load - was) );
				}

				var slide = motion.At( contact.Point ) - contact.GroundSpeed;
				var (pulled, held) = WithinGrip( contact, contact.Pulled - (slide.Dot( contact.Along ) - _speed[contact.Belt]) / contact.GiveAlong,
					contact.Held - slide.Dot( contact.Across ) / contact.GiveAcross );
				motion.Push( contact.Point, contact.Along * (pulled - contact.Pulled) + contact.Across * (held - contact.Held) );
				_speed[contact.Belt] -= (pulled - contact.Pulled) / beltMass;
				(contact.Pulled, contact.Held) = (pulled, held);
			}
		}
		return twisted;
	}

	// What can be seen of it.

	/// <summary>How fast the drawn wheels follow the ground, as the Sandbox game's own do.</summary>
	const float Rate = 30;

	/// <summary>The bones of one side, and where the links of its belt are at rest.</summary>
	sealed record Belt( int Side, int[] Wheels, int Sprocket, int Idler, int[] Links, Vector3[] Rest, float Pitch );

	Model _model;
	Transform[] _pose = [];
	Belt[] _belts = [];
	float[] _drawn = [];
	readonly float[] _run = new float[2];

	internal void Pose()
	{
		if ( Application.IsHeadless || !Belts.IsValid() || !Belts.SceneModel.IsValid() || Belts.Model is not { IsError: false } model ) return;
		if ( _model != model || _drawn.Length != RoadWheels.Count * 2 ) Prepare( model );
		if ( _belts.Length == 0 ) return;

		var body = Belts.WorldTransform;
		_pose[0] = body;
		for ( var i = 0; i < _drawn.Length && i < _offset.Length; i++ ) _drawn[i] += (_offset[i] - _drawn[i]) * (1 - MathF.Exp( -Rate * Time.Delta ));
		for ( var i = 0; i < 2; i++ )
		{
			var belt = _belts[i];
			var length = belt.Pitch * belt.Links.Length;
			_run[i] = (_run[i] + (i == 0 ? LeftSpeed : RightSpeed) * Time.Delta) % (length * SprocketTeeth * 100);
			Pose( belt, _run[i], body );
		}
		for ( var bone = 0; bone < _pose.Length; bone++ ) Belts.SceneModel.SetBoneWorldTransform( bone, _pose[bone] );
	}

	void Prepare( Model model )
	{
		_model = model;
		_drawn = new float[RoadWheels.Count * 2];
		_pose = new Transform[model.BoneCount];
		_belts = [];
		int Find( string name ) => model.Bones.HasBone( name ) ? model.Bones.GetBone( name ).Index : -1;
		var belts = new[] { 1, -1 }.Select( side =>
		{
			var links = Enumerable.Range( 0, model.BoneCount ).Select( i => Find( LinkBone( side, i ) ) ).TakeWhile( bone => bone >= 0 ).ToArray();
			var rest = links.Select( ( _, i ) => model.Bones.GetBone( LinkBone( side, i ) ).LocalTransform.Position ).ToArray();
			var length = Enumerable.Range( 0, rest.Length ).Sum( i => rest[i].Distance( rest[(i + 1) % rest.Length] ) );
			return new Belt( side, [.. Enumerable.Range( 0, RoadWheels.Count ).Select( i => Find( RoadWheelBone( side, i ) ) )], Find( SprocketBone( side ) ), Find( IdlerBone( side ) ),
				links, rest, length / Math.Max( rest.Length, 1 ) );
		} ).ToArray();
		if ( belts.All( belt => belt.Links.Length > 2 && belt.Wheels.Append( belt.Sprocket ).Append( IsIdlerSprung ? 0 : belt.Idler ).All( bone => bone >= 0 ) ) ) _belts = belts;
	}

	void Pose( Belt belt, float run, Transform body )
	{
		void Roll( int bone, Vector3 left, float offset, float degrees ) =>
			_pose[bone] = body.ToWorld( new( new( left.x, left.y * belt.Side, left.z + offset ), Rotation.FromPitch( degrees % 360 ) ) );
		for ( var i = 0; i < belt.Wheels.Length; i++ )
			Roll( belt.Wheels[i], RoadWheels[i], _drawn[Index( belt.Side, i )], (run / RoadWheelRadius).RadianToDegree() );
		Roll( belt.Sprocket, Sprocket, 0, run / (belt.Pitch * SprocketTeeth) * 360 );
		if ( !IsIdlerSprung ) Roll( belt.Idler, Idler, 0, (run / IdlerRadius).RadianToDegree() );

		// Every link is the same, so each only ever moves to where the next one was and then starts over.
		var count = belt.Links.Length;
		Span<Vector3> pins = stackalloc Vector3[count];
		for ( var i = 0; i < count; i++ ) pins[i] = Bend( belt, belt.Rest[i] );
		var moved = run / belt.Pitch;
		moved -= MathF.Floor( moved );
		var pin = Along( pins, 0, moved );
		var first = pin;
		for ( var i = 0; i < count; i++ )
		{
			var next = i + 1 < count ? Along( pins, i + 1, moved ) : first;
			_pose[belt.Links[i]] = body.ToWorld( new( pin, Facing( next - pin ) ) );
			pin = next;
		}
	}

	/// <summary>Part of the way from a pin to the next one, on a curve through all of them.</summary>
	static Vector3 Along( Span<Vector3> pins, int pin, float share )
	{
		var count = pins.Length;
		var (before, from, to, after) = (pins[(pin + count - 1) % count], pins[pin], pins[(pin + 1) % count], pins[(pin + 2) % count]);
		return from + (to - before + (before * 2 - from * 5 + to * 4 - after + ((from - to) * 3 + after - before) * share) * share) * (share / 2);
	}

	/// <summary>The belt lies under the wheels and goes up and down with them. Its upper half hangs over them, and is lifted by one that comes up that far.</summary>
	Vector3 Bend( Belt belt, Vector3 pin )
	{
		var offset = OffsetAt( belt.Side, pin.x );
		if ( pin.z > RoadWheels[0].z )
		{
			var above = MathF.Max( 0, offset - Slack( pin ) );
			// Where it goes round the last wheel, it does so in all of its places.
			offset = IsIdlerSprung ? MathX.Lerp( OffsetAt( belt.Side, RoadWheels[^1].x ), above, ((pin.x - RoadWheels[^1].x) / (RoadWheels[^2].x - RoadWheels[^1].x)).Clamp( 0, 1 ) ) : above;
		}
		return pin.WithZ( pin.z + offset );
	}

	/// <summary>How far a wheel is below the upper half of the belt.</summary>
	float Slack( Vector3 pin ) => MathF.Max( 0, pin.z - RoadWheels[0].z - RoadWheelRadius );

	/// <summary>How far the wheels there are up or down, and nothing where the belt goes round the last one, if that is fixed.</summary>
	float OffsetAt( int side, float x )
	{
		float Offset( int wheel ) => _drawn[Index( side, wheel )];
		var last = RoadWheels.Count - 1;
		if ( x >= RoadWheels[0].x ) return Offset( 0 ) * (1 - (x - RoadWheels[0].x) / (MathF.Max( Sprocket.x, Idler.x ) - RoadWheels[0].x)).Clamp( 0, 1 );
		if ( x <= RoadWheels[last].x ) return IsIdlerSprung ? Offset( last ) : Offset( last ) * (1 - (RoadWheels[last].x - x) / (RoadWheels[last].x - MathF.Min( Sprocket.x, Idler.x ))).Clamp( 0, 1 );
		var i = 0;
		while ( RoadWheels[i + 1].x > x ) i++;
		return MathX.Lerp( Offset( i + 1 ), Offset( i ), (x - RoadWheels[i + 1].x) / (RoadWheels[i].x - RoadWheels[i + 1].x) );
	}
}

/// <summary>Puts every link and wheel where it belongs, after the engine has put the model together and before it is drawn.</summary>
public sealed class VehicleTrackPoses : GameObjectSystem<VehicleTrackPoses>
{
	public VehicleTrackPoses( Scene scene ) : base( scene ) => Listen( Stage.FinishUpdate, 100, Pose, nameof( VehicleTrackPoses ) );

	void Pose()
	{
		foreach ( var tracks in Scene.GetAll<VehicleTracks>() ) tracks.Pose();
	}
}
