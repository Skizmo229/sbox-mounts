using System;

namespace Source1.Mcv;

/// <summary>
/// A missile that its launcher steers by radio, as the S-125 is. It keeps to the line from the eyes of the gunner to what they look at, for as long as they are there,
/// and turns no harder than it can. Something that flies too fast for that is met where it is going to be instead.
/// </summary>
[Hide]
public sealed class GuidedMissile : ExplosiveRound
{
	/// <summary>How fast it leaves its rail, in inches a second.</summary>
	internal const float LaunchSpeed = 25 * Rounds.Metre;
	/// <summary>The seconds before it is steered, and how hard it turns at the most, in inches a second each second.</summary>
	const float Clear = 0.4f, Turning = 250 * Rounds.Metre;
	/// <summary>It goes off by itself as it gets past what the gunner looks at, if that is no further away than this.</summary>
	const float Fuse = 10 * Rounds.Metre;
	/// <summary>How fast something has to be for that, how near the gunner's line it has to be, and how far away it can be, as its radar sees further than its gunner.</summary>
	const float Fast = 30 * Rounds.Metre, Beam = 3 * Rounds.Metre, Sight = 2500 * Rounds.Metre;

	internal VehicleTurret Launcher { get; set; }
	internal float Thrust { get; set; }
	internal float BurnTime { get; set; }

	// It blows itself up if it hits nothing.
	protected override float Lifetime => 20;
	protected override float TraceRadius => 8;
	// Once it has gone off by itself, the rest of that step could still find it something to hit, and it would go off again.
	bool _isSpent;
	protected override bool CanCollide => !_isSpent;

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
			var length = line.From.Distance( line.To );
			var along = (line.To - line.From) / MathF.Max( length, 1 );
			var gone = (WorldPosition - line.From).Dot( along );
			// They look at nothing but the sky.
			if ( length > VehicleTurret.Range * 0.95f ) length = float.MaxValue;
			var next = WorldPosition + ahead * (speed * Time.Delta);
			var nearest = WorldPosition + ahead * (line.To - WorldPosition).Dot( ahead ).Clamp( 0, speed * Time.Delta );
			if ( gone < length && (next - line.From).Dot( along ) >= length && nearest.Distance( line.To ) < Fuse )
			{
				var beside = Scene.Trace.Ray( nearest, line.To + (line.To - nearest).Normal * 40 ).IgnoreGameObjectHierarchy( GameObject ).IgnoreGameObjectHierarchy( LaunchIgnoreRoot )
					.WithoutTags( "trigger", "projectile", "playerclip" ).Run();
				Velocity = Vector3.Zero;
				WorldPosition = nearest;
				_isSpent = true;
				Detonate();
				HurtOther( beside.GameObject, beside.EndPosition, 1 - 0.5f * nearest.Distance( line.To ) / Fuse );
				return;
			}
			// To a spot on that line a little further on than it is itself, or it would swing from side to side of it.
			var wanted = (line.From + along * MathF.Min( gone + (speed * 0.5f).Clamp( 500, 4000 ), length ) - WorldPosition).Normal;
			if ( gone < length ) ahead = Turn( ahead, wanted, speed );
		}
		Velocity = ahead * speed;
	}

	/// <summary>As far round as it can turn in one step.</summary>
	static Vector3 Turn( Vector3 ahead, Vector3 wanted, float speed )
	{
		var angle = MathF.Acos( ahead.Dot( wanted ).Clamp( -1, 1 ) );
		var most = Turning / speed * Time.Delta;
		return angle <= most ? wanted : (ahead + (wanted - ahead * ahead.Dot( wanted )).Normal * MathF.Tan( MathF.Min( most, 1 ) )).Normal;
	}

	/// <summary>What flies past where the gunner looks, or close to it.</summary>
	Rigidbody Quarry( Vector3 from, Vector3 to )
	{
		var hit = Scene.Trace.Ray( from, from + (to - from).Normal * Sight ).Radius( Beam ).IgnoreGameObjectHierarchy( GameObject ).IgnoreGameObjectHierarchy( LaunchIgnoreRoot )
			.IgnoreStatic().WithoutTags( "trigger", "projectile", "playerclip", "player", "debris" ).Run();
		return hit.GameObject?.Root.GetComponent<Rigidbody>() is { } body && body.Velocity.Length > Fast ? body : null;
	}

	/// <summary>Flies to where it will be by then, and goes off as it gets past, if it is close enough.</summary>
	void Meet( Rigidbody quarry, Vector3 ahead, float speed )
	{
		var away = quarry.WorldTransform.PointToWorld( quarry.MassCenter ) - WorldPosition;
		var closing = quarry.Velocity - ahead * speed;
		var nearest = -away.Dot( closing ) / MathF.Max( closing.LengthSquared, 1 );
		if ( nearest >= 0 && nearest <= Time.Delta && (away + closing * nearest).Length < Fuse )
		{
			var center = quarry.WorldTransform.PointToWorld( quarry.MassCenter ) + quarry.Velocity * nearest;
			Velocity = Vector3.Zero;
			WorldPosition += ahead * speed * nearest;
			var miss = WorldPosition.Distance( center );
			_isSpent = true;
			Detonate();
			HurtOther( quarry.GameObject, center, 1 - 0.5f * miss / Fuse );
			return;
		}
		Velocity = Turn( ahead, (away + quarry.Velocity * (away.Length / MathF.Max( speed, TopSpeed * 0.5f ))).Normal, speed ) * speed;
	}

	/// <summary>Out of its tail, which is as far back as its model goes.</summary>
	protected override void AttachTrail( Vector3 tail ) => base.AttachTrail( Renderer.IsValid() && Renderer.Model.IsValid() ? new( Renderer.Model.Bounds.Mins.x, 0, 0 ) : tail );
}
