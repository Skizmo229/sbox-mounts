using Source1.Mcv;

namespace Source1.Mcv;

/// <summary>
/// The things to place by hand: crates of dynamite, flags to capture, lockers with uniforms, and crates with weapons. This
/// file registers them with the spawn menu.
/// </summary>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>
	/// Registers the models of the loadout crates, which the spawn menu's pictures and the crates themselves use, and those of the
	/// pictures of the lockers.
	/// </summary>
	partial void AddObjectModels( MountContext context )
	{
		foreach ( var army in Army.All )
		{
			// The assault soldier stands for the armies that have more than one kind.
			var who = SoldierPicture.All.First( soldier => soldier.Army == army );
			var loader = new UniformLocker.PictureLoader( who ) { Flags = ResourceFlags.DeveloperOnly };
			context.Add( ResourceType.Model, UniformLocker.PictureOf( army ), loader );
		}
		if ( GetContentPath( LoadoutCrateLoader.Crate ) is null ) return;
		foreach ( var kind in LoadoutCrate.Kind.All )
			context.Add( ResourceType.Model, kind.Model, new LoadoutCrateLoader( kind ) { Flags = ResourceFlags.DeveloperOnly } );
	}

	/// <summary>Everything that players can place, for the spawn menu.</summary>
	[Entities.Definitions]
	public static IEnumerable<EntityDefinition> Objectives()
	{
		if ( !Gameplay.Objects ) yield break;
		const string mount = "mcv";
		// The two crates that the game's maps have dynamite in.
		yield return DynamiteCrate.Definition( mount, "dynamite_crate", "Dynamite Crate", "models/props_military/crate_a_dynamite.mdl" );
		yield return DynamiteCrate.Definition( mount, "dynamite_crate_small", "Dynamite Crate (Small)",
			"models/props_military/crate_c_dynamite.mdl" );
		// Both models have the skins of the maps' flags: 0 for the US, 1 for the Viet Cong and 2 for no one.
		yield return CaptureFlag.Definition( mount, "capture_flag", "Capture Flag", "models/entities/flag_tripod.mdl", (0, 1, 2) );
		yield return CaptureFlag.Definition( mount, "capture_flag_pole", "Capture Flag (Pole)",
			"models/entities/flag_stick.mdl", (0, 1, 2) );
		foreach ( var army in Army.All )
			yield return UniformLocker.Definition( mount, army );
		foreach ( var kind in LoadoutCrate.Kind.All ) yield return LoadoutCrate.Definition( mount, kind );
	}

	partial void ListObjects( List<SpawnPage> pages )
	{
		var placed = Objectives().ToLookup( entity => entity.Name.Split( '_' )[0] );
		pages.Add( new( "objects", "Supplies and Objects", "Supplies, uniforms, loadouts, flags and dynamite", "inventory_2",
		[
			Section( "Supplies", SupplyBoxes() ),
			SectionWithoutLabels( "Uniform Lockers", placed["uniforms"] ),
			SectionWithoutLabels( "Loadout Crates", placed["loadout"] ),
			Section( "Flags", placed["capture"] ),
			Section( "Dynamite", placed["dynamite"] )
		] ) );
	}
}
