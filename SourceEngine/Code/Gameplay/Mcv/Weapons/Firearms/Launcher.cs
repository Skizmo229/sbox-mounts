namespace Source1.Mcv;

/// <summary>
/// A weapon that fires rounds that fly: a rocket launcher, grenade launcher, rifle grenade, crossbow or flare gun. It aims and reloads like
/// other guns.
/// </summary>
public sealed class Launcher : Firearm
{
	public enum RoundTypes { Explosive, Bolt, Flare }
	/// <summary>The kind of round that the launcher fires.</summary>
	[Property] public RoundTypes Round { get; set; }

	public override void PrimaryAttack() => FireRound( Round );

	/// <summary>
	/// The round's model, loaded when a player takes the launcher in hand. Otherwise it would only load once a round is drawn, and that
	/// takes about as long as a rocket flies: the first rocket of a session would be invisible.
	/// </summary>
	Model _roundModel;

	protected override void OnEquipped()
	{
		base.OnEquipped();
		if ( _roundModel is null && !string.IsNullOrEmpty( RoundModel ) && !Application.IsDedicatedServer
			&& MountContent.OfWeapon( this ) is { } mount )
			_ = LoadRoundModel( $"mount://{mount}/{RoundModel}.vmdl" );
	}

	async Task LoadRoundModel( string path ) => _roundModel = await ModelLoader.LoadAsync( path );
}
