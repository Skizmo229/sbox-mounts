namespace Source1.Mcv;

/// <summary>A crossbow bolt in flight. It stays in the wall or the ground that it hits.</summary>
[Hide]
public sealed class CrossbowBolt : Projectile
{
	bool _isStuck;
	/// <summary>Host only. For the damage to each part of a body.</summary>
	internal WeaponScriptData Script { get; set; }
	protected override float Gravity => McvMount.RoundGravity;
	protected override float MaxSpeedPerAxis => 10000;
	protected override float TraceRadius => 0.5f;
	protected override float Lifetime => 20;
	protected override bool Simulate() => !_isStuck || Age > Lifetime;

	protected override void OnEnabled()
	{
		base.OnEnabled();
		KillIcon.Attach( GameObject, Weapon );
	}

	protected override void Hit( SceneTraceResult tr )
	{
		if ( Script is not null ) Damage *= Firearm.GetBodyDamageScale( Script, tr );
		if ( tr.HasTag( "source1_sky" ) || DamageVictim( tr, ["bullet"], Damage * 20, hitboxTags: true ) )
		{
			GameObject.Destroy();
			return;
		}
		PlayImpact( tr, null );
		Velocity = Vector3.Zero;
		_isStuck = true;
	}
}
