namespace Source1.Mcv;

// The objects to place by hand: crates of dynamite, flags to capture, lockers with uniforms, and crates with weapons.
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>Registers the lockers with a soldier beside them, for the spawn menu's pictures, and the loadout crates.</summary>
	partial void AddObjectModels( MountContext context )
	{
		foreach ( var army in Army.All )
		{
			// The assault soldier comes first, and stands for the armies that have more than one kind.
			var figure = SoldierPicture.All.First( soldier => soldier.Army == army );
			var loader = new UniformLocker.ThumbnailModelLoader( figure ) { Flags = ResourceFlags.DeveloperOnly };
			context.Add( ResourceType.Model, UniformLocker.GetThumbnailModelPath( army ), loader );
		}
		if ( GetContentPath( LoadoutCrateLoader.CrateModelPath ) is null ) return;
		foreach ( var kind in LoadoutCrate.Kind.All )
			context.Add( ResourceType.Model, kind.ModelPath, new LoadoutCrateLoader( kind ) { Flags = ResourceFlags.DeveloperOnly } );
	}

	[Entities.Definitions]
	public static IEnumerable<EntityDefinition> PlaceableObjects()
	{
		if ( !Gameplay.Objects ) yield break;
		const string mount = McvMount.Ident;
		// The two crates that the game's maps have dynamite in.
		yield return DynamiteCrate.CreateDefinition( mount, "dynamite_crate", "Dynamite Crate",
			"models/props_military/crate_a_dynamite.mdl" );
		yield return DynamiteCrate.CreateDefinition( mount, "dynamite_crate_small", "Dynamite Crate (Small)",
			"models/props_military/crate_c_dynamite.mdl" );
		yield return CaptureFlag.CreateDefinition( mount, "capture_flag", "Capture Flag", "models/entities/flag_tripod.mdl" );
		yield return CaptureFlag.CreateDefinition( mount, "capture_flag_pole", "Capture Flag (Pole)", "models/entities/flag_stick.mdl" );
		foreach ( var army in Army.All ) yield return UniformLocker.CreateDefinition( mount, army );
		foreach ( var kind in LoadoutCrate.Kind.All ) yield return LoadoutCrate.CreateDefinition( mount, kind );
	}

	partial void AddObjectPages( List<SpawnPage> pages )
	{
		var objectsByPrefix = PlaceableObjects().ToLookup( entity => entity.Name.Split( '_' )[0] );
		pages.Add( new( "objects", "Supplies and Objects", "Supplies, uniforms, loadouts, flags and dynamite", "inventory_2",
		[
			CreateSection( "Supplies", CreateSupplyBoxes() ),
			CreateSectionWithoutLabels( "Uniform Lockers", objectsByPrefix["uniforms"] ),
			CreateSectionWithoutLabels( "Loadout Crates", objectsByPrefix["loadout"] ),
			CreateSection( "Flags", objectsByPrefix["capture"] ),
			CreateSection( "Dynamite", objectsByPrefix["dynamite"] )
		] ) );
	}

	/// <summary>One of the game's English texts, such as "hair_hair", or null.</summary>
	internal string Localize( string token ) => WeaponFacts?.GetText( token )?.Trim();
}
