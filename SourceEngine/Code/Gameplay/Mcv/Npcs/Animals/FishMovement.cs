using System;
using Sandbox.Npcs;
using Sandbox.Npcs.Layers;

namespace Source1.Mcv;

/// <summary>
/// Moves a <see cref="Fish"/> and decides what it does, on the host. In water it swims and rests by turns, avoids walls, the shore and
/// people, keeps near other fish, and flees from shots and from people who hurry past. On land it is a physics body that thrashes ever
/// more weakly until it dies. Speeds, turn rates and distances are those of the game's CFish, which stays at one depth and rests for a
/// shorter time.
/// </summary>
[Hide]
public sealed partial class FishMovement : MovementLayer, INpcPart
{
	const float SteerInterval = 0.1f;
	const float PeopleScanInterval = 0.25f;

	// Distances are in inches and speeds in inches per second.

	/// <summary>The fish keeps this far away from people.</summary>
	const float ShyDistance = 100;
	/// <summary>Someone this near who moves faster than <see cref="StartleSpeed"/> makes it flee, and so does a bullet that hits this near.</summary>
	const float StartleDistance = 75;
	const float StartleSpeed = 100;
	/// <summary>Other fish within this distance draw it.</summary>
	const float ShoalDistance = 100;
	/// <summary>Other fish within this distance push it away.</summary>
	const float CrowdDistance = 25;
	const float CalmLookAhead = 60;
	const float PanicLookAhead = 100;
	/// <summary>Radius of the sphere that looks for obstacles.</summary>
	const float ProbeRadius = 2.5f;
	/// <summary>Water kept above the back.</summary>
	const float SurfaceClearance = 3;
	/// <summary>Water kept below the belly.</summary>
	const float BottomClearance = 5;

	/// <summary>Directions to try if the way ahead is blocked, in degrees from it.</summary>
	static readonly float[] DetourAngles = [30, -30, 60, -60, 95, -95, 135, -135, 180];

	Rigidbody _body;
	GunfireListener _gunfireListener;
	bool _isInWater;
	bool _isResting;
	Vector3 _home;
	Vector3 _dangerPosition;
	/// <summary>What is left of the velocity that it came into the water with.</summary>
	Vector3 _entryVelocity;
	/// <summary>The nearest person within <see cref="ShyDistance"/>, or null.</summary>
	GameObject _nearestPerson;

	// Angles are in degrees.
	float _yaw;
	float _targetYaw;
	float _pitch;
	float _targetHeight;
	/// <summary>Where a calm fish would like to go.</summary>
	float _wanderYaw;
	/// <summary>1 or -1: the side that it turns to first in front of an obstacle.</summary>
	float _preferredSide = 1;
	float _speed;
	float _targetSpeed;
	/// <summary>Speed while nothing disturbs it. 0 while it rests.</summary>
	float _calmSpeed;
	/// <summary>Seconds that it can still live on land.</summary>
	float _breathLeft;
	TimeSince _sinceSteer = 10;
	TimeSince _sincePeopleScan = 10;
	TimeUntil _fearEnds;
	TimeUntil _nextRestChange;
	TimeUntil _nextWanderYaw;
	TimeUntil _nextSideChange;
	TimeUntil _nextHop;
	TimeUntil _thrashEnds;

	Fish Fish => Npc as Fish;
	/// <summary>From the middle of the fish to its back.</summary>
	Vector3 BackOffset => Vector3.Up * Fish.BodyBounds.Maxs.z;

	public override bool IsMoving => _speed > 2;
	// Nobody can send the fish anywhere.
	public override void MoveTo( Vector3 target, float stopDistance = 10, float? speed = null, GameObject faceTarget = null ) { }
	public override void Stop() { }
	public override MovementStatus Status => MovementStatus.Idle;

	protected override void OnEnabled() => _body = GetComponent<Rigidbody>( true );

	protected override void OnStart()
	{
		_yaw = _targetYaw = _wanderYaw = WorldRotation.Yaw();
		_breathLeft = Fish?.LandSurvivalTime ?? 0;
		if ( Npc?.Animation is { } animation ) animation.TurnsBody = false;
	}

	protected override void OnUpdate()
	{
		if ( !Networking.IsHost || Fish is not { Health: > 0 } fish || !_body.IsValid() || Time.Delta <= 0 ) return;
		// CreatureNpc plays the fleeing clip above WalkSpeed.
		WalkSpeed = (fish.SwimSpeed + fish.PanicSpeed) * 0.5f;
		fish.Animation.IsGrounded = false;
		if ( fish.PhysicsCarrier.IsValid() )
		{
			_isInWater = false;
			AnimateThrashing( fish, NpcConVars.Enabled );
			return;
		}
		if ( WaterQuery.GetDepth( Scene, WorldPosition ) is { } depth ) Swim( fish, depth );
		else Flop( fish );
	}

	void INpcPart.OnNpcHurt( Component.IDamageable.DamageEvent damage ) =>
		Frighten( damage.Instigator.IsValid() ? damage.Instigator.WorldPosition : damage.DamageInfo.Origin );

	protected override void OnDestroy() => _gunfireListener?.UnsubscribeAll();

	void Frighten( Vector3 danger )
	{
		_dangerPosition = danger;
		// Not every shot of a burst starts the fright anew, only one that comes when it is nearly over.
		if ( _fearEnds < 3 ) _fearEnds = Game.Random.Float( 5, 15 );
	}

	/// <summary>Beats the tail at its fastest while the fish stays in place, or keeps it still.</summary>
	static void AnimateThrashing( Fish fish, bool isThrashing ) =>
		fish.Animation.SetMove( isThrashing ? fish.WorldRotation.Forward * fish.PanicSpeed * 1.5f : default );

	/// <summary>Swims for one frame.</summary>
	/// <param name="depth">How far the fish's middle is below the surface, in inches.</param>
	void Swim( Fish fish, float depth )
	{
		if ( !_isInWater ) EnterWater( fish );
		if ( !NpcConVars.Enabled )
		{
			_speed = 0;
			fish.Animation.SetMove( default );
			return;
		}

		_gunfireListener ??= new( this, StartleDistance, Frighten );
		_gunfireListener.HearingRange = fish.HearingRange;
		_gunfireListener.SubscribeToNewWeapons();
		if ( _sinceSteer > SteerInterval )
		{
			_sinceSteer = 0;
			ChooseCourse( fish, depth );
		}

		Move( fish );
	}

	/// <summary>Runs when the fish comes into the water or spawns in it.</summary>
	void EnterWater( Fish fish )
	{
		_isInWater = true;
		_entryVelocity = _body.MotionEnabled ? _body.Velocity : default;
		_body.MotionEnabled = false;
		_yaw = _targetYaw = _wanderYaw = WorldRotation.Yaw();
		_home = WorldPosition;
		_targetHeight = WorldPosition.z;
		// A fish that was on land swims off as fast as it can.
		if ( _breathLeft < fish.LandSurvivalTime - 1 ) Frighten( WorldPosition - WorldRotation.Forward.WithZ( 0 ) * 32 );
		_breathLeft = fish.LandSurvivalTime;
	}

	/// <summary>Turns and speeds up toward the chosen course, and takes a step.</summary>
	void Move( Fish fish )
	{
		var delta = Time.Delta;
		_speed += (_targetSpeed - _speed) * Math.Min( delta * (_fearEnds > 0 ? 6 : 2), 1 );
		var turn = (Math.Min( _speed / fish.PanicSpeed, 1.5f ) * 175 + 25) * delta;
		_yaw += Math.Clamp( MathX.DeltaDegrees( _yaw, _targetYaw ), -turn, turn );
		var climb = Math.Clamp( _targetHeight - WorldPosition.z, -8, 8 );
		_pitch = MathX.Approach( _pitch, _speed > 4 ? -climb * 2.5f : 0, 50 * delta );
		var facing = Rotation.From( _pitch, _yaw, 0 );

		var step = (facing.Forward * _speed + _entryVelocity + Vector3.Up * climb * 0.75f) * delta;
		_entryVelocity *= Math.Max( 1 - 3 * delta, 0 );
		// If it can't climb or dive any further, it goes on at the same height.
		if ( CanMoveBy( fish, step ) ) WorldPosition += step;
		else if ( CanMoveBy( fish, step = step.WithZ( 0 ) ) )
		{
			WorldPosition += step;
			_targetHeight = WorldPosition.z;
		}
		else
		{
			_speed *= Math.Max( 1 - 8 * delta, 0 );
			_entryVelocity = default;
		}
		WorldRotation = Rotation.Slerp( WorldRotation, facing, Math.Min( delta * 10, 1 ) );
		fish.Animation.SetMove( facing.Forward * _speed );
	}

	/// <summary>
	/// Whether nothing solid is in the way of a step, and the back stays under water, unless it is out of it already.
	/// </summary>
	bool CanMoveBy( Fish fish, Vector3 step )
	{
		var destination = WorldPosition + step;
		if ( !WaterQuery.IsInWater( Scene, destination ) ) return false;
		if ( !WaterQuery.IsInWater( Scene, destination + BackOffset ) && WaterQuery.IsInWater( Scene, WorldPosition + BackOffset ) )
			return false;
		var hit = TraceObstacle( WorldPosition, destination + step.Normal * fish.BodyBounds.Maxs.x );
		return !hit.Hit || hit.StartedSolid;
	}

	/// <summary>People don't count as obstacles: they pass through the fish, as in the game.</summary>
	SceneTraceResult TraceObstacle( Vector3 from, Vector3 to ) => Scene.Trace.Sphere( ProbeRadius, from, to )
		.IgnoreGameObjectHierarchy( GameObject )
		.WithoutTags( "trigger", "water", "player", "npc", "ragdoll", SourceGameMount.WorldCollisionOnlyTag, "playerclip" ).Run();

	/// <summary>On land: leaves the fish to physics, and makes it hop ever more weakly until its breath runs out and it dies.</summary>
	void Flop( Fish fish )
	{
		if ( _isInWater || !_body.MotionEnabled )
		{
			_isInWater = false;
			_body.MotionEnabled = true;
			_body.Gravity = true;
			_nextHop = Game.Random.Float( 0.1f, 0.4f );
		}
		if ( !NpcConVars.Enabled )
		{
			AnimateThrashing( fish, false );
			return;
		}
		_breathLeft -= Time.Delta;
		if ( _breathLeft <= 0 )
		{
			fish.Health = 0;
			return;
		}
		var vigor = Math.Clamp( _breathLeft / Math.Max( fish.LandSurvivalTime, 1 ), 0, 1 );
		if ( _nextHop <= 0 && _body.Velocity.Length < 30 )
		{
			_nextHop = Game.Random.Float( 0.35f, 1.1f ) / (0.25f + vigor);
			_thrashEnds = Game.Random.Float( 0.3f, 0.8f );
			var strength = 0.35f + 0.65f * vigor;
			var side = Rotation.FromYaw( Game.Random.Float( 0, 360 ) ).Forward;
			_body.Velocity += (Vector3.Up * Game.Random.Float( 120, 210 ) + side * Game.Random.Float( 15, 70 )) * strength;
			var spin = WorldRotation.Forward * Game.Random.Float( -9, 9 ) + Vector3.Up * Game.Random.Float( -5, 5 );
			_body.AngularVelocity += spin * strength;
		}
		AnimateThrashing( fish, _thrashEnds > 0 );
	}
}
