namespace Source1.Mcv;

/// <summary>
/// A crate of rifles with one on its lid. Whoever presses use on it chooses a class of soldier and the weapons to carry, from those that the game
/// lets the class have. They take the place of any others of the game that the player had.
/// </summary>
[Title( "MCV Loadout Crate" ), Category( "Source Engine" ), Icon( "inventory_2" )]
public sealed class LoadoutCrate : SoldierStand
{
	private protected override void Open( PlayerController player ) => StandMenu.Toggle<LoadoutMenu>( this, player );

	private protected override IPressable.Tooltip Prompt => new( $"{Army?.Title} Loadout", "inventory_2", "Choose a class and its weapons" );

	[Rpc.Host]
	internal void Equip( GameObject source, string arms )
	{
		if ( Caller( source ) is not { } player || Armory.Of( Army ) is not { } armory || Arms.Read( arms ) is not { } chosen ) return;
		_ = armory.Give( player, armory.Fit( chosen, Role ) );
		Aid.PlaySound( "BaseCombatCharacter.AmmoPickup", WorldPosition );
	}

	/// <param name="weapon">The one on its lid.</param>
	/// <param name="skin">How the crate is painted and stenciled.</param>
	internal sealed record Kind( Army Army, string Weapon, int Skin )
	{
		/// <summary>The crate comes in bare wood, in green, and with Russian and with Vietnamese stencils. Both American armies have the green one.</summary>
		internal static readonly Kind[] All =
		[
			new( Army.Of( Loadouts.American ), "weapon_m16a1", 1 ), new( Army.Of( Loadouts.Vietnamese ), "weapon_ak47", 3 ),
			new( Army.Of( "WW2_US" ), "weapon_m1a1", 1 ), new( Army.Of( "WW2_GER" ), "weapon_mp40", 0 ), new( Army.Of( "WW2_SOV" ), "weapon_ppsh41", 2 )
		];

		internal string Name => $"loadout_{Army.Id.ToLowerInvariant()}";
		/// <summary>The model of both, which the mount puts together.</summary>
		internal string Model => $"models/props_military/crate_a_{Name}";
	}

	internal static EntityDefinition Definition( string mount, Kind kind ) =>
		new( mount, EntityKind.Building, kind.Name, $"{kind.Army.Title} Loadout Crate", kind.Model, null )
		{
			Description = "Press use to choose a class and its weapons",
			Build = p =>
			{
				p.Root.NetworkMode = NetworkMode.Object;
				p.Root.Tags.Add( "removable" );
				p.AddModel( p.Root );
				p.Model.Collider = p.Root.AddComponent<ModelCollider>();
				p.Root.AddComponent<LoadoutCrate>().Side = kind.Army.Id;
			}
		};
}
