using System;

namespace Source1.Mcv;

/// <summary>
/// A missile that its launcher steers by radio, as the S-125 is. It keeps to the line from the eyes of the gunner to what they look at, for
/// as long as they are there, and turns no harder than it can. If something flies too fast for that, the missile goes to where that is
/// going to be instead.
/// </summary>
[Hide]
public sealed class GuidedMissile : ExplosiveRound
{
	/// <summary>How fast the missile leaves its rail, in inches per second.</summary>
	internal const float LaunchSpeed = 25 * Rounds.Metre;
	/// <summary>
	/// How long the missile flies before it is steered, in seconds, and how hard it turns at the most, in inches per second each second.
	/// </summary>
	const float Clear = 0.4f, Turning = 250 * Rounds.Metre;
	/// <summary>The missile goes off by itself as it gets past its target, if that is no further away than this, in inches.</summary>
	const float Fuse = 10 * Rounds.Metre;
	/// <summary>
	/// What the missile flies ahead of: something that goes at least this fast, in inches per second, and is this near to the gunner's
	/// line, in inches.
	/// </summary>
	const float Fast = 30 * Rounds.Metre, Beam = 3 * Rounds.Metre;
	/// <summary>How far away that can be, in inches. The launcher's radar sees further than its gunner.</summary>
	const float Sight = 2500 * Rounds.Metre;

	/// <summary>What the gunner points, which knows where they look.</summary>
	internal VehicleTurret Launcher { get; set; }
	/// <summary>How much faster the missile gets while it burns, in inches per second each second.</summary>
	internal float Thrust { get; set; }
	/// <summary>How long the missile burns, in seconds.</summary>
	internal float BurnTime { get; set; }

	/// <summary>Seconds after which a missile that has hit nothing blows itself up.</summary>
	protected override float Lifetime => 20;
	/// <summary>How thick the missile is for what it hits, in inches.</summary>
	protected override float TraceRadius => 8;
	/// <summary>
	/// Whether the missile has gone off by itself. In the rest of that step it could still find something to hit, and go off again.
	/// </summary>
	bool _isSpent;
	protected override bool CanCollide => !_isSpent;

	/// <summary>Turns the missile and speeds it up for one step.</summary>
	protected override void Steer()
	{
		var speed = Velocity.Length;
		if ( speed < 1 ) return;
		var ahead = Velocity / speed;
		if ( Age < BurnTime ) speed = MathF.Min( speed + Thrust * Time.Delta, TopSpeed );
		if ( Age > Clear && Launcher.IsValid() && Launcher.Line is { } line )
		{
			if ( Quarry( line.From, line.To ) is { } quarry )
			{
				Meet( quarry, ahead, speed );
				return;
			}
			if ( !FollowLine( line.From, line.To, speed, ref ahead ) ) return;
		}
		Velocity = ahead * speed;
	}

	/// <summary>
	/// Turns the missile toward the line from the gunner's eyes to what they look at, or sets it off as it gets past that.
	/// </summary>
	/// <param name="from">The gunner's eyes.</param>
	/// <param name="to">What they look at.</param>
	/// <param name="speed">Speed of the missile in inches per second.</param>
	/// <param name="ahead">Direction that the missile flies in.</param>
	/// <returns>Whether the missile still flies.</returns>
	bool FollowLine( Vector3 from, Vector3 to, float speed, ref Vector3 ahead )
	{
		var length = from.Distance( to );
		var along = (to - from) / MathF.Max( length, 1 );
		var gone = (WorldPosition - from).Dot( along );
		// If the gunner looks at nothing but the sky, the line has no end.
		if ( length > VehicleTurret.Range * 0.95f ) length = float.MaxValue;
		if ( gone >= length ) return true;

		var next = WorldPosition + ahead * (speed * Time.Delta);
		// The point nearest to the target that the missile gets to in this step.
		var nearest = WorldPosition + ahead * (to - WorldPosition).Dot( ahead ).Clamp( 0, speed * Time.Delta );
		if ( (next - from).Dot( along ) >= length && nearest.Distance( to ) < Fuse )
		{
			var beside = Scene.Trace.Ray( nearest, to + (to - nearest).Normal * 40 )
				.IgnoreGameObjectHierarchy( GameObject ).IgnoreGameObjectHierarchy( LaunchIgnoreRoot )
				.WithoutTags( SandboxVehicle.NoTarget ).Run();
			GoOff( nearest, beside.GameObject, beside.EndPosition, nearest.Distance( to ) );
			return false;
		}
		// The missile flies to a spot on the line a little further on than it is itself, or it would swing from side to side of the line.
		var spot = from + along * MathF.Min( gone + (speed * 0.5f).Clamp( 500, 4000 ), length );
		ahead = Turn( ahead, (spot - WorldPosition).Normal, speed );
		return true;
	}

	/// <summary>Sets the missile off beside its target.</summary>
	/// <param name="position">Where the missile is then.</param>
	/// <param name="struck">The target.</param>
	/// <param name="point">Point of the target that is hurt.</param>
	/// <param name="miss">How far the missile is from it, in inches.</param>
	void GoOff( Vector3 position, GameObject struck, Vector3 point, float miss )
	{
		Velocity = Vector3.Zero;
		WorldPosition = position;
		_isSpent = true;
		Detonate();
		HurtOther( struck, point, 1 - 0.5f * miss / Fuse );
	}

	/// <summary>The direction that the missile can turn to in one step on its way to the one that it wants.</summary>
	static Vector3 Turn( Vector3 ahead, Vector3 wanted, float speed )
	{
		var angle = MathF.Acos( ahead.Dot( wanted ).Clamp( -1, 1 ) );
		var most = Turning / speed * Time.Delta;
		if ( angle <= most ) return wanted;
		var aside = (wanted - ahead * ahead.Dot( wanted )).Normal;
		return (ahead + aside * MathF.Tan( MathF.Min( most, 1 ) )).Normal;
	}

	/// <summary>Something that flies fast past where the gunner looks, or close to it, or null.</summary>
	Rigidbody Quarry( Vector3 from, Vector3 to )
	{
		var hit = Scene.Trace.Ray( from, from + (to - from).Normal * Sight ).Radius( Beam )
			.IgnoreGameObjectHierarchy( GameObject ).IgnoreGameObjectHierarchy( LaunchIgnoreRoot )
			.IgnoreStatic().WithoutTags( "trigger", "projectile", "playerclip", "player", "debris" ).Run();
		return hit.GameObject?.Root.GetComponent<Rigidbody>() is { } body && body.Velocity.Length > Fast ? body : null;
	}

	/// <summary>
	/// Flies to where something fast is going to be by the time that the missile gets there, and goes off as it gets past, if it is close
	/// enough.
	/// </summary>
	void Meet( Rigidbody quarry, Vector3 ahead, float speed )
	{
		var center = quarry.WorldTransform.PointToWorld( quarry.MassCenter );
		var away = center - WorldPosition;
		var closing = quarry.Velocity - ahead * speed;
		// Seconds until the two are the nearest to each other.
		var nearest = -away.Dot( closing ) / MathF.Max( closing.LengthSquared, 1 );
		if ( nearest >= 0 && nearest <= Time.Delta && (away + closing * nearest).Length < Fuse )
		{
			center += quarry.Velocity * nearest;
			var position = WorldPosition + ahead * speed * nearest;
			GoOff( position, quarry.GameObject, center, position.Distance( center ) );
			return;
		}
		// The missile takes about this long to get there.
		var time = away.Length / MathF.Max( speed, TopSpeed * 0.5f );
		Velocity = Turn( ahead, (away + quarry.Velocity * time).Normal, speed ) * speed;
	}

	/// <summary>The trail comes out of the missile's tail, which is as far back as its model goes.</summary>
	protected override void AttachTrail( Vector3 tail ) =>
		base.AttachTrail( Renderer.IsValid() && Renderer.Model.IsValid() ? new( Renderer.Model.Bounds.Mins.x, 0, 0 ) : tail );
}
