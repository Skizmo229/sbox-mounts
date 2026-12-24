namespace Source1.Mcv;

/// <summary>
/// The fire that a napalm strike leaves. It has the numbers of the game's own inferno: 48 to 64 flames that spread over the 384 units of
/// the strike. How long each flame burns and how hard it hurts are from CS:GO's inferno instead.
/// </summary>
[Hide]
public sealed class NapalmFire : GroundFire
{
	readonly int _flames = Game.Random.Int( 48, 64 );
	protected override int MaxFlames => _flames;
	protected override float Spacing => 42;
	protected override float Lifetime => 7;
	protected override float MaxRange => 384;
	protected override float SpreadDuration => 5;
	protected override float BurnDamage( GameObject target ) => 10;
}
