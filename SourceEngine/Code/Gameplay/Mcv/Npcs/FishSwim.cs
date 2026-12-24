using System;
using Sandbox.Npcs;
using Sandbox.Npcs.Layers;

namespace Source1.Mcv;

/// <summary>
/// Swims a <see cref="Fish"/> about and thinks for it. It goes a little way, rests, and goes on, turning where a wall or the shore comes up,
/// keeping under the surface, near others of its kind and out of people's way. Shots and hurrying feet send it darting off. On land it's in the hands of
/// physics, thrashing ever more weakly until it runs out of breath. The speeds, the turning and the distances are those of the
/// game's own fish; it keeps to one depth there, and rests longer.
/// </summary>
[Hide]
public sealed class FishSwim : MovementLayer, INpcPart
{
	// How often it looks where it's going, and for people.
	const float LookInterval = 0.1f, PeopleInterval = 0.25f;
	// How near people may come, and how near someone in a hurry frightens it.
	const float ShyDistance = 100, StepDistance = 75, StepSpeed = 100;
	// Within the first it's drawn to other fish, and within the second it keeps off them.
	const float ShoalDistance = 100, CrowdDistance = 25;
	// How far ahead it feels for walls, at ease and in a fright, and how thick it is.
	const float CalmReach = 60, PanicReach = 100, Girth = 2.5f;
	// How much water it likes over its back and under its belly.
	const float Headroom = 3, Footroom = 5;

	static readonly float[] Turns = [30, -30, 60, -60, 95, -95, 135, -135, 180];

	Rigidbody _body;
	AnimalEars _ears;
	bool _wet, _resting;
	Vector3 _home, _danger, _drift;
	GameObject _near;
	// Where it's heading and where it wants to, how steeply it climbs or dives, and how deep it wants to be.
	float _yaw, _course, _pitch, _level, _whim, _side = 1;
	float _speed, _pace, _cruise, _breath;
	TimeSince _looked = 10, _watched = 10;
	TimeUntil _calm, _nextMood, _nextWhim, _nextSide, _nextHop, _thrash;

	Fish Fish => Npc as Fish;
	Vector3 Back => Vector3.Up * Fish.Frame.Maxs.z;

	public override bool IsMoving => _speed > 2;
	// It goes where it likes. Nobody gives it places to go to.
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
		// The clip it flees with starts between its two speeds.
		WalkSpeed = (fish.Speed + fish.PanicSpeed) * 0.5f;
		fish.Animation.IsGrounded = false;
		if ( fish.PhysicsCarrier.IsValid() )
		{
			_wet = false;
			Wriggle( fish, NpcConVars.Enabled );
			return;
		}
		if ( FishWater.Depth( Scene, WorldPosition ) is { } depth ) Swim( fish, depth );
		else Flop( fish );
	}

	/// <summary>Beats its tail as hard as it can without getting anywhere.</summary>
	static void Wriggle( Fish fish, bool hard ) => fish.Animation.SetMove( hard ? fish.WorldRotation.Forward * fish.PanicSpeed * 1.5f : default );

	void Swim( Fish fish, float depth )
	{
		if ( !_wet )
		{
			_wet = true;
			_drift = _body.MotionEnabled ? _body.Velocity : default;
			_body.MotionEnabled = false;
			_yaw = _course = _whim = WorldRotation.Yaw();
			_home = WorldPosition;
			_level = WorldPosition.z;
			// Back from the land, it makes off as fast as it can.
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

		var delta = Time.Delta;
		_speed += (_pace - _speed) * Math.Min( delta * (_calm > 0 ? 6 : 2), 1 );
		var turn = (Math.Min( _speed / fish.PanicSpeed, 1.5f ) * 175 + 25) * delta;
		_yaw += Math.Clamp( MathX.DeltaDegrees( _yaw, _course ), -turn, turn );
		var climb = Math.Clamp( _level - WorldPosition.z, -8, 8 );
		_pitch = MathX.Approach( _pitch, _speed > 4 ? -climb * 2.5f : 0, 50 * delta );
		var facing = Rotation.From( _pitch, _yaw, 0 );

		var step = (facing.Forward * _speed + _drift + Vector3.Up * climb * 0.75f) * delta;
		_drift *= Math.Max( 1 - 3 * delta, 0 );
		// Where it can't climb or dive any further it can still go on level.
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

	/// <summary>Whether it can go there: nothing solid is in the way, and its back stays under the water, unless it's out already.</summary>
	bool Fits( Fish fish, Vector3 step )
	{
		var to = WorldPosition + step;
		if ( !FishWater.Contains( Scene, to ) || !FishWater.Contains( Scene, to + Back ) && FishWater.Contains( Scene, WorldPosition + Back ) ) return false;
		var hit = Feel( WorldPosition, to + step.Normal * fish.Frame.Maxs.x );
		return !hit.Hit || hit.StartedSolid;
	}

	/// <summary>People are nothing to bump into: they pass through it, as they do in the game.</summary>
	SceneTraceResult Feel( Vector3 from, Vector3 to ) => Scene.Trace.Sphere( Girth, from, to ).IgnoreGameObjectHierarchy( GameObject )
		.WithoutTags( "trigger", "water", "player", "npc", "ragdoll", SourceGameMount.LooseDebrisTag, "playerclip" ).Run();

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
		_pace = panic ? fish.PanicSpeed * Math.Clamp( _calm / 2 + 0.4f, 0.5f, 1 ) : _near.IsValid() ? fish.Speed * 1.2f : _cruise;

		KeepLevel( fish, depth );
		var wish = Wish( fish, panic );
		_course = wish.LengthSquared > 0.0001f ? Steer( MathF.Atan2( wish.y, wish.x ).RadianToDegree(), panic ? PanicReach : CalmReach ) : _yaw;
		// It slows down for a wall it's still facing.
		_pace *= Math.Clamp( Open( _yaw, 30 ) / 30, 0.3f, 1 );
	}

	/// <summary>Keeps the depth it wants between the bottom and the surface.</summary>
	void KeepLevel( Fish fish, float depth )
	{
		var highest = WorldPosition.z + Math.Min( depth, 512 ) - fish.Frame.Maxs.z - Headroom;
		var bottom = Feel( WorldPosition, WorldPosition + Vector3.Down * 64 );
		var lowest = bottom.Hit ? (bottom.StartedSolid ? WorldPosition.z : bottom.EndPosition.z - Girth) - fish.Frame.Mins.z + Footroom : WorldPosition.z - 64;
		// In water too shallow for both it keeps to the middle.
		_level = lowest > highest ? (lowest + highest) * 0.5f : Math.Clamp( _level, lowest, highest );
	}

	/// <summary>Which way it would go if nothing were in the way.</summary>
	Vector3 Wish( Fish fish, bool panic )
	{
		var wish = Rotation.FromYaw( _yaw ).Forward * 0.6f;
		if ( panic ) wish += Away( _danger ) * 2;
		else wish += Rotation.FromYaw( _whim ).Forward;
		if ( _near.IsValid() ) wish += Away( _near.WorldPosition ) * 2;

		var home = (_home - WorldPosition).WithZ( 0 );
		var strayed = home.Length / Math.Max( fish.Roam, 1 );
		if ( strayed > 0.5f ) wish += home.Normal * strayed * strayed * 1.5f;

		foreach ( var other in Scene.GetAllComponents<Fish>() )
		{
			if ( other == fish || other.Health <= 0 ) continue;
			var apart = other.WorldPosition.Distance( WorldPosition );
			if ( apart > ShoalDistance ) continue;
			wish -= Away( other.WorldPosition ) * (apart < CrowdDistance ? -1.2f : panic ? 0 : 0.4f * (1 - apart / ShoalDistance));
		}
		return wish;
	}

	Vector3 Away( Vector3 from ) => (WorldPosition - from).WithZ( 0 ).Normal;

	/// <summary>The way nearest to the one it wants that leads somewhere.</summary>
	float Steer( float wanted, float reach )
	{
		var open = Open( wanted, reach );
		if ( open >= reach ) return wanted;
		var (best, score) = (wanted, open / reach);
		foreach ( var turn in Turns )
		{
			var way = wanted + turn * _side;
			// It would rather go a little out of its way than turn right round.
			var worth = Open( way, reach ) / reach - MathF.Abs( turn ) / 450 - MathF.Abs( MathX.DeltaDegrees( _yaw, way ) ) / 700;
			if ( worth > score ) (best, score) = (way, worth);
		}
		return best;
	}

	/// <summary>How far there is open water in a direction.</summary>
	float Open( float yaw, float reach )
	{
		var way = Rotation.FromYaw( yaw ).Forward;
		var hit = Feel( WorldPosition, WorldPosition + way * reach );
		var clear = !hit.Hit || hit.StartedSolid ? reach : hit.Distance;
		// The shore needn't have a wall.
		for ( var i = 1; i <= 3; i++ )
			if ( !FishWater.Contains( Scene, WorldPosition + way * (clear * i / 3) ) ) return clear * (i - 1) / 3;
		return clear;
	}

	/// <summary>Looks for people near it. One who hurries by frightens it; from others it just moves off.</summary>
	void Watch()
	{
		_near = Scene.FindInPhysics( new Sphere( WorldPosition, ShyDistance ) )
			.Select( thing => thing.GetComponentInParent<PlayerController>()?.GameObject ?? thing.GetComponentInParent<BaseNpc>()?.GameObject )
			.Where( who => who.IsValid() && who.GetComponent<Fish>() is null && Npcs.HealthOf( who ) is { Health: > 0 } )
			.OrderBy( who => who.WorldPosition.DistanceSquared( WorldPosition ) ).FirstOrDefault();
		if ( !_near.IsValid() || BaseNpc.GetVelocity( _near ).Length < StepSpeed ) return;
		var body = _near.GetBounds();
		if ( body.ClosestPoint( WorldPosition ).Distance( WorldPosition ) < StepDistance ) Frighten( _near.WorldPosition );
	}

	/// <summary>Something to dart away from: a shot, or someone in a hurry.</summary>
	void Frighten( Vector3 from )
	{
		_danger = from;
		// One already in a fright stays in it, but isn't started afresh by every shot of a burst.
		if ( _calm < 3 ) _calm = Game.Random.Float( 5, 15 );
	}

	void INpcPart.OnNpcHurt( Component.IDamageable.DamageEvent damage ) => Frighten( damage.Instigator.IsValid() ? damage.Instigator.WorldPosition : damage.DamageInfo.Origin );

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
		var vigour = Math.Clamp( _breath / Math.Max( fish.Breath, 1 ), 0, 1 );
		if ( _nextHop <= 0 && _body.Velocity.Length < 30 )
		{
			_nextHop = Game.Random.Float( 0.35f, 1.1f ) / (0.25f + vigour);
			_thrash = Game.Random.Float( 0.3f, 0.8f );
			var strength = 0.35f + 0.65f * vigour;
			var side = Rotation.FromYaw( Game.Random.Float( 0, 360 ) ).Forward;
			_body.Velocity += (Vector3.Up * Game.Random.Float( 120, 210 ) + side * Game.Random.Float( 15, 70 )) * strength;
			_body.AngularVelocity += (WorldRotation.Forward * Game.Random.Float( -9, 9 ) + Vector3.Up * Game.Random.Float( -5, 5 )) * strength;
		}
		Wriggle( fish, _thrash > 0 );
	}

	protected override void OnDestroy() => _ears?.Close();
}
