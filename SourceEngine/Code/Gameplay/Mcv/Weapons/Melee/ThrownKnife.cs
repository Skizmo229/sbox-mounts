namespace Source1.Mcv;

/// <summary>
/// Makes a thrown knife hurt the first character it meets while it is still fast. After that it is only a dropped weapon.
/// </summary>
[Hide]
public sealed class ThrownKnife : Component
{
	/// <summary>End over end, in degrees per second.</summary>
	internal const float TumbleSpeed = 330;
	/// <summary>Below this speed the knife hurts nobody.</summary>
	const float MinHarmfulSpeed = 400;
	/// <summary>In seconds. After that the knife hurts nobody, however fast it still is.</summary>
	const float MaxFlightTime = 5;
	/// <summary>How far past the end of each step to look for someone.</summary>
	const float LookaheadDistance = 16;

	GameObject _thrower;
	string _mount;
	// As of the previous step.
	Vector3 _lastPosition;
	Vector3 _lastVelocity;
	TimeSince _age;

	/// <summary>Called on the host.</summary>
	internal void Launch( GameObject thrower, string mount )
	{
		(_thrower, _mount, _lastPosition, _age) = (thrower, mount, WorldPosition, 0);
		_lastVelocity = GetComponent<Rigidbody>( true )?.Velocity ?? default;
		Enabled = true;
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || GetComponent<Rigidbody>() is not { } body
			|| GetComponent<Weapon>() is not { HasOwner: false } || _age > MaxFlightTime )
		{
			Destroy();
			return;
		}
		// The collision with a body's outer collider may already have deflected the knife. So this traces the path that it had in the
		// previous step, and a little farther.
		var (from, velocity) = (_lastPosition, _lastVelocity);
		(_lastPosition, _lastVelocity) = (WorldPosition, body.Velocity);
		if ( velocity.Length < MinHarmfulSpeed )
		{
			if ( _age > 0.2f ) Destroy();
			return;
		}
		var next = from + velocity * Time.Delta;
		var trace = Scene.Trace.Ray( from, next ).Radius( 2 ).IgnoreGameObjectHierarchy( GameObject );
		if ( _thrower.IsValid() ) trace = trace.IgnoreGameObjectHierarchy( _thrower );
		// AsBullet uses all eight tags that a trace can leave out. One more, and the trace would stop at the players' outer collider.
		var hit = trace.FromTo( from, next + velocity.Normal * LookaheadDistance ).AsBullet().Run();
		// As in the game, touching only that collider is enough. It counts as a hit in the body.
		if ( !hit.Hit ) hit = trace.WithoutTags( TraceTags.NonTarget ).Run();
		if ( !hit.Hit || !Npcs.IsCharacter( hit.GameObject ) ) return;
		var part = hit.Hitbox?.Tags;
		var isLimb = part is not null && Melee.IsLimb( part );
		var damage = part?.Has( "head" ) == true ? 120 : isLimb ? 40 : 60;
		BaseCombatWeapon.ShootBullet( hit, damage, damage * DamageForce.ImpulsePerDamage, _thrower.IsValid() ? _thrower : null, GameObject,
			[DamageTags.Melee], false );
		PlayHitSound( hit.HitPosition, _mount );
		body.Velocity = Vector3.Zero;
		body.AngularVelocity = Vector3.Zero;
		WorldPosition = hit.HitPosition + hit.Normal * 4;
		Destroy();
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	static void PlayHitSound( Vector3 position, string mount )
	{
		if ( !Application.IsDedicatedServer && Sounds.Sound( "Flesh.BulletImpact", mount ) is { } sound ) Sound.Play( sound, position );
	}
}
