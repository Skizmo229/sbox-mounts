using System;

namespace Source1.Mcv;

/// <summary>
/// A missile with command guidance, such as the S-125. It flies along the line from the gunner's eyes to what they look at, for as long as
/// they are there, and turns no harder than its limit. A fast target near that line is intercepted instead: the missile flies to where the
/// target is going to be.
/// </summary>
[Hide]
public sealed class GuidedMissile : ExplosiveRound
{
	/// <summary>Speed at which the missile leaves its rail, in inches per second.</summary>
	internal const float LaunchSpeed = 25 * Units.InchesPerMeter;
	/// <summary>Seconds of flight before guidance starts.</summary>
	const float UnguidedTime = 0.4f;
	/// <summary>Sideways acceleration in inches per second squared.</summary>
	const float MaxTurnAcceleration = 250 * Units.InchesPerMeter;
	/// <summary>The missile explodes as it passes its target within this distance, in inches.</summary>
	const float ProximityFuseRadius = 10 * Units.InchesPerMeter;
	/// <summary>Speed from which a target is intercepted, in inches per second.</summary>
	const float MinInterceptSpeed = 30 * Units.InchesPerMeter;
	/// <summary>How near to the gunner's line such a target has to be, in inches.</summary>
	const float TrackingBeamRadius = 3 * Units.InchesPerMeter;
	/// <summary>How far away it can be, in inches. The launcher's radar sees farther than its gunner.</summary>
	const float TrackingRange = 2500 * Units.InchesPerMeter;

	/// <summary>What the gunner aims, for the line that they look along.</summary>
	internal VehicleTurret Launcher { get; set; }
	/// <summary>Gain of speed while the missile burns, in inches per second squared.</summary>
	internal float Acceleration { get; set; }
	/// <summary>Seconds.</summary>
	internal float BurnTime { get; set; }

	/// <summary>Seconds until a missile that has hit nothing destroys itself.</summary>
	protected override float Lifetime => 20;
	/// <summary>Inches.</summary>
	protected override float TraceRadius => 8;
	/// <summary>Set when the missile explodes by itself, as it could still collide and explode again in the rest of that step.</summary>
	bool _hasDetonated;
	protected override bool CanCollide => !_hasDetonated;

	protected override void Steer()
	{
		var speed = Velocity.Length;
		if ( speed < 1 ) return;
		var direction = Velocity / speed;
		if ( Age < BurnTime ) speed = MathF.Min( speed + Acceleration * Time.Delta, MaxAxisSpeed );
		if ( Age > UnguidedTime && Launcher.IsValid() && Launcher.SightLine is { } line )
		{
			if ( FindFastTarget( line.From, line.To ) is { } target )
			{
				Intercept( target, direction, speed );
				return;
			}
			if ( !FollowLine( line.From, line.To, speed, ref direction ) ) return;
		}
		Velocity = direction * speed;
	}

	/// <summary>Turns the missile toward the gunner's line, or explodes as it gets past what they look at.</summary>
	/// <param name="from">The gunner's eyes.</param>
	/// <param name="to">What they look at.</param>
	/// <returns>Whether the missile still flies.</returns>
	bool FollowLine( Vector3 from, Vector3 to, float speed, ref Vector3 direction )
	{
		var length = from.Distance( to );
		var lineDirection = (to - from) / MathF.Max( length, 1 );
		var distanceAlongLine = (WorldPosition - from).Dot( lineDirection );
		// A gunner who looks at the sky gives the line no end.
		if ( length > VehicleTurret.MaxAimDistance * 0.95f ) length = float.MaxValue;
		if ( distanceAlongLine >= length ) return true;

		var nextPosition = WorldPosition + direction * (speed * Time.Delta);
		// The nearest that the missile gets to the target in this step.
		var closestPoint = WorldPosition + direction * (to - WorldPosition).Dot( direction ).Clamp( 0, speed * Time.Delta );
		if ( (nextPosition - from).Dot( lineDirection ) >= length && closestPoint.Distance( to ) < ProximityFuseRadius )
		{
			var hit = Scene.Trace.Ray( closestPoint, to + (to - closestPoint).Normal * 40 )
				.IgnoreGameObjectHierarchy( GameObject ).IgnoreGameObjectHierarchy( LaunchIgnoreRoot )
				.WithoutTags( TraceTags.NonTarget ).Run();
			DetonateBeside( closestPoint, hit.GameObject, hit.EndPosition, closestPoint.Distance( to ) );
			return false;
		}
		// Aim at a point half a second ahead on the line. Aiming at the nearest one would make the missile swing from side to side.
		var aimPoint = from + lineDirection * MathF.Min( distanceAlongLine + (speed * 0.5f).Clamp( 500, 4000 ), length );
		direction = TurnToward( direction, (aimPoint - WorldPosition).Normal, speed );
		return true;
	}

	/// <summary>Explodes beside a target, and damages the target itself as well.</summary>
	/// <param name="point">Where the target is damaged.</param>
	void DetonateBeside( Vector3 position, GameObject target, Vector3 point, float missDistance )
	{
		Velocity = Vector3.Zero;
		WorldPosition = position;
		_hasDetonated = true;
		Detonate();
		DamageForeignVehicle( target, point, 1 - 0.5f * missDistance / ProximityFuseRadius );
	}

	/// <summary>The direction after one step of turning toward the wanted one, within the turn limit.</summary>
	static Vector3 TurnToward( Vector3 direction, Vector3 wanted, float speed )
	{
		var angle = MathF.Acos( direction.Dot( wanted ).Clamp( -1, 1 ) );
		var maxAngle = MaxTurnAcceleration / speed * Time.Delta;
		if ( angle <= maxAngle ) return wanted;
		var perpendicular = (wanted - direction * direction.Dot( wanted )).Normal;
		return (direction + perpendicular * MathF.Tan( MathF.Min( maxAngle, 1 ) )).Normal;
	}

	/// <summary>A body that moves fast on the gunner's line or close to it, or null.</summary>
	Rigidbody FindFastTarget( Vector3 from, Vector3 to )
	{
		var hit = Scene.Trace.Ray( from, from + (to - from).Normal * TrackingRange ).Radius( TrackingBeamRadius )
			.IgnoreGameObjectHierarchy( GameObject ).IgnoreGameObjectHierarchy( LaunchIgnoreRoot )
			.IgnoreStatic().WithoutTags( "trigger", "projectile", "playerclip", "player", "debris" ).Run();
		return hit.GameObject?.Root.GetComponent<Rigidbody>() is { } body && body.Velocity.Length > MinInterceptSpeed ? body : null;
	}

	/// <summary>
	/// Leads the target: flies to where it is going to be when the missile gets there. Explodes as it passes close enough.
	/// </summary>
	void Intercept( Rigidbody target, Vector3 direction, float speed )
	{
		var center = target.WorldTransform.PointToWorld( target.MassCenter );
		var offset = center - WorldPosition;
		var relativeVelocity = target.Velocity - direction * speed;
		// Seconds until the closest approach.
		var timeToClosest = -offset.Dot( relativeVelocity ) / MathF.Max( relativeVelocity.LengthSquared, 1 );
		if ( timeToClosest >= 0 && timeToClosest <= Time.Delta && (offset + relativeVelocity * timeToClosest).Length < ProximityFuseRadius )
		{
			center += target.Velocity * timeToClosest;
			var position = WorldPosition + direction * speed * timeToClosest;
			DetonateBeside( position, target.GameObject, center, position.Distance( center ) );
			return;
		}
		// About how long the missile takes to get there.
		var timeToTarget = offset.Length / MathF.Max( speed, MaxAxisSpeed * 0.5f );
		Velocity = TurnToward( direction, (offset + target.Velocity * timeToTarget).Normal, speed ) * speed;
	}

	/// <summary>The trail starts at the tail, the rear end of the model.</summary>
	protected override void AttachTrail( Vector3 tail ) =>
		base.AttachTrail( Renderer.IsValid() && Renderer.Model.IsValid() ? new( Renderer.Model.Bounds.Mins.x, 0, 0 ) : tail );
}
