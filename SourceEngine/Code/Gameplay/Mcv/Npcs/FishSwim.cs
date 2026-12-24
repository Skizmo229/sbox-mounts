using System;
using Sandbox.Npcs;
using Sandbox.Npcs.Layers;

namespace Source1.Mcv;

/// <summary>
/// Moves a <see cref="Fish"/> and decides what it does. In water it swims a little way, rests and swims on. It turns away from walls and
/// the shore, stays under the surface, keeps near other fish and away from people, and flees from shots and from people who hurry past. On
/// land, physics moves the fish, and it thrashes more and more weakly until it runs out of breath. The speeds, the turning and the
/// distances are those of the game's own fish, which stays at one depth and rests for a shorter time.
/// </summary>
[Hide]
public sealed class FishSwim : MovementLayer, INpcPart
{
	// Seconds between two looks at where the fish is going, and between two searches for people near it.
	const float LookInterval = 0.1f, PeopleInterval = 0.25f;
	// In inches: how near people may come before the fish keeps away from them, and how near someone scares it who moves
	// faster than StepSpeed (inches a second).
	const float ShyDistance = 100, StepDistance = 75, StepSpeed = 100;
	// The fish keeps near others within ShoalDistance, and away from those within CrowdDistance. In inches.
	const float ShoalDistance = 100, CrowdDistance = 25;
	// How far ahead the fish looks for walls, when calm and when fleeing, and the radius of the sphere it looks with. In inches.
	const float CalmReach = 60, PanicReach = 100, Girth = 2.5f;
	// How much water the fish keeps above its back and below its belly, in inches.
	const float Headroom = 3, Footroom = 5;

	/// <summary>The directions to try if the way ahead is blocked, in degrees from it.</summary>
	static readonly float[] Turns = [30, -30, 60, -60, 95, -95, 135, -135, 180];

	Rigidbody _body;
	AnimalEars _ears;
	// Whether the fish is in water, and whether it rests between two swims.
	bool _wet, _resting;
	// The place it swims around, what it flees from, and what is left of the speed that it had when it came into the water.
	Vector3 _home, _danger, _drift;
	/// <summary>The nearest person within <see cref="ShyDistance"/>, or null.</summary>
	GameObject _near;
	// The direction it faces and the one it wants, the pitch, the height it wants, the direction it would like when calm, and the side it
	// turns to first. The angles are in degrees.
	float _yaw, _course, _pitch, _level, _whim, _side = 1;
	// The speed it has, the speed it wants, its speed when calm, and the seconds that it can still live on land.
	float _speed, _pace, _cruise, _breath;
	TimeSince _looked = 10, _watched = 10;
	// When the fright ends, when to change between resting and swimming, when to pick another direction and another side, and on land when
	// to hop next and how long the thrashing lasts.
	TimeUntil _calm, _nextMood, _nextWhim, _nextSide, _nextHop, _thrash;

	Fish Fish => Npc as Fish;
	/// <summary>From the middle of the fish to its back.</summary>
	Vector3 Back => Vector3.Up * Fish.Frame.Maxs.z;

	public override bool IsMoving => _speed > 2;
	// The fish decides by itself where it goes. Nobody can send it somewhere.
	public override void MoveTo( Vector3 target, float stopDistance = 10, float? speed = null, GameObject faceTarget = null ) { }
	public override void Stop() { }
	public override MovementStatus Status => MovementStatus.Idle;

	protected override void OnEnabled() => _body = GetComponent<Rigidbody>( true );

	protected override void OnStart()
	{
		_yaw = _course = _whim = WorldRotation.Yaw();
		_breath = Fish?.Breath ?? 0;
		if ( Npc?.Animation is { } animation ) animation.TurnsBody = false;
	}

	protected override void OnUpdate()
	{
		if ( !Networking.IsHost || Fish is not { Health: > 0 } fish || !_body.IsValid() || Time.Delta <= 0 ) return;
		// The base class plays the fleeing clip above WalkSpeed, so that is halfway between the two speeds.
		WalkSpeed = (fish.Speed + fish.PanicSpeed) * 0.5f;
		fish.Animation.IsGrounded = false;
		// Someone or something is carrying the fish.
		if ( fish.PhysicsCarrier.IsValid() )
		{
			_wet = false;
			Wriggle( fish, NpcConVars.Enabled );
			return;
		}
		if ( FishWater.Depth( Scene, WorldPosition ) is { } depth ) Swim( fish, depth );
		else Flop( fish );
	}

	/// <summary>Plays the tail beating at its fastest while the fish stays in place, or not at all.</summary>
	static void Wriggle( Fish fish, bool hard ) =>
		fish.Animation.SetMove( hard ? fish.WorldRotation.Forward * fish.PanicSpeed * 1.5f : default );

	/// <summary>Swims for one frame. "depth" is how far the fish is under the surface.</summary>
	void Swim( Fish fish, float depth )
	{
		// The fish has just come into the water, or has just spawned in it.
		if ( !_wet )
		{
			_wet = true;
			_drift = _body.MotionEnabled ? _body.Velocity : default;
			_body.MotionEnabled = false;
			_yaw = _course = _whim = WorldRotation.Yaw();
			_home = WorldPosition;
			_level = WorldPosition.z;
			// A fish that comes back from land swims off as fast as it can.
			if ( _breath < fish.Breath - 1 ) Frighten( WorldPosition - WorldRotation.Forward.WithZ( 0 ) * 32 );
			_breath = fish.Breath;
		}
		if ( !NpcConVars.Enabled )
		{
			_speed = 0;
			fish.Animation.SetMove( default );
			return;
		}

		_ears ??= new( this, StepDistance, Frighten );
		_ears.Range = fish.HearingRange;
		_ears.Listen();
		if ( _looked > LookInterval )
		{
			_looked = 0;
			Look( fish, depth );
		}

		// Speeds up, turns and climbs or dives toward what it wants.
		var delta = Time.Delta;
		_speed += (_pace - _speed) * Math.Min( delta * (_calm > 0 ? 6 : 2), 1 );
		var turn = (Math.Min( _speed / fish.PanicSpeed, 1.5f ) * 175 + 25) * delta;
		_yaw += Math.Clamp( MathX.DeltaDegrees( _yaw, _course ), -turn, turn );
		var climb = Math.Clamp( _level - WorldPosition.z, -8, 8 );
		_pitch = MathX.Approach( _pitch, _speed > 4 ? -climb * 2.5f : 0, 50 * delta );
		var facing = Rotation.From( _pitch, _yaw, 0 );

		var step = (facing.Forward * _speed + _drift + Vector3.Up * climb * 0.75f) * delta;
		_drift *= Math.Max( 1 - 3 * delta, 0 );
		// A fish that can't climb or dive any further can still go on at the same height.
		if ( Fits( fish, step ) ) WorldPosition += step;
		else if ( Fits( fish, step = step.WithZ( 0 ) ) )
		{
			WorldPosition += step;
			_level = WorldPosition.z;
		}
		else
		{
			_speed *= Math.Max( 1 - 8 * delta, 0 );
			_drift = default;
		}
		WorldRotation = Rotation.Slerp( WorldRotation, facing, Math.Min( delta * 10, 1 ) );
		fish.Animation.SetMove( facing.Forward * _speed );
	}

	/// <summary>
	/// Whether the fish can take a step: nothing solid is in the way, and its back stays under the water,
	/// unless the back is out of it already.
	/// </summary>
	bool Fits( Fish fish, Vector3 step )
	{
		var to = WorldPosition + step;
		if ( !FishWater.Contains( Scene, to )
			|| !FishWater.Contains( Scene, to + Back ) && FishWater.Contains( Scene, WorldPosition + Back ) ) return false;
		var hit = Feel( WorldPosition, to + step.Normal * fish.Frame.Maxs.x );
		return !hit.Hit || hit.StartedSolid;
	}

	/// <summary>Looks for something solid between two points. People don't count: they pass through the fish, as in the game.</summary>
	SceneTraceResult Feel( Vector3 from, Vector3 to ) => Scene.Trace.Sphere( Girth, from, to ).IgnoreGameObjectHierarchy( GameObject )
		.WithoutTags( "trigger", "water", "player", "npc", "ragdoll", SourceGameMount.LooseDebrisTag, "playerclip" ).Run();

	/// <summary>Decides where to go and how fast, ten times a second.</summary>
	void Look( Fish fish, float depth )
	{
		if ( _watched > PeopleInterval )
		{
			_watched = 0;
			Watch();
		}
		if ( _nextSide <= 0 )
		{
			_nextSide = Game.Random.Float( 10, 30 );
			_side = Game.Random.Int( 0, 1 ) == 0 ? 1 : -1;
		}
		if ( _nextWhim <= 0 )
		{
			_nextWhim = Game.Random.Float( 3, 9 );
			_whim = _yaw + Game.Random.Float( -110, 110 );
		}
		if ( _nextMood <= 0 )
		{
			_resting = !_resting;
			_nextMood = _resting ? Game.Random.Float( 2, 8 ) : Game.Random.Float( 5, 15 );
			_cruise = _resting ? 0 : fish.Speed * Game.Random.Float( 0.6f, 1.2f );
			if ( !_resting ) _level = WorldPosition.z + Game.Random.Float( -40, 40 );
		}
		var panic = _calm > 0;
		_pace = panic ? fish.PanicSpeed * Math.Clamp( _calm / 2 + 0.4f, 0.5f, 1 )
			: _near.IsValid() ? fish.Speed * 1.2f
			: _cruise;

		KeepLevel( fish, depth );
		var wish = Wish( fish, panic );
		_course = wish.LengthSquared > 0.0001f
			? Steer( MathF.Atan2( wish.y, wish.x ).RadianToDegree(), panic ? PanicReach : CalmReach )
			: _yaw;
		// The fish slows down for a wall that it still faces.
		_pace *= Math.Clamp( Open( _yaw, 30 ) / 30, 0.3f, 1 );
	}

	/// <summary>Keeps the height that the fish wants between the bottom and the surface.</summary>
	void KeepLevel( Fish fish, float depth )
	{
		var highest = WorldPosition.z + Math.Min( depth, 512 ) - fish.Frame.Maxs.z - Headroom;
		var bottom = Feel( WorldPosition, WorldPosition + Vector3.Down * 64 );
		var lowest = bottom.Hit
			? (bottom.StartedSolid ? WorldPosition.z : bottom.EndPosition.z - Girth) - fish.Frame.Mins.z + Footroom
			: WorldPosition.z - 64;
		// In water too shallow for the room above and below, the fish keeps to the middle.
		_level = lowest > highest ? (lowest + highest) * 0.5f : Math.Clamp( _level, lowest, highest );
	}

	/// <summary>The direction that the fish would go in if nothing were in the way.</summary>
	Vector3 Wish( Fish fish, bool panic )
	{
		var wish = Rotation.FromYaw( _yaw ).Forward * 0.6f;
		if ( panic ) wish += Away( _danger ) * 2;
		else wish += Rotation.FromYaw( _whim ).Forward;
		if ( _near.IsValid() ) wish += Away( _near.WorldPosition ) * 2;

		// The farther the fish has strayed, the harder it is drawn back.
		var home = (_home - WorldPosition).WithZ( 0 );
		var strayed = home.Length / Math.Max( fish.Roam, 1 );
		if ( strayed > 0.5f ) wish += home.Normal * strayed * strayed * 1.5f;

		// Other fish draw it a little, more so the nearer they are, but not in a panic. Those that are too close push it away.
		foreach ( var other in Scene.GetAllComponents<Fish>() )
		{
			if ( other == fish || other.Health <= 0 ) continue;
			var apart = other.WorldPosition.Distance( WorldPosition );
			if ( apart > ShoalDistance ) continue;
			wish -= Away( other.WorldPosition ) * (apart < CrowdDistance ? -1.2f : panic ? 0 : 0.4f * (1 - apart / ShoalDistance));
		}
		return wish;
	}

	/// <summary>The level direction away from a place, one inch long.</summary>
	Vector3 Away( Vector3 from ) => (WorldPosition - from).WithZ( 0 ).Normal;

	/// <summary>The direction with the most open water that is closest to the one the fish wants. In degrees, as "wanted" is.</summary>
	float Steer( float wanted, float reach )
	{
		var open = Open( wanted, reach );
		if ( open >= reach ) return wanted;
		var (best, score) = (wanted, open / reach);
		foreach ( var turn in Turns )
		{
			var way = wanted + turn * _side;
			// A small detour is better than turning right around.
			var worth = Open( way, reach ) / reach - MathF.Abs( turn ) / 450 - MathF.Abs( MathX.DeltaDegrees( _yaw, way ) ) / 700;
			if ( worth > score ) (best, score) = (way, worth);
		}
		return best;
	}

	/// <summary>How far the water goes on in a direction without a wall or a shore, in inches, up to "reach".</summary>
	float Open( float yaw, float reach )
	{
		var way = Rotation.FromYaw( yaw ).Forward;
		var hit = Feel( WorldPosition, WorldPosition + way * reach );
		var clear = !hit.Hit || hit.StartedSolid ? reach : hit.Distance;
		// The shore doesn't need to have a wall, so this also looks for the end of the water at three points on the way.
		for ( var i = 1; i <= 3; i++ )
			if ( !FishWater.Contains( Scene, WorldPosition + way * (clear * i / 3) ) ) return clear * (i - 1) / 3;
		return clear;
	}

	/// <summary>
	/// Looks for the nearest person around the fish. Someone who hurries past close by scares it. From others it only moves away.
	/// </summary>
	void Watch()
	{
		_near = Scene.FindInPhysics( new Sphere( WorldPosition, ShyDistance ) )
			.Select( Characters.Of )
			.Where( who => who.IsValid() && who.GetComponent<Fish>() is null && Npcs.HealthOf( who ) is { Health: > 0 } )
			.OrderBy( who => who.WorldPosition.DistanceSquared( WorldPosition ) ).FirstOrDefault();
		if ( !_near.IsValid() || BaseNpc.GetVelocity( _near ).Length < StepSpeed ) return;
		var body = _near.GetBounds();
		if ( body.ClosestPoint( WorldPosition ).Distance( WorldPosition ) < StepDistance ) Frighten( _near.WorldPosition );
	}

	/// <summary>Makes the fish flee from a shot, or from someone who hurries past.</summary>
	void Frighten( Vector3 from )
	{
		_danger = from;
		// The fright of a fish that is already fleeing isn't started anew by every shot of a burst, only when it is nearly over.
		if ( _calm < 3 ) _calm = Game.Random.Float( 5, 15 );
	}

	void INpcPart.OnNpcHurt( Component.IDamageable.DamageEvent damage ) =>
		Frighten( damage.Instigator.IsValid() ? damage.Instigator.WorldPosition : damage.DamageInfo.Origin );

	/// <summary>
	/// On land: leaves the fish to physics and makes it hop now and then, ever more weakly until its breath runs out and it dies.
	/// </summary>
	void Flop( Fish fish )
	{
		if ( _wet || !_body.MotionEnabled )
		{
			_wet = false;
			_body.MotionEnabled = true;
			_body.Gravity = true;
			_nextHop = Game.Random.Float( 0.1f, 0.4f );
		}
		if ( !NpcConVars.Enabled )
		{
			Wriggle( fish, false );
			return;
		}
		_breath -= Time.Delta;
		if ( _breath <= 0 )
		{
			fish.Health = 0;
			return;
		}
		var vigor = Math.Clamp( _breath / Math.Max( fish.Breath, 1 ), 0, 1 );
		if ( _nextHop <= 0 && _body.Velocity.Length < 30 )
		{
			_nextHop = Game.Random.Float( 0.35f, 1.1f ) / (0.25f + vigor);
			_thrash = Game.Random.Float( 0.3f, 0.8f );
			var strength = 0.35f + 0.65f * vigor;
			var side = Rotation.FromYaw( Game.Random.Float( 0, 360 ) ).Forward;
			_body.Velocity += (Vector3.Up * Game.Random.Float( 120, 210 ) + side * Game.Random.Float( 15, 70 )) * strength;
			var spin = WorldRotation.Forward * Game.Random.Float( -9, 9 ) + Vector3.Up * Game.Random.Float( -5, 5 );
			_body.AngularVelocity += spin * strength;
		}
		Wriggle( fish, _thrash > 0 );
	}

	protected override void OnDestroy() => _ears?.Close();
}
