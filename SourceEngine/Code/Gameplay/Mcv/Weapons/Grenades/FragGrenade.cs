namespace Source1.Mcv;

/// <summary>A thrown fragmentation or white phosphorus grenade.</summary>
[Hide]
public sealed class FragGrenade : ThrownGrenade
{
	/// <summary>Distance from the blast at which things catch fire. 0 for a fragmentation grenade.</summary>
	internal float IgniteRadius { get; set; }
	protected internal override BlastMode Blast => BlastMode.PropFalloff;

	protected override void Expire()
	{
		ExplosiveRound.ShakeScreens( WorldPosition, Radius * 2, 128, IgniteRadius > 0 ? 0.3f : 0.6f );
		BlastEffects.IgniteInRadius( Scene, WorldPosition, IgniteRadius, Attacker, Weapon.IsValid() ? Weapon.GameObject : null );
		if ( IgniteRadius > 0 )
			Explode( particle: "vietnam_explosion_m34grenade", rotation: BlastEffects.GetRotation( Scene, "m34grenade", WorldPosition ),
				sound: "M34GrenadeExplosionEffect.Sound" );
		else Explode( particle: BlastEffects.FindParticle( Scene, MountName, "handgrenade", WorldPosition ), sound: "BaseGrenade.Explode" );
	}
}
