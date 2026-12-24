namespace Source1.Mcv;

/// <summary>A crossbow's bolt. It stays in the wall or the ground that it hits.</summary>
[Hide]
public sealed class Bolt : Projectile
{
	bool _stuck;
	/// <summary>On the host: the crossbow's script, for the damage to each part of a body.</summary>
	internal ScriptWeapon Script { get; set; }
	protected override float Gravity => Rounds.Gravity;
	protected override float MaxSpeedPerAxis => 10000;
	protected override float TraceRadius => 0.5f;
	protected override float Lifetime => 20;
	protected override bool Simulate() => !_stuck || Age > Lifetime;

	protected override void OnEnabled()
	{
		base.OnEnabled();
		KillIcon.Give( GameObject, Weapon );
	}

	protected override void Hit( SceneTraceResult tr )
	{
		if ( Script is not null ) Damage *= Firearm.BodyShare( Script, tr );
		if ( tr.HasTag( "source1_sky" ) || DamageVictim( tr, ["bullet"], Damage * 20, hitboxTags: true ) )
		{
			GameObject.Destroy();
			return;
		}
		PlayImpact( tr, null );
		Velocity = Vector3.Zero;
		_stuck = true;
	}
}
