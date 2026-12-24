using System;

namespace Source1.Mcv;

/// <summary>Does the damage of a jet of burning fuel, from a flamethrower in somebody's hands or on a vehicle.</summary>
sealed class Flames
{
	/// <summary>How many rays a burst is made of.</summary>
	const int Streams = 30;
	/// <summary>How long the jet has been on something without a break. Things catch fire only after a moment of this.</summary>
	TimeSince _touching;
	/// <summary>When the jet was last on something.</summary>
	TimeSince _lastTouched = 1;

	/// <summary>
	/// Hurts everything in the jet with one burst, and sets it on fire once the jet has been on something for a moment. Runs on the host.
	/// The damage falls with the distance, down to a tenth.
	/// </summary>
	/// <param name="trace">The trace to use, with what it leaves out.</param>
	/// <param name="from">Where the jet starts.</param>
	/// <param name="forward">The jet's direction.</param>
	/// <param name="reach">How far the jet goes, in inches.</param>
	/// <param name="degrees">How far the jet spreads to each side, in degrees.</param>
	/// <param name="damage">Damage of the burst at the muzzle.</param>
	/// <param name="interval">Seconds between two bursts.</param>
	/// <param name="attacker">Who fires.</param>
	/// <param name="weapon">What they fire with.</param>
	internal void Burn( SceneTrace trace, Vector3 from, Vector3 forward, float reach, float degrees, float damage, float interval,
		GameObject attacker, GameObject weapon )
	{
		var aim = Rotation.LookAt( forward );
		var spread = MathF.Tan( degrees.DegreeToRadian() );
		var reached = new Dictionary<Component, Vector3>();
		for ( var i = 0; i < Streams; i++ )
		{
			var way = (forward + aim.Right * Game.Random.Float( -spread, spread ) + aim.Up * Game.Random.Float( -spread, spread )).Normal;
			var hit = trace.FromTo( from, from + way * reach ).Run();
			if ( hit.GameObject?.GetComponentInParent<Component.IDamageable>() is Component victim )
				reached.TryAdd( victim, hit.HitPosition );
		}
		if ( reached.Count == 0 ) return;
		if ( _lastTouched > interval * 2 + 0.05f ) _touching = 0;
		_lastTouched = 0;
		foreach ( var (victim, position) in reached )
		{
			if ( !victim.IsValid() ) continue;
			var near = Math.Max( 1 - victim.WorldPosition.Distance( from ) / reach, 0.1f );
			var info = new DamageInfo( damage * near, attacker, weapon ) { Origin = from, Position = position };
			info.Tags.Add( "burn" );
			((Component.IDamageable)victim).OnDamage( info );
			if ( victim.IsValid() && _touching > Game.Random.Float( 0.2f, 0.5f ) ) Burning.Ignite( victim.GameObject, attacker, weapon );
		}
	}
}
