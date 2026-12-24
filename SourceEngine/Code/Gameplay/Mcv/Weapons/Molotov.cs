namespace Source1.Mcv;

/// <summary>A Molotov cocktail in the air, which leaves a fire where it breaks.</summary>
[Hide]
public sealed class Molotov : Csgo.FireGrenadeProjectile
{
	protected override string BounceSound => "HEGrenade.Bounce";

	protected override void OnEnabled()
	{
		base.OnEnabled();
		KillIcon.Give( GameObject, Weapon );
	}

	protected override void OnLit( GroundFire fire ) => KillIcon.Pass( GameObject, fire.GameObject );
}
