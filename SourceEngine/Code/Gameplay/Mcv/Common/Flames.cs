using System;

namespace Source1.Mcv;

/// <summary>A jet of burning fuel, out of a flamethrower in somebody's hands or on a vehicle.</summary>
sealed class Flames
{
	const int Streams = 30;
	/// <summary>How long it has been on something, which has to be a moment before anything catches.</summary>
	TimeSince _touching;
	TimeSince _lastTouched = 1;

	/// <summary>One burst of it, on the host, so many seconds after the last one. It burns less the farther it has come, down to a tenth.</summary>
	internal void Burn( SceneTrace trace, Vector3 from, Vector3 forward, float reach, float degrees, float damage, float interval, GameObject attacker, GameObject weapon )
	{
		var aim = Rotation.LookAt( forward );
		var spread = MathF.Tan( degrees.DegreeToRadian() );
		var reached = new Dictionary<Component, Vector3>();
		for ( var i = 0; i < Streams; i++ )
		{
			var way = (forward + aim.Right * Game.Random.Float( -spread, spread ) + aim.Up * Game.Random.Float( -spread, spread )).Normal;
			var hit = trace.FromTo( from, from + way * reach ).Run();
			if ( hit.GameObject?.GetComponentInParent<Component.IDamageable>() is Component victim ) reached.TryAdd( victim, hit.HitPosition );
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
