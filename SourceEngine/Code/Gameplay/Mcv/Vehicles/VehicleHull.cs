using System;

namespace Source1.Mcv;

/// <summary>
/// Floats a boat and drives it with water jets or oars. The Sandbox game only has vehicles with four wheels. Its own one is still there for the driver's keys, the
/// lights and the sounds, but its wheels hang in the air inside the hull. What moves this is here: the bottom of the hull in patches, each of which the
/// water lifts by how deep it is and pushes away by how fast it comes. That by itself has the boat climb out of the water and skim over it, and slam when
/// it falls back. Sizes are in inches as everywhere, and forces in newtons, so it is all meters, kilograms and seconds in here.
/// </summary>
[Title( "Vehicle Hull" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleHull : Component
{
	/// <summary>The part of the Sandbox game that has the driver's keys.</summary>
	[Property] public Component Vehicle { get; set; }
	/// <summary>
	/// The hull cut across, from the stern to the bow: how far ahead that is, how high its lowest line is there, and how far out and how high the edge
	/// is where its bottom meets its sides.
	/// </summary>
	[Property] public List<Vector4> Sections { get; set; } = [];
	/// <summary>Where the jets come out, and where their water goes in.</summary>
	[Property] public List<Vector3> Nozzles { get; set; } = [];
	[Property] public Vector3 Intake { get; set; }

	[Property] public float Horsepower { get; set; }
	[Property] public float MaxRpm { get; set; } = 2800;
	/// <summary>What all its jets move together at full power, in cubic meters a second, and the share of the power that ends up in that.</summary>
	[Property] public float Flow { get; set; }
	[Property] public float PumpShare { get; set; } = 0.8f;
	/// <summary>How far the jets turn, in degrees, and how much of one is left once it is sent ahead to go astern.</summary>
	[Property] public float Deflection { get; set; } = 30;
	[Property] public float AsternShare { get; set; } = 0.45f;
	/// <summary>Whether a steering key by itself turns it where it is. A propeller that swings round does little without the throttle.</summary>
	[Property] public bool TurnsWhereItIs { get; set; } = true;
	/// <summary>In square meters.</summary>
	[Property] public float DragArea { get; set; }
	/// <summary>
	/// Whether it is built to skim, as a planing hull is: then it has to climb the wave that it pushes ahead before it gets up on top of the water. A long,
	/// slim one that never skims hardly makes a wave until it nears the most that its length lets it go, and slides along without the water around it
	/// rising and falling much.
	/// </summary>
	[Property] public bool Skims { get; set; } = true;
	/// <summary>How hard its bottom holds on when it is pushed sideways, against a deep vee's. A flat one slides round.</summary>
	[Property] public float Grip { get; set; } = 1;
	/// <summary>For one that never skims: the share of the water that meets it ahead which pushes on it. Most of it flows round the bow of a ship, which makes a smaller wave too.</summary>
	[Property] public float FormDrag { get; set; } = 1;
	/// <summary>Whether a keel along all of it holds its stern too, as a ship's does. One that skims has nothing there.</summary>
	[Property] public bool Keel { get; set; }
	/// <summary>
	/// Whether it runs on land as well, on tracks of its own. Those carry it there, and this does nothing at all until it is in the water, where it
	/// floats it and pushes it along, no faster than that, in miles per hour.
	/// </summary>
	[Property] public bool IsAmphibious { get; set; }
	[Property] public float WaterSpeed { get; set; }
	/// <summary>How many times the real one's size its model is. It floats as deep, for its size, as the real one does.</summary>
	[Property] public float ModelScale { get; set; } = 1;

	/// <summary>What the water under it lifts, for each cubic meter of the model's that it is under.</summary>
	float Lifting => Water / (ModelScale * ModelScale * ModelScale);
	/// <summary>
	/// For one that is rowed instead: what its rower can keep up, in watts, the strokes a minute that takes, and where the middle of each blade is in
	/// the middle of a stroke, the left one first.
	/// </summary>
	[Property] public float RowingPower { get; set; }
	[Property] public float StrokeRate { get; set; } = 30;
	[Property] public List<Vector3> Blades { get; set; } = [];

	/// <summary>What the engines turn at, and how hard the jets push, from 0 to 1.</summary>
	[Sync( SyncFlags.FromHost )] public float Rpm { get; private set; }
	/// <summary>How far above idling the engine is, from 0 to 1. It has a clutch, so nothing that it drives turns below that.</summary>
	internal float Revving => MaxRpm > IdleRpm ? ((Rpm - IdleRpm) / (MaxRpm - IdleRpm)).Clamp( 0, 1 ) : 0;
	[Sync( SyncFlags.FromHost )] public float Thrust { get; private set; }
	[Sync( SyncFlags.FromHost )] public bool IsAstern { get; private set; }
	/// <summary>How far the jets are turned to steer, in degrees, the right way round for a propeller that swings with them.</summary>
	[Sync( SyncFlags.FromHost )] public float Swing { get; private set; }
	/// <summary>How far through a stroke the rower is, from 0 to 1, and how hard they row each oar, from -1 backwards to 1, the left one first.</summary>
	[Sync( SyncFlags.FromHost )] public float Stroke { get; private set; }
	[Sync( SyncFlags.FromHost )] public Vector2 Oars { get; private set; }
	/// <summary>How much they hold each blade still in the water, from 0 to 1, the left one first. Both stop it, and one turns it that way.</summary>
	[Sync( SyncFlags.FromHost )] public Vector2 Holding { get; private set; }
	public bool IsHolding => Holding.x > 0.5f && Holding.y > 0.5f;

	/// <summary>The share of a stroke in which the blades are in the water. It starts with that.</summary>
	internal const float Catch = 0.5f;
	/// <summary>Where in one they wait for the next, with the blades out of the water.</summary>
	internal const float Resting = 0.75f;

	/// <summary>
	/// Any water would float it by the size of its collision as well, and slow it down like a crate. In the Sandbox game, what has this tag meets everything
	/// that is solid, but no water and no trigger. Nothing else there asks for it.
	/// </summary>
	internal const string NoWaterTag = "bullet";

	const float InchesPerMeter = 39.37f, Water = 1000, Air = 1.2f, Watts = 745.7f;
	const float IdleRpm = 600, SpoolTime = 0.9f;
	/// <summary>How much of the speed at the intake a pump gets out of the water that runs in.</summary>
	const float Ram = 0.7f;
	/// <summary>How hard water pushes a patch that comes at it, and how much weaker it pulls one that goes. Real hulls that skim have their weight carried this way.</summary>
	const float Pressure = 0.9f, Suction = 0.35f, Rubbing = 0.0035f;
	/// <summary>In meters a second. Water resists in proportion to the square of the speed, but for making waves, which it still takes to bob up and down slowly.</summary>
	const float Slowly = 1.2f;
	/// <summary>How hard it is to push sideways, and how far above its weight that catches it, in meters. It is what leans it into a turn.</summary>
	const float SideResistance = 3.5f, LeanHeight = 0.4f;
	/// <summary>That far behind its weight, in meters, nothing under the hull keeps it from swinging round. It has no keel and no rudder there.</summary>
	const float SlidingStern = 3.5f;
	/// <summary>
	/// A boat pushes a wave ahead and has to climb it before it can skim: up to this steep, at the speed where the wave is as long as the boat. That is this
	/// share of the root of its length times gravity.
	/// </summary>
	const float Climb = 0.08f, ClimbSpeed = 0.47f;
	/// <summary>How far the water reaches from where it is looked for, in inches, and how much deeper than it floats it has to be to be lifted up when it is put there.</summary>
	const float Reach = 400, Sunk = 12;

	/// <summary>A piece of the bottom, seen from below. Everything about it is in meters.</summary>
	readonly record struct Patch( Vector3 Middle, Vector3 Normal, float Area, float Slant, float Height, int Section );

	/// <summary>The surface around it: how high it is at the middle of the boat, and how much that changes for each unit along the map.</summary>
	readonly record struct Surface( float Level, Vector3 Slope );

	/// <summary>What the Sandbox game's own vehicle makes of the driver's keys, and the power and speed that its settings allow. Players can change those.</summary>
	internal readonly record struct Controls( bool IsOn, bool IsPulling, bool IsReversing, bool IsLocked, float Steering, float Power, float Limit );

	Patch[] _patches = [];
	float _spool;
	Vector3 _force, _torque;

	protected override void OnEnabled() => _patches = Cut( Sections ).ToArray();

	/// <summary>Whoever puts it on a river means the surface, not the ground under it.</summary>
	protected override void OnStart()
	{
		if ( !Networking.IsHost || GetComponent<Rigidbody>() is not { } body || FindSurface() is not { } surface ) return;
		var rise = surface.Level - FindDraft( body.MassOverride ) - WorldPosition.z;
		if ( rise < Sunk ) return;
		WorldPosition += Vector3.Up * rise;
		Transform.ClearInterpolation();
	}

	/// <summary>The hull in patches, two on each side of the middle for every section.</summary>
	static IEnumerable<Patch> Cut( List<Vector4> sections )
	{
		// The first and the last one reach this far past where they were taken.
		const float End = 9;
		for ( var i = 0; i < sections.Count; i++ )
		{
			var here = sections[i];
			var (behind, ahead) = (sections[Math.Max( i - 1, 0 )], sections[Math.Min( i + 1, sections.Count - 1 )]);
			var length = (i == sections.Count - 1 ? here.x + End : (here.x + ahead.x) / 2) - (i == 0 ? here.x - End : (here.x + behind.x) / 2);
			var across = (here.w - here.y) / here.z;
			foreach ( var side in new[] { 1, -1 } )
				foreach ( var share in new[] { 0.25f, 0.75f } )
				{
					var along = MathX.Lerp( ahead.y - behind.y, ahead.w - behind.w, share ) / (ahead.x - behind.x);
					var outside = new Vector3( along, across * side, -1 );
					yield return new( new Vector3( here.x, here.z * share * side, MathX.Lerp( here.y, here.w, share ) ) / InchesPerMeter, outside.Normal,
						length * here.z / 2 / (InchesPerMeter * InchesPerMeter), outside.Length, ((here.w - here.y) / 2 + MathF.Abs( along ) * length / 2) / InchesPerMeter, i );
				}
		}
	}

	/// <summary>How far under water a patch is whose middle is that deep. One that is only partly in counts for that part.</summary>
	static float Under( float depth, float height )
	{
		var half = height / 2;
		return depth >= half ? depth : depth <= -half ? 0 : (depth + half) * (depth + half) / (2 * height);
	}

	/// <summary>How deep it floats when it lies level, in inches.</summary>
	float FindDraft( float mass )
	{
		var (low, high) = (0f, 120f);
		for ( var i = 0; i < 20; i++ )
		{
			var draft = (low + high) / 2;
			if ( _patches.Sum( patch => patch.Area * Under( draft / InchesPerMeter - patch.Middle.z, patch.Height ) ) * Lifting < mass ) low = draft;
			else high = draft;
		}
		return low;
	}

	/// <summary>The water that it is in or over. On a map of the game that is flat, and the engine's own can have waves.</summary>
	Surface? FindSurface()
	{
		var (stern, bow) = (Sections.Count > 0 ? Sections[0].x : 0, Sections.Count > 0 ? Sections[^1].x * 0.7f : 0);
		Vector3 Place( float x, float y ) => WorldTransform.PointToWorld( new Vector3( x, y, 0 ) ).WithZ( WorldPosition.z );
		var middle = WorldPosition;
		if ( LevelAt( middle ) is not { } level )
			// On its way over a bank, one end can be in it already.
			return LevelAt( Place( bow, 0 ) ) is { } ahead ? new( ahead, Vector3.Zero ) : LevelAt( Place( stern, 0 ) ) is { } behind ? new( behind, Vector3.Zero ) : null;
		if ( !WaterBody.Find( Scene, middle.WithZ( level - 1 ) ).IsValid() ) return new( level, Vector3.Zero );

		var width = Sections.Max( section => section.z );
		var (front, left, right) = (Place( bow, 0 ), Place( stern, width ), Place( stern, -width ));
		(front, left, right) = (front.WithZ( LevelAt( front ) ?? level ), left.WithZ( LevelAt( left ) ?? level ), right.WithZ( LevelAt( right ) ?? level ));
		var normal = (front - right).Cross( left - right );
		if ( normal.z < 0 ) normal = -normal;
		if ( normal.z < 1 ) return new( level, Vector3.Zero );
		var slope = new Vector3( -normal.x / normal.z, -normal.y / normal.z, 0 );
		return new( front.z + slope.Dot( middle - front ), slope );
	}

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
		return hit.StartedSolid && SourceWaterMap.ExplosionDepth( Scene, top, 8192, true ) is { } depth && float.IsFinite( depth ) ? top.z + depth : null;
	}

	/// <summary>How high the water is around it, for what there is to see of it on everybody's machine.</summary>
	internal float? Level => FindSurface()?.Level;

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || GetComponent<Rigidbody>() is not { PhysicsBody: { } physics } body ) return;
		var controls = ReadControls();
		// A push would wake it up again.
		if ( physics.Sleeping && !controls.IsOn )
		{
			Rpm = Thrust = _spool = 0;
			return;
		}
		Simulate( physics, controls, (Scene.PhysicsWorld.Gravity * body.GravityScale).Length / InchesPerMeter, Time.Delta );
	}

	/// <summary>Adds a force at a point that is that far from its middle of mass.</summary>
	void Push( Vector3 arm, Vector3 force )
	{
		_force += force;
		_torque += arm.Cross( force );
	}

	void Simulate( PhysicsBody physics, Controls controls, float gravity, float dt )
	{
		_force = _torque = Vector3.Zero;
		var (velocity, spin, mass) = (physics.Velocity / InchesPerMeter, physics.AngularVelocity, physics.Mass);
		var (turned, center) = (WorldRotation, physics.MassCenter);
		// From the middle of mass, in meters.
		Vector3 Arm( Vector3 meters ) => turned * meters + (WorldPosition - center) / InchesPerMeter;
		var speed = velocity.Dot( turned.Forward );

		var surface = FindSurface();
		var lifted = 0f;
		if ( surface is { } water )
		{
			// From its middle of mass up to the water, and how steep that gets: the map's own waves, and the one that it climbs.
			var level = (water.Level - center.z) / InchesPerMeter;
			var length = (Sections[^1].x - Sections[0].x) / InchesPerMeter;
			var wave = Wave( MathF.Abs( speed ) / (ClimbSpeed * MathF.Sqrt( length * gravity )) );
			var slope = water.Slope + turned.Forward.WithZ( 0 ).Normal * (MathF.Sign( speed ) * Climb * (Skims ? wave : wave * wave * FormDrag));
			lifted = Float( Arm, velocity, spin, level, slope, gravity );
			if ( turned.Up.z < 0.7f && lifted > 0.3f )
			{
				// It is nearly always empty of water and heavy at the bottom, so it comes back up.
				var over = turned.Up.Cross( Vector3.Up );
				_torque += (over.Length > 0.2f ? over.Normal : turned.Forward) * (mass * gravity * 1.5f) - spin * (mass * 2);
			}
			if ( !controls.IsOn )
			{
				// Nobody is at the wheel, so it is at anchor once it has run out of speed.
				_force -= velocity.WithZ( 0 ).ClampLength( 1 ) * (mass * 0.6f);
				_torque -= Vector3.Up * (spin.z * mass * 4);
			}
		}
		if ( IsAmphibious && lifted <= 0 )
		{
			// On land, its tracks drive it.
			Rpm = Thrust = _spool = 0;
			return;
		}
		if ( RowingPower > 0 ) Row( Arm, controls, turned, velocity, spin, speed, dt );
		else Drive( Arm, controls, turned, speed, surface is { } around ? around.Level - WorldTransform.PointToWorld( Intake ).z : 0, dt );
		// The tracks of one that swims already have the air hold it back.
		if ( !IsAmphibious ) _force -= velocity * (0.5f * Air * DragArea * velocity.Length);

		physics.ApplyImpulse( _force * (dt * InchesPerMeter) );
		physics.ApplyAngularImpulse( _torque * (dt * InchesPerMeter * InchesPerMeter) );
	}

	/// <summary>The size of the wave that it makes, against the biggest one, for its speed against the one at which that is.</summary>
	static float Wave( float speed ) => speed < 1 ? speed * speed * MathF.Exp( 1 - speed * speed ) : 2 / (1 + speed * speed);

	/// <summary>What the water does to the hull. Says how many cubic meters of it the hull pushes aside.</summary>
	float Float( Func<Vector3, Vector3> arm, Vector3 velocity, Vector3 spin, float level, Vector3 slope, float gravity )
	{
		var upwards = (Vector3.Up - slope).Normal;
		var (left, up) = (WorldRotation.Left, WorldRotation.Up);
		Span<float> depths = stackalloc float[_patches.Length];
		var front = -1;
		for ( var i = 0; i < _patches.Length; i++ )
		{
			var at = arm( _patches[i].Middle );
			depths[i] = level + slope.Dot( at ) - at.z;
			if ( depths[i] > -_patches[i].Height / 2 ) front = Math.Max( front, _patches[i].Section );
		}
		if ( front < 0 ) return 0;

		// Skimming, the water pushes the most where it first meets the bottom, and hardly at all at the stern.
		var (stern, bow) = (Sections[0].x - 10, front == 0 ? Sections[0].x + 10 : (Sections[front].x + Sections[front - 1].x) / 2);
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
			var meets = moving.Dot( outside );
			var wet = (depths[i] / patch.Height + 0.5f).Clamp( 0, 1 );
			var sweep = 0.5f * Water * patch.Area * patch.Slant * wet;
			var ahead = Sections[patch.Section].x;

			var push = upwards * (Lifting * gravity * patch.Area * depth);
			var pressure = meets > 0 ? Pressure * 2 * ((ahead - stern) / (bow - stern)).Clamp( 0, 1 ) : Suction;
			// One that never skims makes waves only as it rises and falls. Going along, the water only has to get out of its way.
			push -= outside * (sweep * pressure * (Skims ? (fast + Slowly) * meets : fast * meets * FormDrag + Slowly * moving.z * outside.z));
			push -= (moving - outside * meets) * (sweep * Rubbing * fast);
			Push( at, push );

			// What its sides and its sharp bow hold on to when it goes sideways.
			var hold = Keel ? 1 : 1 - ((middle - ahead) / InchesPerMeter / SlidingStern).Clamp( 0, 1 );
			var side = 0.5f * Water * SideResistance * Grip * hold * MathF.Min( depth, 0.6f ) * MathF.Sqrt( patch.Area );
			// Pushed from up there, it would also push back as the bottom swings out when it rolls, and rock it harder. One that never skims, which rolls
			// more easily, only feels it going sideways and turning.
			var sliding = Skims ? moving : velocity + (up * spin.Dot( up )).Cross( at );
			Push( at - up * at.Dot( up ) + up * LeanHeight, left * (-side * (fast + 0.3f) * sliding.Dot( left )) );
			lifted += patch.Area * depth * Lifting / Water;
		}
		return lifted;
	}

	/// <summary>
	/// The jets. They push by how much faster the water leaves than it came in. The driver turns them to steer, and drops a lid in front of them to send them
	/// ahead, which stops it within a few of its own lengths.
	/// </summary>
	void Drive( Func<Vector3, Vector3> arm, Controls controls, Rotation turned, float speed, float depth, float dt )
	{
		const float Still = 0.3f, Turning = 0.8f;
		var isStopping = controls.IsOn && controls.IsLocked && MathF.Abs( speed ) > Still;
		var isPulling = controls.IsOn && controls.IsPulling && !controls.IsLocked;
		// With only a steering key held, the lids are half down, so that the jets push to the side and no way else.
		var isTurning = TurnsWhereItIs && controls.IsOn && !isPulling && !isStopping && MathF.Abs( controls.Steering ) > 0.1f;
		Swing = controls.IsOn ? Deflection * controls.Steering : 0;
		_spool += ((isPulling || isStopping ? 1 : isTurning ? Turning : 0) - _spool) * MathF.Min( 1, dt / SpoolTime );
		IsAstern = isStopping ? speed > 0 : isPulling && controls.IsReversing;

		// They suck in air when the intake comes out of the water.
		var filled = (depth / InchesPerMeter / 0.1f).Clamp( 0, 1 );
		Rpm = controls.IsOn ? MathX.Lerp( IdleRpm, MaxRpm, _spool ) : 0;
		Thrust = _spool * filled;
		if ( _spool < 0.01f || filled <= 0 || Flow <= 0 || Nozzles.Count == 0 ) return;

		// One with more power than it needs is held to its top speed, as its engines would be at the speed they turn the most.
		var limit = MathF.Max( WaterSpeed > 0 ? WaterSpeed : controls.Limit, 1 ) * 0.44704f;
		var power = Horsepower * Watts * PumpShare * controls.Power * _spool * _spool * _spool * ((limit * 1.05f - MathF.Abs( speed )) / (limit * 0.05f)).Clamp( 0, 1 );
		var flow = Water * Flow * _spool;
		var jet = MathF.Sqrt( 2 * power / flow + Ram * MathF.Max( speed, 0 ) * MathF.Max( speed, 0 ) );
		var angle = (Deflection * controls.Steering).DegreeToRadian();
		var share = isTurning ? 0 : IsAstern ? -AsternShare : 1;
		var push = turned.Forward * (flow * filled * (jet * MathF.Cos( angle ) * share - speed)) + turned.Left * (flow * filled * jet * MathF.Sin( angle ) * (IsAstern ? AsternShare : 1));
		foreach ( var nozzle in Nozzles ) Push( arm( nozzle / InchesPerMeter ), push / Nozzles.Count );
	}

	/// <summary>
	/// The oars. A rower keeps up only so much power, which pushes the harder the slower the boat goes, up to what the blades can grip while it hardly
	/// moves. All of it comes in the part of each stroke that the blades are in the water. To turn, they row one harder than the other, or the other
	/// backwards to turn where they are. To stop, they hold both blades still in the water.
	/// </summary>
	void Row( Func<Vector3, Vector3> arm, Controls controls, Rotation turned, Vector3 velocity, Vector3 spin, float speed, float dt )
	{
		// Of what they put in, oars get only that much into the water, and less pushed the wrong way. Below that speed, in meters a second, the blades slip.
		const float Efficiency = 0.7f, Backing = 0.6f, Slipping = 0.8f;
		// What a blade held across the water takes, in newtons for meters a second and for that squared. They push on it as it slows, so it stops soon.
		const float Drag = 150, Square = 90;
		var isOn = controls.IsOn;
		var isStopping = isOn && controls.IsLocked;
		var ahead = isOn && controls.IsPulling && !isStopping ? controls.IsReversing ? -1 : 1 : 0;
		var steering = isOn && !isStopping ? controls.Steering : 0;
		Oars = new( (ahead + steering).Clamp( -1, 1 ), (ahead - steering).Clamp( -1, 1 ) );
		// Rowing ahead, they turn by holding the oar on the inside of the turn still in the water, as the other pulls on. A right turn is the right one.
		var inside = ahead > 0 ? MathF.Abs( steering ) : 0;
		Holding = isStopping ? Vector2.One : steering > 0 ? new( 0, inside ) : new( inside, 0 );
		IsAstern = ahead < 0;
		var isRowing = Oars.x != 0 || Oars.y != 0;
		Thrust = 0;

		// They finish the stroke that they are in before they stop, and start the next from there.
		var (before, isMoving) = (Stroke, isRowing || MathF.Abs( Stroke - Resting ) > 0.02f);
		if ( isMoving ) Stroke = (Stroke + dt * StrokeRate / 60) % 1;
		if ( !isRowing && before < Resting && Stroke >= Resting ) Stroke = Resting;
		Rpm = isMoving ? StrokeRate : 0;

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
			// Pushing the boat any faster than its top speed is more than they can.
			var limit = MathF.Max( controls.Limit, 0.5f ) * 0.44704f;
			var held = MathF.Sign( oar ) == MathF.Sign( speed ) ? ((limit * 1.05f - MathF.Abs( speed )) / (limit * 0.05f)).Clamp( 0, 1 ) : 1;
			var average = Efficiency * (oar < 0 ? Backing : 1) * RowingPower * controls.Power / 2 / MathF.Max( MathF.Abs( speed ), Slipping );
			// Over a stroke, this pulse is as much as that pushing all the time.
			var pulse = MathF.Sin( MathF.PI * Stroke / Catch ) * MathF.PI / (2 * Catch);
			Push( at, along * (oar * average * pulse * held) );
		}
	}

	internal Controls ReadControls()
	{
		if ( !Vehicle.IsValid() ) return new() { IsLocked = true };
		T Read<T>( object from, string name ) => from is not null && Game.TypeLibrary.GetPropertyValue( from, name ) is T value ? value : default;
		var engine = Read<object>( Vehicle, "Engine" );
		var isReversing = Read<bool>( Vehicle, "Reversing" );
		return new( Read<bool>( Vehicle, "IsEngineOn" ), Read<bool>( Vehicle, "ThrottleDown" ), isReversing, Read<bool>( Vehicle, "WheelsLocked" ),
			(Read<float>( Vehicle, "SteerAngle" ) / VehicleTracks.SteeringDegrees).Clamp( -1, 1 ), Read<float>( engine, "Horsepower" ) / MathF.Max( Horsepower, 0.01f ),
			Read<float>( engine, isReversing ? "MaxReverseSpeed" : "MaxSpeed" ) );
	}
}
