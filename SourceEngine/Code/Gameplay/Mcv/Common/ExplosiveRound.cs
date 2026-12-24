using System;

namespace Source1.Mcv;

/// <summary>Numbers that everything fired in this mount shares.</summary>
static class Rounds
{
	/// <summary>The name of this mount.</summary>
	internal const string Mount = "mcv";
	/// <summary>
	/// Inches in a meter. The scripts give launchers real muzzle speeds in meters a second, and the engine's unit is an inch.
	/// </summary>
	internal const float Metre = 39.37f;
	/// <summary>Real gravity, in inches a second squared.</summary>
	internal const float Gravity = 9.81f * Metre;
}

/// <summary>A rocket, grenade or shell that explodes against the first thing it hits.</summary>
[Hide]
public class ExplosiveRound : Projectile
{
	/// <summary>Which of the game's explosions it makes, as in <see cref="Blasts.Particle"/>.</summary>
	internal string Family { get; set; } = "underbarrelgrenade";
	/// <summary>The sound script of the explosion, or null for the usual one.</summary>
	internal string BlastSound { get; set; }
	/// <summary>How far the explosion sets things on fire, in inches.</summary>
	internal float IgniteRadius { get; set; }
	/// <summary>
	/// How the explosion shakes people's view: how far away, as a multiple of the blast's radius, how many times a second, and for how many
	/// seconds.
	/// </summary>
	internal (float Reach, float Frequency, float Duration) Tremor { get; set; } = (2, 128, 0.6f);
	/// <summary>The normal of the surface that the round hit, which the game turns some explosions to.</summary>
	Vector3? _surface;
	/// <summary>How fast the round falls, in inches a second squared. 0 for a recoilless rifle's shell, which flies straight.</summary>
	[Property] internal float Fall { get; set; } = Rounds.Gravity;

	/// <summary>
	/// The highest speed along any axis, in inches a second. The default is the game's own limit. The shells of real cannons are faster, so
	/// those set a higher one.
	/// </summary>
	internal float TopSpeed { get; set; } = 10000;
	/// <summary>Damage to a vehicle that the round hits, on top of its blast.</summary>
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
		if ( Piercing > 0 && tr.GameObject?.GetComponentInParent<IArmored>() is { } vehicle )
			vehicle.Pierce( Piercing, Attacker, tr.EndPosition );
		// The blast starts in the open rather than inside the thing that was hit.
		WorldPosition = tr.EndPosition + tr.Normal * 4;
		_surface = tr.Normal;
		Detonate();
		// This comes after the blast, because parts can come off the vehicle, and the blast would throw them out of the map.
		HurtOther( tr.GameObject, tr.EndPosition, 1 );
	}

	protected override void Expire() => Detonate();

	/// <summary>
	/// Adds damage to a vehicle that isn't one of this mount's, such as an aircraft of a workshop addon. Such a vehicle by itself only
	/// takes the damage of a blast near it, but a shell that hits it, or a missile that explodes right beside it, should do at least twice
	/// as much. The hollow charge of a rocket that somebody carries does as much as that of one on a vehicle.
	/// </summary>
	/// <param name="struck">What was hit. Only a prop with physics and a seat counts as such a vehicle.</param>
	/// <param name="position">Where it was hit.</param>
	/// <param name="share">How much of the damage it takes, from 0 to 1.</param>
	private protected void HurtOther( GameObject struck, Vector3 position, float share )
	{
		const float HollowCharge = 500;
		var piercing = (Piercing > 0 ? Piercing : Family == "rpgrocket" ? HollowCharge : 2 * Damage) * share;
		if ( piercing <= 0 || !struck.IsValid() || struck.Root is not { } root
			|| root.GetComponent<Prop>() is not { } prop || !root.GetComponent<Rigidbody>().IsValid()
			|| root.GetComponent<IArmored>() is not null || !root.GetComponentInChildren<BaseChair>().IsValid() ) return;
		var hit = new DamageInfo( piercing, Attacker, GameObject ) { Position = position, Origin = WorldPosition };
		hit.Tags.Add( DamageTags.Crush );
		prop.OnDamage( hit );
	}

	/// <summary>
	/// Shakes the view of everyone near an explosion, on the ground or off it. Every explosion in the game shakes the view with the highest
	/// amplitude there is, 16.
	/// </summary>
	/// <param name="position">Where the explosion is.</param>
	/// <param name="reach">How far away the view shakes, in inches.</param>
	/// <param name="frequency">How many times a second it shakes.</param>
	/// <param name="duration">For how many seconds it shakes.</param>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	internal static void Shake( Vector3 position, float reach, float frequency, float duration ) =>
		ExplosionEffect.Shake( position, 16, reach, duration, true, frequency );

	/// <summary>Explodes where the round is.</summary>
	private protected void Detonate()
	{
		Shake( WorldPosition, Radius * Tremor.Reach, Tremor.Frequency, Tremor.Duration );
		Blasts.Ignite( Scene, WorldPosition, IgniteRadius, Attacker, Weapon.IsValid() ? Weapon.GameObject : null );
		Explode(
			particle: Blasts.Particle( Scene, MountName, Family, WorldPosition ),
			rotation: Blasts.Facing( Scene, Family, WorldPosition, _surface ),
			sound: BlastSound ?? "BaseExplosionEffect.Sound" );
	}
}
