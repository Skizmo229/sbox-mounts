using System;

namespace Source1.Mcv;

/// <summary>A rocket launcher, grenade launcher, rifle grenade, crossbow or flare gun. It aims and reloads as the guns do.</summary>
public sealed class Launcher : Firearm
{
	public enum RoundTypes { Explosive, Bolt, Flare }
	[Property] public RoundTypes Round { get; set; }

	public override void PrimaryAttack() => FireRound( Round );

	// A round's model loads the first time one is drawn, which took about as long as a rocket flies: the first rocket of a
	// session crossed the map unseen. It loads with the launcher instead, and is kept.
	Model _round;

	protected override void OnEquipped()
	{
		base.OnEquipped();
		if ( _round is null && !string.IsNullOrEmpty( RoundModel ) && !Application.IsDedicatedServer && MountContent.OfWeapon( this ) is { } mount )
			_ = KeepRound( $"mount://{mount}/{RoundModel}.vmdl" );
	}

	async Task KeepRound( string path ) => _round = await ModelLoader.LoadAsync( path );
}

/// <summary>Firing a rocket, a grenade or the like, which a rifle does too once it's set to its grenades.</summary>
public partial class Firearm
{
	[Property] public string RoundModel { get; set; }
	[Property] public string RoundTrail { get; set; }
	/// <summary>Which of the game's explosions its rounds make.</summary>
	[Property] public string BlastFamily { get; set; }
	[Property] public string BlastSound { get; set; }

	private protected void FireRound( Launcher.RoundTypes round )
	{
		if ( IsHeld && !TakePrimaryAmmo( 1 ) )
		{
			DryFire();
			return;
		}
		TimeSinceShoot = 0;
		SetNextFire( PrimaryDelay );
		ShootEffects();
		KickView();
		var spread = CurrentSpread.x * 0.5f;
		var aim = Rotation.LookAt( AimRay.Forward ) * Rotation.From( Game.Random.Float( -spread, spread ), Game.Random.Float( -spread, spread ), 0 );
		Launch( AimRay.Position, aim.Forward, round, GrenadeMode );
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	void Launch( Vector3 eye, Vector3 forward, Launcher.RoundTypes type, bool grenade )
	{
		if ( (grenade ? Grenade : Script) is not { } script ) return;
		var attacker = AttackInstigator;
		var velocity = forward * script.LaunchSpeed * Rounds.Metre;
		var mount = MountContent.OfWeapon( this );
		switch ( type )
		{
			case Launcher.RoundTypes.Bolt:
				Projectile.Spawn<Bolt>( attacker, mount, eye, velocity, Ballistics.Damage, 0, RoundModel, RoundTrail, this ).Script = script;
				break;
			case Launcher.RoundTypes.Flare:
				Projectile.Spawn<Flare>( attacker, mount, eye, velocity, Ballistics.Damage, 0, RoundModel, RoundTrail, this );
				break;
			default:
				var round = Projectile.Spawn<ExplosiveRound>( attacker, mount, eye, velocity, script.ExplosionDamage, script.ExplosionRadius, RoundModel, RoundTrail, this );
				round.Family = BlastFamily ?? round.Family;
				round.BlastSound = BlastSound;
				round.IgniteRadius = script.IgniteReach;
				break;
		}
	}
}

static class Rounds
{
	internal const string Mount = "mcv";
	/// <summary>The scripts give launchers real muzzle speeds in metres a second. A unit is an inch.</summary>
	internal const float Metre = 39.37f;
	internal const float Gravity = 9.81f * Metre;
}

/// <summary>A rocket or grenade from a launcher, going off against the first thing it meets.</summary>
[Hide]
public sealed class ExplosiveRound : Projectile
{
	/// <summary>Which of the game's explosions it makes, and the sound script with it.</summary>
	internal string Family { get; set; } = "underbarrelgrenade";
	internal string BlastSound { get; set; }
	internal float IgniteRadius { get; set; }
	/// <summary>How far it shakes the view, in times its radius, how many times a second and for how many seconds.</summary>
	internal (float Reach, float Frequency, float Duration) Tremor { get; set; } = (2, 128, 0.6f);
	// The face it hit. The game turns some blasts to face out of it.
	Vector3? _surface;
	/// <summary>How fast it falls. A recoilless rifle's shell flies straight.</summary>
	[Property] internal float Fall { get; set; } = Rounds.Gravity;

	/// <summary>No faster than this along any axis, as the game has it. The shells of a real cannon are.</summary>
	internal float TopSpeed { get; set; } = 10000;
	/// <summary>What it does to a vehicle that it hits, on top of its blast.</summary>
	internal float Piercing { get; set; }

	protected override float Gravity => Fall;
	protected override float MaxSpeedPerAxis => TopSpeed;
	protected override float TraceRadius => 2;

	protected override void OnEnabled()
	{
		base.OnEnabled();
		KillIcon.Give( GameObject, Weapon );
	}

	protected override void Hit( SceneTraceResult tr )
	{
		if ( tr.HasTag( "source1_sky" ) )
		{
			GameObject.Destroy();
			return;
		}
		if ( Piercing > 0 && tr.GameObject?.GetComponentInParent<VehicleHealth>() is { } vehicle ) vehicle.Pierce( Piercing, Attacker, tr.EndPosition );
		// The blast starts in the open rather than inside what was hit.
		WorldPosition = tr.EndPosition + tr.Normal * 4;
		_surface = tr.Normal;
		Detonate();
	}

	protected override void Expire() => Detonate();

	/// <summary>Shakes the view of everyone near a blast, on the ground or off it. Every blast in the game shakes as hard as a view can.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	internal static void Shake( Vector3 position, float reach, float frequency, float duration ) =>
		ExplosionEffect.Shake( position, 16, reach, duration, true, frequency );

	void Detonate()
	{
		Shake( WorldPosition, Radius * Tremor.Reach, Tremor.Frequency, Tremor.Duration );
		Blasts.Ignite( Scene, WorldPosition, IgniteRadius, Attacker, Weapon.IsValid() ? Weapon.GameObject : null );
		Explode( particle: Blasts.Particle( Scene, MountName, Family, WorldPosition ), rotation: Blasts.Facing( Scene, Family, WorldPosition, _surface ), sound: BlastSound ?? "BaseExplosionEffect.Sound" );
	}
}

/// <summary>A crossbow bolt, which stays in whatever it hits.</summary>
[Hide]
public sealed class Bolt : Projectile
{
	bool _stuck;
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

/// <summary>A signal flare. It bounces to rest and burns there, setting alight whoever it hits.</summary>
[Hide]
public sealed class Flare : Projectile
{
	[Sync( SyncFlags.FromHost )] bool Resting { get; set; }
	protected override float Gravity => Resting ? 0 : Rounds.Gravity;
	protected override bool CanCollide => !Resting;
	protected override float Lifetime => 20;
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
			Burning.Ignite( (tr.GameObject?.GetComponentInParent<IDamageable>() as Component)?.GameObject, Attacker, Weapon.IsValid() ? Weapon.GameObject : null );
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
