namespace Source1.Mcv;

/// <summary>
/// The fire of a napalm strike. The number of flames and their range are those of the game's own inferno. How long a flame burns and how
/// much it hurts are CS:GO's.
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
