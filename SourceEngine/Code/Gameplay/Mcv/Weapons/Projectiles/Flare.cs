namespace Source1.Mcv;

/// <summary>The round of a flare gun. It ignites whoever it hits, bounces until it comes to rest and burns on the ground.</summary>
[Hide]
public sealed class Flare : Projectile
{
	[Sync( SyncFlags.FromHost )] bool IsResting { get; set; }
	protected override float Gravity => IsResting ? 0 : McvMount.RoundGravity;
	protected override bool CanCollide => !IsResting;
	protected override float Lifetime => 20;
	GameObject _groundEffect;
	SoundHandle _burnSound;

	protected override void OnEnabled()
	{
		base.OnEnabled();
		KillIcon.Attach( GameObject, Weapon );
	}

	protected override void OnStart()
	{
		base.OnStart();
		if ( Application.IsDedicatedServer ) return;
		if ( Sounds.Sound( "Weapon_FlareGun.Burn", MountName ) is { } sound ) _burnSound = GameObject.PlaySound( sound );
		var light = AddComponent<PointLight>();
		light.Radius = 600;
		light.LightColor = new Color( 1, 0.25f, 0.15f ) * 4;
		light.Shadows = false;
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( !IsResting || _groundEffect.IsValid() || !Visual.IsValid() ) return;
		_groundEffect = MountedEffects.Attach( "env_flare_us_ground", Visual, MountName );
	}

	protected override void Hit( SceneTraceResult tr )
	{
		if ( tr.HasTag( "source1_sky" ) )
		{
			GameObject.Destroy();
			return;
		}
		if ( DamageVictim( tr, ["burn"] ) )
		{
			var victim = (tr.GameObject?.GetComponentInParent<IDamageable>() as Component)?.GameObject;
			Burning.Ignite( victim, Attacker, Weapon.IsValid() ? Weapon.GameObject : null );
			Velocity = Vector3.Zero;
		}
		else if ( Sounds.Sound( "Flare.Touch", MountName ) is { } touch ) Sound.Play( touch, WorldPosition );
		Reflect( tr, 0.35f );
		if ( tr.Normal.z <= 0.7f || Velocity.Length >= 60 ) return;
		Velocity = Vector3.Zero;
		IsResting = true;
	}

	protected override void OnDisabled()
	{
		_burnSound?.Stop();
		base.OnDisabled();
	}
}
