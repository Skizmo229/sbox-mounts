using System;

namespace Source1.Mcv;

/// <summary>The damage of a jet of burning fuel, from a flamethrower in somebody's hands or on a vehicle.</summary>
sealed class FlameJet
{
	/// <summary>One moment of the jet, in inches and seconds.</summary>
	/// <param name="SpreadDegrees">To each side.</param>
	/// <param name="Damage">At the muzzle. It falls with the distance, down to a tenth.</param>
	/// <param name="Interval">The time until the next burst.</param>
	internal readonly record struct Burst( Vector3 Origin, Vector3 Direction, float Range, float SpreadDegrees, float Damage,
		float Interval )
	{
		/// <summary>The share of the damage that somebody takes. Null if it's all of it for everybody.</summary>
		internal Func<GameObject, float> GetVictimDamageScale { get; init; }
	}

	const int RaysPerBurst = 30;
	/// <summary>Since the jet has been on something without a break. Things catch fire only after a moment of this.</summary>
	TimeSince _sinceContactStarted;
	TimeSince _sinceContact = 1;

	/// <summary>Hurts everything in the jet, and sets it on fire after a moment. Runs on the host.</summary>
	/// <param name="trace">With everything that it leaves out already set.</param>
	internal void DamageTargets( SceneTrace trace, Burst burst, GameObject attacker, GameObject weapon )
	{
		var (origin, forward, range) = (burst.Origin, burst.Direction, burst.Range);
		var aim = Rotation.LookAt( forward );
		var spread = MathF.Tan( burst.SpreadDegrees.DegreeToRadian() );
		var hitPositions = new Dictionary<Component, Vector3>();
		for ( var i = 0; i < RaysPerBurst; i++ )
		{
			var rayDirection = (forward + aim.Right * Game.Random.Float( -spread, spread )
				+ aim.Up * Game.Random.Float( -spread, spread )).Normal;
			var hit = trace.FromTo( origin, origin + rayDirection * range ).Run();
			if ( hit.GameObject?.GetComponentInParent<Component.IDamageable>() is Component victim )
				hitPositions.TryAdd( victim, hit.HitPosition );
		}
		if ( hitPositions.Count == 0 ) return;
		if ( _sinceContact > burst.Interval * 2 + 0.05f ) _sinceContactStarted = 0;
		_sinceContact = 0;
		foreach ( var (victim, position) in hitPositions )
		{
			if ( !victim.IsValid() ) continue;
			var falloff = Math.Max( 1 - victim.WorldPosition.Distance( origin ) / range, 0.1f );
			var scale = burst.GetVictimDamageScale?.Invoke( victim.GameObject ) ?? 1;
			var info = new DamageInfo( burst.Damage * falloff * scale, attacker, weapon ) { Origin = origin, Position = position };
			info.Tags.Add( "burn" );
			((Component.IDamageable)victim).OnDamage( info );
			if ( victim.IsValid() && _sinceContactStarted > Game.Random.Float( 0.2f, 0.5f ) )
				Burning.Ignite( victim.GameObject, attacker, weapon );
		}
	}
}
