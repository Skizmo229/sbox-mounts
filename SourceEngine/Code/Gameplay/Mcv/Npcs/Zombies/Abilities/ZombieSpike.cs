namespace Source1.Mcv;

/// <summary>A sharpened stake thrown by <see cref="ZombieSpikes"/>. It sticks in the wall that it hits for a while.</summary>
[Hide]
public sealed class ZombieSpike : Projectile
{
	/// <summary>In inches per second squared. Much less than normal gravity.</summary>
	internal const float FallAcceleration = 100;
	/// <summary>In seconds.</summary>
	const float StuckLifetime = 8;
	bool _isStuck;
	TimeSince _sinceStuck;
	protected override float Gravity => FallAcceleration;
	protected override float TraceRadius => 2;

	protected override bool Simulate()
	{
		if ( _isStuck && _sinceStuck > StuckLifetime ) GameObject.Destroy();
		return !_isStuck;
	}

	protected override void Hit( SceneTraceResult tr )
	{
		var hitCharacter = DamageVictim( tr, ["slash"], DamageForce.FromDamage( Damage ) ) && Npcs.IsCharacter( tr.GameObject );
		ZombieEffects.PlayEffect( MountName, hitCharacter ? null : "vietnam_zombies_punji_stick_hitfx",
			tr.HitPosition, Rotation.LookAt( tr.Normal ), $"Vietnam_Zombie_Punji.SpikeHit{(hitCharacter ? "Flesh" : "Wall")}" );
		if ( hitCharacter || !tr.GameObject.IsValid() || tr.GameObject.GetComponentInParent<Rigidbody>() is not null )
		{
			GameObject.Destroy();
			return;
		}
		_isStuck = true;
		_sinceStuck = 0;
		// So that it sticks out of the wall.
		WorldPosition = tr.HitPosition - Velocity.Normal * 6;
		Velocity = Vector3.Zero;
	}
}
