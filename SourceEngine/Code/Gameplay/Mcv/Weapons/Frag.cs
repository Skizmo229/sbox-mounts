namespace Source1.Mcv;

/// <summary>A hand grenade that explodes. White phosphorus grenades also set things on fire.</summary>
[Hide]
public sealed class Frag : Thrown
{
	/// <summary>How far from the blast things catch fire, in units. 0 for a grenade that sets nothing on fire.</summary>
	internal float IgniteRadius { get; set; }
	protected internal override BlastMode Blast => BlastMode.PropFalloff;

	protected override void Expire()
	{
		ExplosiveRound.Shake( WorldPosition, Radius * 2, 128, IgniteRadius > 0 ? 0.3f : 0.6f );
		Blasts.Ignite( Scene, WorldPosition, IgniteRadius, Attacker, Weapon.IsValid() ? Weapon.GameObject : null );
		if ( IgniteRadius > 0 )
			Explode( particle: "vietnam_explosion_m34grenade", rotation: Blasts.Facing( Scene, "m34grenade", WorldPosition ),
				sound: "M34GrenadeExplosionEffect.Sound" );
		else Explode( particle: Blasts.Particle( Scene, MountName, "handgrenade", WorldPosition ), sound: "BaseGrenade.Explode" );
	}
}
