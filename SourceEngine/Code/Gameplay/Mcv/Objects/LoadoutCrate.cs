namespace Source1.Mcv;

/// <summary>
/// A crate of rifles with a weapon on its lid. Whoever presses use on it can choose a class of soldier and the weapons to carry, out of
/// those that the game lets the class have. These replace any other weapons of the game that the player had.
/// </summary>
[Title( "MCV Loadout Crate" ), Category( "Source Engine" ), Icon( "inventory_2" )]
public sealed class LoadoutCrate : SoldierStand
{
	private protected override void Open( PlayerController player ) => StandMenu.Toggle<LoadoutMenu>( this, player );

	private protected override IPressable.Tooltip Prompt =>
		new( $"{Army?.Title} Loadout", "inventory_2", "Choose a class and its weapons" );

	/// <summary>
	/// Gives the player the weapons that they have chosen. The host checks the choice, so that nobody gets what their class can't have.
	/// </summary>
	/// <param name="arms">The chosen <see cref="Arms"/> in JSON.</param>
	[Rpc.Host]
	internal void Equip( GameObject source, string arms )
	{
		if ( Caller( source ) is not { } player || Armory.Of( Army ) is not { } armory || Arms.Read( arms ) is not { } chosen ) return;
		_ = armory.Give( player, armory.Fit( chosen, Role ) );
		Aid.PlaySound( "BaseCombatCharacter.AmmoPickup", WorldPosition );
	}

	/// <summary>One of the crates in the spawn menu.</summary>
	/// <param name="Weapon">The script name of the weapon on the lid.</param>
	/// <param name="Skin">The number of the crate's skin, which has its color and stencils.</param>
	internal sealed record Kind( Army Army, string Weapon, int Skin )
	{
		/// <summary>
		/// The crate's skins are bare wood, green, wood with Russian stencils and wood with Vietnamese ones.
		/// Both American armies have the green one.
		/// </summary>
		internal static readonly Kind[] All =
		[
			new( Army.Of( Loadouts.American ), "weapon_m16a1", 1 ),
			new( Army.Of( Loadouts.Vietnamese ), "weapon_ak47", 3 ),
			new( Army.Of( "WW2_US" ), "weapon_m1a1", 1 ),
			new( Army.Of( "WW2_GER" ), "weapon_mp40", 0 ),
			new( Army.Of( "WW2_SOV" ), "weapon_ppsh41", 2 )
		];

		/// <summary>The name of the crate's prefab.</summary>
		internal string Name => $"loadout_{Army.Id.ToLowerInvariant()}";
		/// <summary>The path of the model of the crate with the weapon on it, which the mount makes.</summary>
		internal string Model => $"models/props_military/crate_a_{Name}";
	}

	/// <summary>A crate for the spawn menu.</summary>
	internal static EntityDefinition Definition( string mount, Kind kind ) =>
		new( mount, EntityKind.Building, kind.Name, $"Loadout Crate: {kind.Army.Title}", kind.Model, null )
		{
			Description = "Press use to choose a class and its weapons",
			Build = p =>
			{
				p.Root.NetworkMode = NetworkMode.Object;
				p.Root.Tags.Add( "removable" );
				p.AddModel( p.Root );
				p.Model.Collider = p.Root.AddComponent<ModelCollider>();
				p.Root.AddComponent<LoadoutCrate>().Side = kind.Army.Id;
				// From higher up, to see the weapon on the lid
				(MenuPicture.Thing with { Pitch = 30 }).Set( p.Root );
			}
		};
}
