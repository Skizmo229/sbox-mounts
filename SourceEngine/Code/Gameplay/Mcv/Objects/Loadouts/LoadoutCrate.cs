namespace Source1.Mcv;

/// <summary>
/// A crate of rifles with a weapon on its lid. Whoever presses use on it can choose a class of soldier and the weapons to carry, out of
/// those that the game lets the class have. These replace any other weapons of the game that the player had.
/// </summary>
[Title( "MCV Loadout Crate" ), Category( "Source Engine" ), Icon( "inventory_2" )]
public sealed class LoadoutCrate : EquipmentStation
{
	private protected override IPressable.Tooltip Prompt =>
		new( $"{Army?.Title} Loadout", "inventory_2", "Choose a class and its weapons" );

	private protected override void ToggleMenu( PlayerController player ) => StationMenu.Toggle<LoadoutMenu>( this, player );

	/// <summary>Gives the player what they have chosen. The host checks it, so that nobody gets what their class can't have.</summary>
	/// <param name="loadoutJson">A <see cref="LoadoutChoice"/>.</param>
	[Rpc.Host]
	internal void Equip( GameObject source, string loadoutJson )
	{
		if ( GetValidCaller( source ) is not { } player || Armory.Create( Army ) is not { } armory
			|| LoadoutChoice.Parse( loadoutJson ) is not { } chosen ) return;
		_ = armory.Give( player, armory.MakeValid( chosen, Role ) );
		SupplyRules.PlaySound( "BaseCombatCharacter.AmmoPickup", WorldPosition );
	}

	/// <summary>One of the crates in the spawn menu.</summary>
	/// <param name="WeaponName">The script name of the weapon on the lid.</param>
	internal sealed record Kind( Army Army, string WeaponName, int Skin )
	{
		// The skins of the game's crate: bare wood, painted green, and wood with stencils in two languages.
		const int WoodSkin = 0;
		const int GreenSkin = 1;
		const int RussianSkin = 2;
		const int VietnameseSkin = 3;

		internal static readonly Kind[] All =
		[
			new( Army.Find( Loadouts.AmericanSection ), "weapon_m16a1", GreenSkin ),
			new( Army.Find( Loadouts.VietnameseSection ), "weapon_ak47", VietnameseSkin ),
			new( Army.Find( "WW2_US" ), "weapon_m1a1", GreenSkin ),
			new( Army.Find( "WW2_GER" ), "weapon_mp40", WoodSkin ),
			new( Army.Find( "WW2_SOV" ), "weapon_ppsh41", RussianSkin )
		];

		internal string PrefabName => $"loadout_{Army.Id.ToLowerInvariant()}";
		/// <summary>Made by <see cref="LoadoutCrateLoader"/>.</summary>
		internal string ModelPath => $"models/props_military/crate_a_{PrefabName}";
	}

	internal static EntityDefinition CreateDefinition( string mount, Kind kind ) =>
		new( mount, EntityKind.Building, kind.PrefabName, $"Loadout Crate: {kind.Army.Title}", kind.ModelPath, null )
		{
			Description = "Press use to choose a class and its weapons",
			Build = p =>
			{
				PlaceablePrefab.AddBody( p, p.Root );
				p.Root.AddComponent<LoadoutCrate>().ArmyId = kind.Army.Id;
				// From higher up, to see the weapon on the lid.
				(ThumbnailView.Item with { Pitch = 30 }).AddTo( p.Root );
			}
		};
}
