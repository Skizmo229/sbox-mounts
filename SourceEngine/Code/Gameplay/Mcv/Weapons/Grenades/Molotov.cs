namespace Source1.Mcv;

/// <summary>A thrown Molotov cocktail. It leaves CS:GO's fire where it breaks.</summary>
[Hide]
public sealed class Molotov : Csgo.FireGrenadeProjectile
{
	protected override string BounceSound => "HEGrenade.Bounce";

	protected override void OnEnabled()
	{
		base.OnEnabled();
		KillIcon.Attach( GameObject, Weapon );
	}

	protected override void OnLit( GroundFire fire ) => KillIcon.Copy( GameObject, fire.GameObject );
}
