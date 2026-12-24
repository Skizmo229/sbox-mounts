namespace Source1.Mcv;

/// <summary>The flare of a flare gun. It bounces until it comes to rest and burns there. It sets anyone it hits on fire.</summary>
[Hide]
public sealed class Flare : Projectile
{
	/// <summary>Whether the flare lies still on the ground.</summary>
	[Sync( SyncFlags.FromHost )] bool Resting { get; set; }
	protected override float Gravity => Resting ? 0 : Rounds.Gravity;
	protected override bool CanCollide => !Resting;
	protected override float Lifetime => 20;
	/// <summary>The effect of the flare on the ground, and the sound of it burning.</summary>
	GameObject _ground;
	SoundHandle _burn;

	protected override void OnEnabled()
	{
		base.OnEnabled();
		KillIcon.Give( GameObject, Weapon );
	}

	protected override void OnStart()
	{
		base.OnStart();
		if ( Application.IsDedicatedServer ) return;
		if ( Sounds.Sound( "Weapon_FlareGun.Burn", MountName ) is { } sound ) _burn = GameObject.PlaySound( sound );
		var light = AddComponent<PointLight>();
		light.Radius = 600;
		light.LightColor = new Color( 1, 0.25f, 0.15f ) * 4;
		light.Shadows = false;
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( !Resting || _ground.IsValid() || !Visual.IsValid() ) return;
		_ground = MountedEffects.Attach( "env_flare_us_ground", Visual, MountName );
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
		Resting = true;
	}

	protected override void OnDisabled()
	{
		_burn?.Stop();
		base.OnDisabled();
	}
}
