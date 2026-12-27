using System;

namespace Source1.Mcv;

/// <summary>
/// One of the burning fragments of a phosphorus strike. They fly out of the explosion in random directions, bounce about with the game's
/// tendril trail behind them, and burn whoever they touch. Times are in seconds, distances in inches.
/// </summary>
[Hide]
public sealed class PhosphorusFragment : Projectile
{
	const int FragmentCount = 20;
	/// <summary>How far from the surface the fragments start.</summary>
	const float SpawnOffset = 14;
	const float MaxHorizontalSpeed = 525;
	const float MaxVerticalSpeed = 770;
	const float BurnDuration = 5;

	/// <summary>The explosion's own white cloud hides people for this long.</summary>
	const float SmokeDuration = 8;
	/// <summary>Of that cloud, relative to the explosion's radius.</summary>
	const float SmokeRadiusScale = 2 / 3f;

	/// <summary>Until this long after the explosion, a fragment hurts nobody and bounces without losing speed.</summary>
	const float ArmingDelay = 0.5f;
	const float ContactDamage = 2;
	const float ContactInterval = 0.1f;
	/// <summary>About from the center to a corner of the game's box, which goes 6 inches each way.</summary>
	const float ContactRadius = 10;
	const float IgniteDuration = 4;

	const float BounceSpeedFraction = 0.4f;
	/// <summary>A fragment that is slower than this after a bounce comes to rest.</summary>
	const float RestSpeed = 16;

	bool _isResting;
	TimeUntil _nextContact;

	protected override float Gravity => 500;
	protected override float Lifetime => BurnDuration;
	protected override bool DrawModel => false;
	protected override float TraceRadius => 1;

	/// <summary>Throws the fragments of a strike out of a surface, and leaves a cloud that hides people.</summary>
	/// <param name="radius">Of the explosion.</param>
	internal static void Scatter( GameObject attacker, string mount, Vector3 position, Vector3 normal, float radius )
	{
		SmokeScreen.Spawn( position, radius * SmokeRadiusScale, SmokeDuration );
		var origin = position + normal * SpawnOffset;
		for ( var i = 0; i < FragmentCount; i++ )
		{
			var direction = Vector3.Random.Normal;
			if ( direction.Dot( normal ) < 0 ) direction = -direction;
			var velocity = new Vector3(
				direction.x * MaxHorizontalSpeed, direction.y * MaxHorizontalSpeed, direction.z * MaxVerticalSpeed );
			Spawn<PhosphorusFragment>( attacker, mount, origin, velocity, 0, 0, null, "vietnam_explosion_phosphorusstrike_tendrils" );
		}
	}

	protected override void Hit( SceneTraceResult tr )
	{
		if ( tr.HasTag( "source1_sky" ) )
		{
			GameObject.Destroy();
			return;
		}
		var isArming = Age < ArmingDelay;
		Reflect( tr, isArming ? 1 : BounceSpeedFraction );
		if ( isArming ) return;
		if ( Velocity.Length < RestSpeed )
		{
			_isResting = true;
			Velocity = Vector3.Zero;
		}
		else PlayBounceEffects( WorldPosition, MountName );
	}

	protected override bool Simulate()
	{
		if ( Age >= ArmingDelay && _nextContact <= 0 ) DamageNearby();
		if ( !_isResting ) return true;
		if ( Age > BurnDuration ) GameObject.Destroy();
		return false;
	}

	void DamageNearby()
	{
		_nextContact = ContactInterval;
		var touched = new HashSet<GameObject>();
		foreach ( var found in Scene.FindInPhysics( new Sphere( WorldPosition, ContactRadius ) ) )
		{
			if ( found.GetComponentInParent<IDamageable>() is not Component victim || !touched.Add( victim.GameObject ) ) continue;
			var attacker = Attacker.IsValid() ? Attacker : null;
			var strike = KillIcon.GetDamageSource( Scene, KillIcon.Phosphorus );
			Burning.Ignite( victim.GameObject, attacker, strike, IgniteDuration );
			if ( !Npcs.IsCharacter( victim.GameObject ) ) continue;
			var hit = new DamageInfo( ContactDamage, attacker, strike ) { Position = WorldPosition };
			hit.Tags.Add( "burn" );
			((IDamageable)victim).OnDamage( hit );
		}
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	static void PlayBounceEffects( Vector3 position, string mount )
	{
		if ( Application.IsDedicatedServer ) return;
		MountedEffects.Spawn( "vietnam_explosion_phosphorusstrike_tendrilshit", new Transform( position ), mount );
		if ( Sounds.Sound( "PhosphorusStrike.CollideSizzleTouch", mount ) is { } sizzle ) Sound.Play( sizzle, position );
	}
}
