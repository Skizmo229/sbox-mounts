using System;

namespace Source1.Mcv;

static class Rounds
{
	internal const string Mount = "mcv";
	/// <summary>The scripts give launchers real muzzle speeds in metres a second. A unit is an inch.</summary>
	internal const float Metre = 39.37f;
	internal const float Gravity = 9.81f * Metre;
}

/// <summary>A rocket or grenade from a launcher, going off against the first thing it meets.</summary>
[Hide]
public class ExplosiveRound : Projectile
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
		if ( Piercing > 0 && tr.GameObject?.GetComponentInParent<IArmored>() is { } vehicle ) vehicle.Pierce( Piercing, Attacker, tr.EndPosition );
		// The blast starts in the open rather than inside what was hit.
		WorldPosition = tr.EndPosition + tr.Normal * 4;
		_surface = tr.Normal;
		Detonate();
		// What comes off it because of this is only there after the blast, which would throw it out of the map.
		HurtOther( tr.GameObject, tr.EndPosition, 1 );
	}

	protected override void Expire() => Detonate();

	/// <summary>
	/// A vehicle that isn't one of the game's, such as an aircraft of a workshop addon, only knows what a blast does near it. A shell that hits it, or a missile that goes
	/// off right beside it, does more than that: at least twice as much. The hollow charge of a rocket that somebody carries does as much as that of one on a vehicle.
	/// </summary>
	private protected void HurtOther( GameObject struck, Vector3 position, float share )
	{
		const float HollowCharge = 500;
		var piercing = (Piercing > 0 ? Piercing : Family == "rpgrocket" ? HollowCharge : 2 * Damage) * share;
		if ( piercing <= 0 || !struck.IsValid() || struck.Root is not { } root || root.GetComponent<Prop>() is not { } prop || !root.GetComponent<Rigidbody>().IsValid()
			|| root.GetComponent<IArmored>() is not null || !root.GetComponentInChildren<BaseChair>().IsValid() ) return;
		var hit = new DamageInfo( piercing, Attacker, GameObject ) { Position = position, Origin = WorldPosition };
		hit.Tags.Add( DamageTags.Crush );
		prop.OnDamage( hit );
	}

	/// <summary>Shakes the view of everyone near a blast, on the ground or off it. Every blast in the game shakes as hard as a view can.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	internal static void Shake( Vector3 position, float reach, float frequency, float duration ) =>
		ExplosionEffect.Shake( position, 16, reach, duration, true, frequency );

	private protected void Detonate()
	{
		Shake( WorldPosition, Radius * Tremor.Reach, Tremor.Frequency, Tremor.Duration );
		Blasts.Ignite( Scene, WorldPosition, IgniteRadius, Attacker, Weapon.IsValid() ? Weapon.GameObject : null );
		Explode( particle: Blasts.Particle( Scene, MountName, Family, WorldPosition ), rotation: Blasts.Facing( Scene, Family, WorldPosition, _surface ), sound: BlastSound ?? "BaseExplosionEffect.Sound" );
	}
}
