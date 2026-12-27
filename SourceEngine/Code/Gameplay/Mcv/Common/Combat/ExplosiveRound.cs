namespace Source1.Mcv;

/// <summary>A rocket, grenade or shell that explodes against the first thing it hits.</summary>
[Hide]
public class ExplosiveRound : Projectile
{
	/// <summary>How an explosion shakes people's view. The amplitude is always the highest there is, 16, as in the game.</summary>
	/// <param name="RadiusScale">How far away the view shakes, as a multiple of the blast's radius.</param>
	/// <param name="Frequency">Shakes per second.</param>
	/// <param name="Duration">In seconds.</param>
	internal readonly record struct ShakeSettings( float RadiusScale, float Frequency, float Duration );

	/// <summary>Which of the game's explosions it makes, as in <see cref="BlastEffects.FindParticle"/>.</summary>
	internal string ExplosionType { get; set; } = "underbarrelgrenade";
	/// <summary>A sound script, or null for the usual one.</summary>
	internal string ExplosionSound { get; set; }
	internal float IgniteRadius { get; set; }
	internal ShakeSettings ScreenShake { get; set; } = new( 2, 128, 0.6f );
	/// <summary>In inches per second squared. 0 for a recoilless rifle's shell, which flies straight.</summary>
	[Property] internal float FallAcceleration { get; set; } = McvMount.RoundGravity;

	/// <summary>In inches per second. The default is the game's own limit. Shells of real cannons are faster.</summary>
	internal float MaxAxisSpeed { get; set; } = 10000;
	/// <summary>Damage to a vehicle that the round hits, on top of its blast.</summary>
	internal float PiercingDamage { get; set; }

	Vector3? _hitNormal;

	protected override float Gravity => FallAcceleration;
	protected override float MaxSpeedPerAxis => MaxAxisSpeed;
	protected override float TraceRadius => 2;

	protected override void OnEnabled()
	{
		base.OnEnabled();
		KillIcon.Attach( GameObject, Weapon );
	}

	protected override void Hit( SceneTraceResult tr )
	{
		if ( tr.HasTag( "source1_sky" ) )
		{
			GameObject.Destroy();
			return;
		}
		if ( PiercingDamage > 0 && tr.GameObject?.GetComponentInParent<IArmoredVehicle>() is { } vehicle )
			vehicle.TakePiercingDamage( PiercingDamage, Attacker, tr.EndPosition );
		// The blast starts in the open, not inside what was hit.
		WorldPosition = tr.EndPosition + tr.Normal * 4;
		_hitNormal = tr.Normal;
		Detonate();
		// After the blast, because it would throw parts that this breaks off the vehicle out of the map.
		DamageForeignVehicle( tr.GameObject, tr.EndPosition, 1 );
	}

	protected override void Expire() => Detonate();

	/// <summary>
	/// Adds damage to a vehicle of another addon, such as an aircraft, which otherwise only takes the damage of a blast near it. A shell
	/// that hits it, or a missile that explodes beside it, does at least twice as much. The hollow charge of a rocket that somebody carries
	/// does as much as one from a vehicle.
	/// </summary>
	/// <param name="hitObject">Only a prop with physics and a seat counts as a vehicle.</param>
	/// <param name="damageScale">From 0 to 1, less for a miss.</param>
	private protected void DamageForeignVehicle( GameObject hitObject, Vector3 position, float damageScale )
	{
		const float HollowChargeDamage = 500;
		var piercing = (PiercingDamage > 0 ? PiercingDamage : ExplosionType == "rpgrocket" ? HollowChargeDamage : 2 * Damage) * damageScale;
		if ( piercing <= 0 || !hitObject.IsValid() || hitObject.Root is not { } root
			|| root.GetComponent<Prop>() is not { } prop || !root.GetComponent<Rigidbody>().IsValid()
			|| root.GetComponent<IArmoredVehicle>() is not null || !root.GetComponentInChildren<BaseChair>().IsValid() ) return;
		var hit = new DamageInfo( piercing, Attacker, GameObject ) { Position = position, Origin = WorldPosition };
		hit.Tags.Add( DamageTags.Crush );
		prop.OnDamage( hit );
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	internal static void ShakeScreens( Vector3 position, float radius, float frequency, float duration ) =>
		ExplosionEffect.Shake( position, 16, radius, duration, true, frequency );

	private protected void Detonate()
	{
		ShakeScreens( WorldPosition, Radius * ScreenShake.RadiusScale, ScreenShake.Frequency, ScreenShake.Duration );
		BlastEffects.IgniteInRadius( Scene, WorldPosition, IgniteRadius, Attacker, Weapon.IsValid() ? Weapon.GameObject : null );
		Explode(
			particle: BlastEffects.FindParticle( Scene, MountName, ExplosionType, WorldPosition ),
			rotation: BlastEffects.GetRotation( Scene, ExplosionType, WorldPosition, _hitNormal ),
			sound: ExplosionSound ?? "BaseExplosionEffect.Sound" );
	}
}
