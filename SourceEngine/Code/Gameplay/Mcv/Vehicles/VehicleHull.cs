using System;

namespace Source1.Mcv;

/// <summary>
/// Floats a boat and drives it with water jets or oars. The Sandbox game only has vehicles with four wheels. Its own vehicle is still there
/// for the driver's keys, the lights and the sounds, but its wheels hang in the air inside the hull. What moves the boat is here: the
/// bottom of the hull in patches, each of which the water lifts by how deep the patch is and pushes away by how fast it comes. That by
/// itself has the boat climb out of the water and skim over it, and slam when it falls back. Places on the boat are in inches as
/// everywhere, and forces in newtons, so everything is worked out in meters, kilograms and seconds.
/// </summary>
[Title( "Vehicle Hull" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleHull : Component
{
	/// <summary>The component of the Sandbox game that has the driver's keys.</summary>
	[Property] public Component Vehicle { get; set; }
	/// <summary>
	/// Cross sections of the hull from the stern to the bow, in inches: x is how far ahead the section is, y the height of its lowest line,
	/// and z and w how far out and how high the edge is where the bottom meets the side.
	/// </summary>
	[Property] public List<Vector4> Sections { get; set; } = [];
	/// <summary>Points where the jets come out.</summary>
	[Property] public List<Vector3> Nozzles { get; set; } = [];
	/// <summary>Point where the jets take in water.</summary>
	[Property] public Vector3 Intake { get; set; }

	/// <summary>Power of all engines together, in horsepower.</summary>
	[Property] public float Horsepower { get; set; }
	/// <summary>Engine speed at full power, in turns per minute.</summary>
	[Property] public float MaxRpm { get; set; } = 2800;
	/// <summary>How much water all jets move together at full power, in cubic meters per second.</summary>
	[Property] public float Flow { get; set; }
	/// <summary>The share of the engines' power that ends up in that water.</summary>
	[Property] public float PumpShare { get; set; } = 0.8f;
	/// <summary>Degrees that the jets turn to steer.</summary>
	[Property] public float Deflection { get; set; } = 30;
	/// <summary>The share of a jet's push that is left once it is sent ahead to go astern.</summary>
	[Property] public float AsternShare { get; set; } = 0.45f;
	/// <summary>
	/// Whether a steering key by itself turns the boat where it is. A propeller that swings around does little without the throttle.
	/// </summary>
	[Property] public bool TurnsWhereItIs { get; set; } = true;
	/// <summary>Size of the boat seen from ahead, times how badly the air flows around it, in square meters.</summary>
	[Property] public float DragArea { get; set; }
	/// <summary>
	/// Whether the hull is built to skim. Such a hull has to climb the wave that it pushes ahead before it gets up on top of the water. A
	/// long, slim hull that never skims hardly makes a wave until it nears the most that its length lets it go, and slides along without
	/// the water around it rising and falling much.
	/// </summary>
	[Property] public bool Skims { get; set; } = true;
	/// <summary>
	/// How hard the bottom holds on when it is pushed sideways, compared to that of a hull with a deep V. A flat bottom slides around.
	/// </summary>
	[Property] public float Grip { get; set; } = 1;
	/// <summary>
	/// For a hull that never skims: the share of the water it meets ahead that pushes on it. Most of the water flows around the bow of a
	/// ship, which makes a smaller wave too.
	/// </summary>
	[Property] public float FormDrag { get; set; } = 1;
	/// <summary>
	/// Whether a keel along all of the hull holds its stern against sideways pushes too, as a ship's does. A hull that skims has nothing
	/// there.
	/// </summary>
	[Property] public bool Keel { get; set; }
	/// <summary>
	/// Whether the vehicle runs on land as well, on tracks of its own. The tracks carry it there, and this does nothing at all until the
	/// vehicle is in the water, where it floats the vehicle and pushes it along.
	/// </summary>
	[Property] public bool IsAmphibious { get; set; }
	/// <summary>Top speed in the water of a vehicle that runs on land as well, in miles per hour.</summary>
	[Property] public float WaterSpeed { get; set; }
	/// <summary>
	/// How many times bigger the model is than the real vehicle. The model floats as deep, for its size, as the real one does.
	/// </summary>
	[Property] public float ModelScale { get; set; } = 1;

	/// <summary>Mass that the water lifts for each cubic meter of the model that is under it, in kilograms.</summary>
	float Lifting => Water / (ModelScale * ModelScale * ModelScale);
	/// <summary>For a boat that is rowed: the power that its rower can keep up, in watts. 0 for a boat with engines.</summary>
	[Property] public float RowingPower { get; set; }
	/// <summary>Strokes per minute that this power takes.</summary>
	[Property] public float StrokeRate { get; set; } = 30;
	/// <summary>Where the middle of each blade is in the middle of a stroke, the left one first.</summary>
	[Property] public List<Vector3> Blades { get; set; } = [];

	/// <summary>Speed of the engines in turns per minute, or of the rower in strokes per minute.</summary>
	[Sync( SyncFlags.FromHost )] public float Rpm { get; private set; }
	/// <summary>
	/// How far above idling the engine is, from 0 to 1. The engine has a clutch, so nothing that it drives turns below that speed.
	/// </summary>
	internal float Revving => MaxRpm > IdleRpm ? ((Rpm - IdleRpm) / (MaxRpm - IdleRpm)).Clamp( 0, 1 ) : 0;
	/// <summary>How hard the jets push, from 0 to 1.</summary>
	[Sync( SyncFlags.FromHost )] public float Thrust { get; private set; }
	/// <summary>Whether the boat is pushed astern.</summary>
	[Sync( SyncFlags.FromHost )] public bool IsAstern { get; private set; }
	/// <summary>Degrees that the jets are turned to steer, the right way around for a propeller that swings with them.</summary>
	[Sync( SyncFlags.FromHost )] public float Swing { get; private set; }
	/// <summary>How far through a stroke the rower is, from 0 to 1.</summary>
	[Sync( SyncFlags.FromHost )] public float Stroke { get; private set; }
	/// <summary>How hard the rower rows each oar, from -1 backwards to 1, with x as the left one.</summary>
	[Sync( SyncFlags.FromHost )] public Vector2 Oars { get; private set; }
	/// <summary>
	/// How much the rower holds each blade still in the water, from 0 to 1, with x as the left one. Holding both stops the boat, and
	/// holding one turns it to that side.
	/// </summary>
	[Sync( SyncFlags.FromHost )] public Vector2 Holding { get; private set; }

	/// <summary>The share of a stroke in which the blades are in the water. A stroke starts with that.</summary>
	internal const float Catch = 0.5f;
	/// <summary>Where in a stroke the rower waits for the next one, with the blades out of the water.</summary>
	internal const float Resting = 0.75f;

	/// <summary>
	/// Tag that keeps water from floating the boat by the size of its collision as well, and from slowing it down like a crate. In the
	/// Sandbox game, whatever has this tag meets everything that is solid, but no water and no trigger. Nothing else in that game asks for
	/// the tag.
	/// </summary>
	internal const string NoWaterTag = "bullet";

	/// <summary>Mass of a cubic meter of water and of air in kilograms, and one horsepower in watts.</summary>
	const float Water = 1000, Air = 1.2f, Watts = 745.7f;
	/// <summary>One mile per hour in meters per second.</summary>
	const float Mph = 0.44704f;
	const float InchesPerMeter = 39.37f;
	/// <summary>Engine speed while the engine idles, in turns per minute, and about how long it takes to speed up, in seconds.</summary>
	const float IdleRpm = 600, SpoolTime = 0.9f;
	/// <summary>How much of the speed at the intake a pump gets out of the water that runs in.</summary>
	const float Ram = 0.7f;
	/// <summary>
	/// How hard water pushes a patch that comes at it, how much weaker it pulls one that goes away from it, and how much it rubs along one.
	/// Real hulls that skim have their weight carried this way.
	/// </summary>
	const float Pressure = 0.9f, Suction = 0.35f, Rubbing = 0.0035f;
	/// <summary>
	/// Added to the speed of a patch, in meters per second. Water resists in proportion to the square of the speed, except for making
	/// waves, which takes a push even when the boat bobs up and down slowly.
	/// </summary>
	const float Slowly = 1.2f;
	/// <summary>
	/// How hard it is to push the hull sideways, and how far above the center of mass that push is, in meters. This is what leans the boat
	/// into a turn.
	/// </summary>
	const float SideResistance = 3.5f, LeanHeight = 0.4f;
	/// <summary>
	/// This far behind the center of mass, in meters, nothing under a hull without a keel keeps it from swinging around. It has no rudder
	/// there either.
	/// </summary>
	const float SlidingStern = 3.5f;
	/// <summary>
	/// A boat pushes a wave ahead and has to climb it before it can skim. The first number is how steep that gets, as height over length.
	/// It is that steep at the speed where the wave is as long as the boat, which is the second number times the root of the boat's length
	/// times gravity.
	/// </summary>
	const float Climb = 0.08f, ClimbSpeed = 0.47f;
	/// <summary>
	/// How far above and below the boat the water's surface is looked for, and how much deeper than it floats a boat has to be to be lifted
	/// up when it is put there, in inches.
	/// </summary>
	const float Reach = 400, Sunk = 12;

	/// <summary>A piece of the bottom, seen from below. Everything about it is in meters.</summary>
	/// <param name="Middle">Its middle on the boat.</param>
	/// <param name="Normal">Direction out of the hull.</param>
	/// <param name="Area">Its area seen from straight below.</param>
	/// <param name="Slant">How many times bigger it is than that because it is slanted.</param>
	/// <param name="Height">Height from its lowest to its highest point.</param>
	/// <param name="Section">Number of the cross section that it is around.</param>
	readonly record struct Patch( Vector3 Middle, Vector3 Normal, float Area, float Slant, float Height, int Section );

	/// <summary>The water's surface around the boat.</summary>
	/// <param name="Level">Height at the middle of the boat, in inches.</param>
	/// <param name="Slope">How much higher it gets for each unit along the map's x and y.</param>
	readonly record struct Surface( float Level, Vector3 Slope );

	/// <summary>
	/// What the Sandbox game's own vehicle makes of the driver's keys, and the power and speed that its settings allow. Players can change
	/// those.
	/// </summary>
	/// <param name="IsOn">Whether the engine runs, which it does while there is a driver.</param>
	/// <param name="IsPulling">Whether the driver is on the gas.</param>
	/// <param name="IsReversing">Whether the boat goes astern.</param>
	/// <param name="IsLocked">Whether the driver stops the boat.</param>
	/// <param name="Steering">How far the driver steers, from -1 to 1. To the right is positive.</param>
	/// <param name="Power">The engine's power as a share of <see cref="Horsepower"/>.</param>
	/// <param name="Limit">Top speed in miles per hour.</param>
	internal readonly record struct Controls(
		bool IsOn,
		bool IsPulling,
		bool IsReversing,
		bool IsLocked,
		float Steering,
		float Power,
		float Limit );

	/// <summary>The bottom of the hull.</summary>
	Patch[] _patches = [];
	/// <summary>How hard the engine works, from 0 to 1. It takes a while to speed up.</summary>
	float _spool;
	/// <summary>What pushes and turns the boat in this tick, in newtons and newton-meters.</summary>
	Vector3 _force, _torque;

	protected override void OnEnabled() => _patches = Cut( Sections ).ToArray();

	/// <summary>
	/// Lifts a boat that was put under water up to the surface. Whoever puts one on a river doesn't mean the ground under it.
	/// </summary>
	protected override void OnStart()
	{
		if ( !Networking.IsHost || GetComponent<Rigidbody>() is not { } body || FindSurface() is not { } surface ) return;
		var rise = surface.Level - FindDraft( body.MassOverride ) - WorldPosition.z;
		if ( rise < Sunk ) return;
		WorldPosition += Vector3.Up * rise;
		Transform.ClearInterpolation();
	}

	/// <summary>Cuts the bottom into patches, two on each side of the middle for every cross section.</summary>
	static IEnumerable<Patch> Cut( List<Vector4> sections )
	{
		// The first and the last section reach this far past where they were taken, in inches.
		const float End = 9;
		for ( var i = 0; i < sections.Count; i++ )
		{
			var here = sections[i];
			var (behind, ahead) = (sections[Math.Max( i - 1, 0 )], sections[Math.Min( i + 1, sections.Count - 1 )]);
			var front = i == sections.Count - 1 ? here.x + End : (here.x + ahead.x) / 2;
			var back = i == 0 ? here.x - End : (here.x + behind.x) / 2;
			var length = front - back;
			var across = (here.w - here.y) / here.z;
			foreach ( var side in new[] { 1, -1 } )
				foreach ( var share in new[] { 0.25f, 0.75f } )
				{
					var along = MathX.Lerp( ahead.y - behind.y, ahead.w - behind.w, share ) / (ahead.x - behind.x);
					var outside = new Vector3( along, across * side, -1 );
					var middle = new Vector3( here.x, here.z * share * side, MathX.Lerp( here.y, here.w, share ) );
					yield return new(
						Middle: middle / InchesPerMeter,
						Normal: outside.Normal,
						Area: length * here.z / 2 / (InchesPerMeter * InchesPerMeter),
						Slant: outside.Length,
						Height: ((here.w - here.y) / 2 + MathF.Abs( along ) * length / 2) / InchesPerMeter,
						Section: i );
				}
		}
	}

	/// <summary>How far under water a patch is whose middle is that deep. If only a part of it is under water, that part counts.</summary>
	static float Under( float depth, float height )
	{
		var half = height / 2;
		if ( depth >= half ) return depth;
		return depth <= -half ? 0 : (depth + half) * (depth + half) / (2 * height);
	}

	/// <summary>How deep a boat of that mass floats when it lies level, in inches.</summary>
	float FindDraft( float mass )
	{
		// Half of what is left is ruled out each time.
		var (low, high) = (0f, 120f);
		for ( var i = 0; i < 20; i++ )
		{
			var draft = (low + high) / 2;
			var volume = _patches.Sum( patch => patch.Area * Under( draft / InchesPerMeter - patch.Middle.z, patch.Height ) );
			if ( volume * Lifting < mass ) low = draft;
			else high = draft;
		}
		return low;
	}

	/// <summary>
	/// The water's surface that the boat is in or over, or null if there is none. On a map of the game the water is flat. The engine's own
	/// water can have waves.
	/// </summary>
	Surface? FindSurface()
	{
		var (stern, bow) = (Sections.Count > 0 ? Sections[0].x : 0, Sections.Count > 0 ? Sections[^1].x * 0.7f : 0);
		Vector3 Place( float x, float y ) => WorldTransform.PointToWorld( new Vector3( x, y, 0 ) ).WithZ( WorldPosition.z );
		var middle = WorldPosition;
		if ( LevelAt( middle ) is not { } level )
		{
			// On its way over a bank, one end of the boat can be in the water already.
			if ( LevelAt( Place( bow, 0 ) ) is { } ahead ) return new( ahead, Vector3.Zero );
			return LevelAt( Place( stern, 0 ) ) is { } behind ? new( behind, Vector3.Zero ) : null;
		}
		if ( !WaterBody.Find( Scene, middle.WithZ( level - 1 ) ).IsValid() ) return new( level, Vector3.Zero );

		// Three points on the surface around the boat say how it slopes.
		var width = Sections.Max( section => section.z );
		var (front, left, right) = (Place( bow, 0 ), Place( stern, width ), Place( stern, -width ));
		front = front.WithZ( LevelAt( front ) ?? level );
		left = left.WithZ( LevelAt( left ) ?? level );
		right = right.WithZ( LevelAt( right ) ?? level );
		var normal = (front - right).Cross( left - right );
		if ( normal.z < 0 ) normal = -normal;
		if ( normal.z < 1 ) return new( level, Vector3.Zero );
		var slope = new Vector3( -normal.x / normal.z, -normal.y / normal.z, 0 );
		return new( front.z + slope.Dot( middle - front ), slope );
	}

	/// <summary>Height of the water's surface over or under a point in the world, in inches, or null if there is no water.</summary>
	float? LevelAt( Vector3 place )
	{
		if ( WaterBody.Find( Scene, place ) is { } body )
		{
			var point = body.ToSurface( place );
			return body.FromSurface( point.WithZ( body.SampleHeight( point ) ) ).z;
		}
		var top = place + Vector3.Up * Reach;
		var hit = Scene.Trace.Ray( top, place + Vector3.Down * Reach ).WithTag( "water" ).HitTriggersOnly().Run();
		if ( hit.Hit && !hit.StartedSolid ) return hit.HitPosition.z;
		if ( !hit.StartedSolid ) return null;
		var depth = SourceWaterMap.ExplosionDepth( Scene, top, 8192, true );
		return depth is { } above && float.IsFinite( above ) ? top.z + above : null;
	}

	/// <summary>
	/// Height of the water's surface around the boat, for what everybody's machine shows of it, or null if there is no water.
	/// </summary>
	internal float? Level => FindSurface()?.Level;

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || GetComponent<Rigidbody>() is not { PhysicsBody: { } physics } body ) return;
		var controls = ReadControls();
		// A push would wake the boat up again.
		if ( physics.Sleeping && !controls.IsOn )
		{
			Rpm = Thrust = _spool = 0;
			return;
		}
		Simulate( physics, controls, (Scene.PhysicsWorld.Gravity * body.GravityScale).Length / InchesPerMeter, Time.Delta );
	}

	/// <summary>Adds a force at a point.</summary>
	/// <param name="arm">Where that point is from the center of mass, in meters.</param>
	/// <param name="force">The force in newtons.</param>
	void Push( Vector3 arm, Vector3 force )
	{
		_force += force;
		_torque += arm.Cross( force );
	}

	/// <summary>Moves the boat by one tick.</summary>
	/// <param name="physics">The boat's body.</param>
	/// <param name="controls">What the driver does.</param>
	/// <param name="gravity">Gravity in meters per second squared.</param>
	/// <param name="dt">Length of the tick in seconds.</param>
	void Simulate( PhysicsBody physics, Controls controls, float gravity, float dt )
	{
		_force = _torque = Vector3.Zero;
		var (velocity, spin, mass) = (physics.Velocity / InchesPerMeter, physics.AngularVelocity, physics.Mass);
		var (turned, center) = (WorldRotation, physics.MassCenter);
		// Where a point of the boat is from the center of mass, in meters.
		Vector3 Arm( Vector3 meters ) => turned * meters + (WorldPosition - center) / InchesPerMeter;
		var speed = velocity.Dot( turned.Forward );

		var surface = FindSurface();
		var lifted = 0f;
		if ( surface is { } water )
		{
			// Height of the water over the center of mass, and how steep the water is: with the map's own waves, and the one that the boat
			// climbs.
			var level = (water.Level - center.z) / InchesPerMeter;
			var length = (Sections[^1].x - Sections[0].x) / InchesPerMeter;
			var wave = Wave( MathF.Abs( speed ) / (ClimbSpeed * MathF.Sqrt( length * gravity )) );
			var climb = MathF.Sign( speed ) * Climb * (Skims ? wave : wave * wave * FormDrag);
			var slope = water.Slope + turned.Forward.WithZ( 0 ).Normal * climb;
			lifted = Float( Arm, velocity, spin, level, slope, gravity );
			if ( turned.Up.z < 0.7f && lifted > 0.3f )
			{
				// A capsized boat is nearly always empty of water and heavy at the bottom, so it comes back up.
				var over = turned.Up.Cross( Vector3.Up );
				_torque += (over.Length > 0.2f ? over.Normal : turned.Forward) * (mass * gravity * 1.5f) - spin * (mass * 2);
			}
			if ( !controls.IsOn )
			{
				// Nobody is at the wheel, so the boat is at anchor once it has run out of speed.
				_force -= velocity.WithZ( 0 ).ClampLength( 1 ) * (mass * 0.6f);
				_torque -= Vector3.Up * (spin.z * mass * 4);
			}
		}
		if ( IsAmphibious && lifted <= 0 )
		{
			// On land, its tracks drive the vehicle.
			Rpm = Thrust = _spool = 0;
			return;
		}
		if ( RowingPower > 0 ) Row( Arm, controls, turned, velocity, spin, speed, dt );
		else
		{
			var depth = surface is { } around ? around.Level - WorldTransform.PointToWorld( Intake ).z : 0;
			Drive( Arm, controls, turned, speed, depth, dt );
		}
		// The tracks of a vehicle that swims already have the air hold it back.
		if ( !IsAmphibious ) _force -= velocity * (0.5f * Air * DragArea * velocity.Length);

		physics.ApplyImpulse( _force * (dt * InchesPerMeter) );
		physics.ApplyAngularImpulse( _torque * (dt * InchesPerMeter * InchesPerMeter) );
	}

	/// <summary>
	/// Size of the wave that a boat makes, as a share of the biggest one, by its speed as a share of the speed at which the wave is that
	/// big.
	/// </summary>
	static float Wave( float speed ) =>
		speed < 1 ? speed * speed * MathF.Exp( 1 - speed * speed ) : 2 / (1 + speed * speed);

	/// <summary>Has the water push the hull.</summary>
	/// <param name="arm">Says where a point of the boat is from the center of mass, in meters.</param>
	/// <param name="velocity">Velocity of the boat in meters per second.</param>
	/// <param name="spin">How fast the boat turns, in radians per second.</param>
	/// <param name="level">Height of the water over the center of mass, in meters.</param>
	/// <param name="slope">How much higher the water gets for each meter along the map's x and y.</param>
	/// <param name="gravity">Gravity in meters per second squared.</param>
	/// <returns>How many cubic meters of water the hull pushes aside.</returns>
	float Float( Func<Vector3, Vector3> arm, Vector3 velocity, Vector3 spin, float level, Vector3 slope, float gravity )
	{
		var upwards = (Vector3.Up - slope).Normal;
		var (left, up) = (WorldRotation.Left, WorldRotation.Up);
		Span<float> depths = stackalloc float[_patches.Length];
		// The number of the front section that is in the water.
		var front = -1;
		for ( var i = 0; i < _patches.Length; i++ )
		{
			var at = arm( _patches[i].Middle );
			depths[i] = level + slope.Dot( at ) - at.z;
			if ( depths[i] > -_patches[i].Height / 2 ) front = Math.Max( front, _patches[i].Section );
		}
		if ( front < 0 ) return 0;

		// When the boat skims, the water pushes the most where it first meets the bottom, and hardly at all at the stern.
		var stern = Sections[0].x - 10;
		var bow = front == 0 ? Sections[0].x + 10 : (Sections[front].x + Sections[front - 1].x) / 2;
		var middle = GetComponent<Rigidbody>().MassCenterOverride.x;
		var lifted = 0f;
		for ( var i = 0; i < _patches.Length; i++ )
		{
			var patch = _patches[i];
			var depth = Under( depths[i], patch.Height );
			if ( depth <= 0 ) continue;
			var at = arm( patch.Middle );
			var moving = velocity + spin.Cross( at );
			var (fast, outside) = (moving.Length, WorldRotation * patch.Normal);
			// How fast the patch comes at the water, and what share of the patch is wet.
			var meets = moving.Dot( outside );
			var wet = (depths[i] / patch.Height + 0.5f).Clamp( 0, 1 );
			var sweep = 0.5f * Water * patch.Area * patch.Slant * wet;
			var ahead = Sections[patch.Section].x;

			// The water lifts the patch, pushes against it, and rubs along it.
			var push = upwards * (Lifting * gravity * patch.Area * depth);
			var pressure = meets > 0 ? Pressure * 2 * ((ahead - stern) / (bow - stern)).Clamp( 0, 1 ) : Suction;
			// A hull that never skims makes waves only as it rises and falls. As it goes along, the water only has to get out of its way.
			var resistance = Skims ? (fast + Slowly) * meets : fast * meets * FormDrag + Slowly * moving.z * outside.z;
			push -= outside * (sweep * pressure * resistance);
			push -= (moving - outside * meets) * (sweep * Rubbing * fast);
			Push( at, push );

			// The sides and the sharp bow of a hull hold on when it goes sideways.
			var hold = Keel ? 1 : 1 - ((middle - ahead) / InchesPerMeter / SlidingStern).Clamp( 0, 1 );
			var side = 0.5f * Water * SideResistance * Grip * hold * MathF.Min( depth, 0.6f ) * MathF.Sqrt( patch.Area );
			// That push is above the center of mass, so it would also push back as the bottom swings out when the boat rolls, and rock it
			// harder. A hull that never skims rolls more easily, so for that only its going sideways and its turning count.
			var sliding = Skims ? moving : velocity + (up * spin.Dot( up )).Cross( at );
			Push( at - up * at.Dot( up ) + up * LeanHeight, left * (-side * (fast + 0.3f) * sliding.Dot( left )) );
			lifted += patch.Area * depth * Lifting / Water;
		}
		return lifted;
	}

	/// <summary>
	/// Drives the boat with its jets. They push by how much faster the water leaves than it came in. The driver turns them to steer, and
	/// drops a lid in front of them to send them ahead, which stops the boat within a few of its own lengths.
	/// </summary>
	/// <param name="arm">Says where a point of the boat is from the center of mass, in meters.</param>
	/// <param name="controls">What the driver does.</param>
	/// <param name="turned">Rotation of the boat.</param>
	/// <param name="speed">Speed of the boat ahead, in meters per second.</param>
	/// <param name="depth">How deep the intake of the jets is under water, in inches.</param>
	/// <param name="dt">Length of the tick in seconds.</param>
	void Drive( Func<Vector3, Vector3> arm, Controls controls, Rotation turned, float speed, float depth, float dt )
	{
		// Speed below which the boat has stopped, in meters per second, and how hard the engine works to turn it where it is.
		const float Still = 0.3f, Turning = 0.8f;
		var isStopping = controls.IsOn && controls.IsLocked && MathF.Abs( speed ) > Still;
		var isPulling = controls.IsOn && controls.IsPulling && !controls.IsLocked;
		// With only a steering key held, the lids are half down, so that the jets push to the side and nowhere else.
		var isTurning = TurnsWhereItIs && controls.IsOn && !isPulling && !isStopping && MathF.Abs( controls.Steering ) > 0.1f;
		Swing = controls.IsOn ? Deflection * controls.Steering : 0;
		var work = 0f;
		if ( isPulling || isStopping ) work = 1;
		else if ( isTurning ) work = Turning;
		_spool += (work - _spool) * MathF.Min( 1, dt / SpoolTime );
		IsAstern = isStopping ? speed > 0 : isPulling && controls.IsReversing;

		// The jets suck in air when the intake comes out of the water.
		var filled = (depth / InchesPerMeter / 0.1f).Clamp( 0, 1 );
		Rpm = controls.IsOn ? MathX.Lerp( IdleRpm, MaxRpm, _spool ) : 0;
		Thrust = _spool * filled;
		if ( _spool < 0.01f || filled <= 0 || Flow <= 0 || Nozzles.Count == 0 ) return;

		// A boat with more power than it needs is held to its top speed, as its engines would be at the highest speed that they turn.
		var limit = MathF.Max( WaterSpeed > 0 ? WaterSpeed : controls.Limit, 1 ) * Mph;
		var power = Horsepower * Watts * PumpShare * controls.Power * _spool * _spool * _spool * Throttled( limit, speed );
		var flow = Water * Flow * _spool;
		var jet = MathF.Sqrt( 2 * power / flow + Ram * MathF.Max( speed, 0 ) * MathF.Max( speed, 0 ) );
		var angle = (Deflection * controls.Steering).DegreeToRadian();
		var share = IsAstern ? -AsternShare : 1;
		if ( isTurning ) share = 0;
		var ahead = turned.Forward * (flow * filled * (jet * MathF.Cos( angle ) * share - speed));
		var aside = turned.Left * (flow * filled * jet * MathF.Sin( angle ) * (IsAstern ? AsternShare : 1));
		var push = ahead + aside;
		foreach ( var nozzle in Nozzles ) Push( arm( nozzle / InchesPerMeter ), push / Nozzles.Count );
	}

	/// <summary>
	/// The share of its push that a boat still gets at a speed, from 1 up to its top speed down to 0 a little above that.
	/// </summary>
	static float Throttled( float limit, float speed ) =>
		((limit * 1.05f - MathF.Abs( speed )) / (limit * 0.05f)).Clamp( 0, 1 );

	/// <summary>
	/// Drives the boat with its oars. A rower keeps up only so much power, which pushes the harder the slower the boat goes, up to what the
	/// blades can grip while it hardly moves. All of the push comes in the part of each stroke that the blades are in the water.
	/// </summary>
	/// <param name="arm">Says where a point of the boat is from the center of mass, in meters.</param>
	/// <param name="controls">What the rower does.</param>
	/// <param name="turned">Rotation of the boat.</param>
	/// <param name="velocity">Velocity of the boat in meters per second.</param>
	/// <param name="spin">How fast the boat turns, in radians per second.</param>
	/// <param name="speed">Speed of the boat ahead, in meters per second.</param>
	/// <param name="dt">Length of the tick in seconds.</param>
	void Row(
		Func<Vector3, Vector3> arm, Controls controls, Rotation turned, Vector3 velocity, Vector3 spin, float speed, float dt )
	{
		// The share of the rower's power that oars get into the water, and the share of that which is left when they are pushed the wrong
		// way.
		const float Efficiency = 0.7f, Backing = 0.6f;
		// Speed of the boat below which the blades slip, in meters per second.
		const float Slipping = 0.8f;
		// How hard the water pushes on a blade held across it, in newtons for each meter per second, and for the square of that. A slow
		// boat still gets some push, so it stops soon.
		const float Drag = 150, Square = 90;
		UpdateStroke( controls, dt );
		for ( var side = 0; side < Math.Min( Blades.Count, 2 ); side++ )
		{
			var at = arm( Blades[side] / InchesPerMeter );
			var along = turned.Forward.WithZ( 0 ).Normal;
			var holding = side == 0 ? Holding.x : Holding.y;
			if ( holding > 0 )
			{
				var going = (velocity + spin.Cross( at )).Dot( along );
				Push( at, along * (-going * (Drag + Square * MathF.Abs( going )) * holding) );
			}
			var oar = (side == 0 ? Oars.x : Oars.y) * (1 - holding);
			if ( oar == 0 || Stroke >= Catch ) continue;
			// Pushing the boat any faster than its top speed is more than the rower can.
			var limit = MathF.Max( controls.Limit, 0.5f ) * Mph;
			var held = MathF.Sign( oar ) == MathF.Sign( speed ) ? Throttled( limit, speed ) : 1;
			var average = Efficiency * (oar < 0 ? Backing : 1) * RowingPower * controls.Power / 2
				/ MathF.Max( MathF.Abs( speed ), Slipping );
			// Over a stroke, this pulse is as much as the average push all the time.
			var pulse = MathF.Sin( MathF.PI * Stroke / Catch ) * MathF.PI / (2 * Catch);
			Push( at, along * (oar * average * pulse * held) );
		}
	}

	/// <summary>
	/// Moves the oars on by one tick. To turn, the rower rows one oar harder than the other, or the other one backwards to turn where the
	/// boat is. To stop, they hold both blades still in the water.
	/// </summary>
	void UpdateStroke( Controls controls, float dt )
	{
		var isOn = controls.IsOn;
		var isStopping = isOn && controls.IsLocked;
		var ahead = 0;
		if ( isOn && controls.IsPulling && !isStopping ) ahead = controls.IsReversing ? -1 : 1;
		var steering = isOn && !isStopping ? controls.Steering : 0;
		Oars = new( (ahead + steering).Clamp( -1, 1 ), (ahead - steering).Clamp( -1, 1 ) );
		// While the boat goes ahead, the rower turns it by holding the oar on the inside of the turn still in the water, as the other pulls
		// on. In a right turn, that is the right one.
		var inside = ahead > 0 ? MathF.Abs( steering ) : 0;
		if ( isStopping ) Holding = Vector2.One;
		else Holding = steering > 0 ? new( 0, inside ) : new( inside, 0 );
		IsAstern = ahead < 0;
		var isRowing = Oars.x != 0 || Oars.y != 0;
		Thrust = 0;

		// The rower finishes the stroke that they are in before they stop, and starts the next one from there.
		var (before, isMoving) = (Stroke, isRowing || MathF.Abs( Stroke - Resting ) > 0.02f);
		if ( isMoving ) Stroke = (Stroke + dt * StrokeRate / 60) % 1;
		if ( !isRowing && before < Resting && Stroke >= Resting ) Stroke = Resting;
		Rpm = isMoving ? StrokeRate : 0;
	}

	/// <summary>Reads what the driver does from the Sandbox game's vehicle.</summary>
	internal Controls ReadControls()
	{
		if ( !Vehicle.IsValid() ) return new() { IsLocked = true };
		var engine = Vehicle.Read<object>( "Engine" );
		var isReversing = Vehicle.Read<bool>( "Reversing" );
		return new(
			IsOn: Vehicle.Read<bool>( "IsEngineOn" ),
			IsPulling: Vehicle.Read<bool>( "ThrottleDown" ),
			IsReversing: isReversing,
			IsLocked: Vehicle.Read<bool>( "WheelsLocked" ),
			Steering: (Vehicle.Read<float>( "SteerAngle" ) / VehicleTracks.SteeringDegrees).Clamp( -1, 1 ),
			Power: SandboxVehicle.ReadFrom<float>( engine, "Horsepower" ) / MathF.Max( Horsepower, 0.01f ),
			Limit: SandboxVehicle.ReadFrom<float>( engine, isReversing ? "MaxReverseSpeed" : "MaxSpeed" ) );
	}
}
