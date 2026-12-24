namespace Source1.Mcv;

/// <summary>
/// A knife in the air. It hurts the first person it meets while it is still fast: more in the head, and less in a limb. Then it falls at
/// their feet.
/// </summary>
[Hide]
public sealed class ThrownKnife : Component
{
	/// <summary>The degrees that it turns end over end each second.</summary>
	internal const float Tumble = 330;
	/// <summary>The least speed at which the knife hurts, in units a second.</summary>
	const float Fast = 400;
	/// <summary>Seconds after which the knife is only a dropped weapon, however fast it still is.</summary>
	const float Longest = 5;
	/// <summary>How far past the end of each step this looks for someone, in units.</summary>
	const float Past = 16;
	GameObject _thrower;
	string _mount;
	/// <summary>Where the knife was one step ago, and its velocity then.</summary>
	Vector3 _last, _speed;
	TimeSince _age;

	/// <summary>On the host: starts to look for someone in the knife's way.</summary>
	internal void Begin( GameObject thrower, string mount )
	{
		(_thrower, _mount, _last, _age) = (thrower, mount, WorldPosition, 0);
		_speed = GetComponent<Rigidbody>( true )?.Velocity ?? default;
		Enabled = true;
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || GetComponent<Rigidbody>() is not { } body
			|| GetComponent<Weapon>() is not { HasOwner: false } || _age > Longest )
		{
			Destroy();
			return;
		}
		// This goes by the speed the knife had one step ago, and looks a little past where that took it. The outer shape of someone's body
		// may already have turned the knife away.
		var (from, speed) = (_last, _speed);
		(_last, _speed) = (WorldPosition, body.Velocity);
		if ( speed.Length < Fast )
		{
			if ( _age > 0.2f ) Destroy();
			return;
		}
		var next = from + speed * Time.Delta;
		var trace = Scene.Trace.Ray( from, next ).Radius( 2 ).IgnoreGameObjectHierarchy( GameObject );
		if ( _thrower.IsValid() ) trace = trace.IgnoreGameObjectHierarchy( _thrower );
		// A trace can leave out eight tags, and AsBullet uses them all. With one more, it would stop at the outer shape of players.
		var hit = trace.FromTo( from, next + speed.Normal * Past ).AsBullet().Run();
		// As in the game, touching only the outer shape is enough, and counts as a hit in the body.
		if ( !hit.Hit ) hit = trace.WithoutTags( "trigger", "projectile", "playerclip" ).Run();
		if ( !hit.Hit || !Npcs.IsCharacter( hit.GameObject ) ) return;
		var part = hit.Hitbox?.Tags;
		var limb = part is not null && Melee.IsLimb( part );
		var damage = part?.Has( "head" ) == true ? 120 : limb ? 40 : 60;
		BaseCombatWeapon.ShootBullet( hit, damage, damage * DamageForce.ImpulsePerDamage, _thrower.IsValid() ? _thrower : null, GameObject,
			[DamageTags.Melee], false );
		Struck( hit.HitPosition, _mount );
		body.Velocity = Vector3.Zero;
		body.AngularVelocity = Vector3.Zero;
		WorldPosition = hit.HitPosition + hit.Normal * 4;
		Destroy();
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	static void Struck( Vector3 position, string mount )
	{
		if ( !Application.IsDedicatedServer && Sounds.Sound( "Flesh.BulletImpact", mount ) is { } sound ) Sound.Play( sound, position );
	}
}
