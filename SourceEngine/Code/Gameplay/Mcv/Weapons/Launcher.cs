namespace Source1.Mcv;

/// <summary>
/// A weapon that fires a round that flies: a rocket launcher, a grenade launcher, a rifle grenade, a crossbow or a flare gun. It aims and
/// reloads as guns do.
/// </summary>
public sealed class Launcher : Firearm
{
	/// <summary>What kinds of round there are.</summary>
	public enum RoundTypes { Explosive, Bolt, Flare }
	/// <summary>What the launcher fires.</summary>
	[Property] public RoundTypes Round { get; set; }

	public override void PrimaryAttack() => FireRound( Round );

	/// <summary>
	/// The model of the round, kept here once it has loaded. By itself, a model only loads when something with it is drawn for the first
	/// time, and that takes about as long as a rocket flies: the first rocket of a session would cross the map unseen. So the model loads
	/// when the player takes the launcher in hand.
	/// </summary>
	Model _round;

	protected override void OnEquipped()
	{
		base.OnEquipped();
		if ( _round is null && !string.IsNullOrEmpty( RoundModel ) && !Application.IsDedicatedServer
			&& MountContent.OfWeapon( this ) is { } mount )
			_ = KeepRound( $"mount://{mount}/{RoundModel}.vmdl" );
	}

	async Task KeepRound( string path ) => _round = await ModelLoader.LoadAsync( path );
}
