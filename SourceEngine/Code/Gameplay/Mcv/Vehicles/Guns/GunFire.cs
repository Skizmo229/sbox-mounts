using System;

namespace Source1.Mcv;

/// <summary>What the guns of vehicles and those on tripods have in common: spread, fire rate, bullets and refills.</summary>
internal static class GunFire
{
	/// <summary>Share of its rounds that a box of ammunition gives a gun back.</summary>
	const float ResupplyFraction = 0.385f;
	/// <summary>The game's particles of a tracer, for all of its guns on tripods.</summary>
	internal const string TracerEffect = "vietnam_turrets_tracer_dshk_primary";

	/// <summary>The rounds that a gun has after a box of ammunition, which gives at least one.</summary>
	internal static int Resupply( int ammo, int capacity ) =>
		Math.Min( capacity, ammo + Math.Max( 1, (int)MathF.Ceiling( capacity * ResupplyFraction ) ) );

	/// <summary>Seconds until the next shot. Carries over what the last tick overshot the interval by, so that the rate holds.</summary>
	/// <param name="untilShot">Seconds until the present shot was due, 0 or less.</param>
	/// <param name="fireRate">Rounds per second.</param>
	internal static float GetNextShotDelay( float untilShot, float fireRate ) => Math.Max( untilShot, -Time.Delta ) + 1 / fireRate;

	/// <summary>What random spread adds to a shot's direction of length 1. Shots are spread evenly over the area of the cone.</summary>
	/// <param name="spread">Tangent of the cone's half angle.</param>
	internal static Vector3 GetSpread( Vector3 right, Vector3 up, float spread )
	{
		var angle = Game.Random.Float( 0, MathF.Tau );
		var stray = MathF.Sqrt( Game.Random.Float() ) * spread;
		return (right * MathF.Cos( angle ) + up * MathF.Sin( angle )) * stray;
	}

	/// <summary>Shows the tracer and the impact of a bullet on this machine.</summary>
	/// <param name="tracer">The game's particles of the tracer.</param>
	internal static void ShowBullet( BaseCombatWeapon.ShotEffect shot, Vector3 muzzle, string mountName, string tracer = TracerEffect )
	{
		BaseCombatWeapon.ImpactEffect( shot, (shot.HitPosition - muzzle).Normal );
		ShowTracer( tracer, muzzle, shot.HitPosition, mountName );
	}

	/// <summary>
	/// Shows a tracer on this machine. It faces the way that it flies, because the game's tracers start 90 inches ahead of the muzzle.
	/// </summary>
	internal static void ShowTracer( string tracer, Vector3 from, Vector3 to, string mountName ) =>
		MountedEffects.Spawn( tracer, new Transform( from, Rotation.LookAt( to - from ) ), mountName, to );

	/// <summary>On the host, whether the RPC that is being handled comes from a player's own machine, or from the host itself.</summary>
	internal static bool IsCalledBy( PlayerController player ) =>
		Rpc.Caller == Connection.Local || player.Network.Owner == Rpc.Caller;
}
