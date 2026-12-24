using Source1.Mcv;

namespace Source1.Mcv;

/// <summary>Things to place by hand: the crates of dynamite and flags of the game's objective modes, lockers of uniforms, and crates of weapons.</summary>
public sealed partial class MilitaryConflictVietnam
{
	partial void AddObjectModels( MountContext context )
	{
		if ( GetContentPath( LoadoutCrateLoader.Crate ) is null ) return;
		foreach ( var kind in LoadoutCrate.Kind.All )
			context.Add( ResourceType.Model, kind.Model, new LoadoutCrateLoader( kind ) { Flags = ResourceFlags.DeveloperOnly } );
	}

	[Entities.Definitions]
	public static IEnumerable<EntityDefinition> Objectives()
	{
		if ( !Gameplay.Objects ) yield break;
		const string mount = "mcv";
		// The two crates the game's maps hand dynamite out of.
		yield return DynamiteCrate.Definition( mount, "dynamite_crate", "Dynamite Crate", "models/props_military/crate_a_dynamite.mdl" );
		yield return DynamiteCrate.Definition( mount, "dynamite_crate_small", "Dynamite Crate (Small)", "models/props_military/crate_c_dynamite.mdl" );
		// The maps set skins 0 for the US, 1 for the Viet Cong and 2 for no one on both models.
		yield return CaptureFlag.Definition( mount, "capture_flag", "Capture Flag", "models/entities/flag_tripod.mdl", (0, 1, 2) );
		yield return CaptureFlag.Definition( mount, "capture_flag_pole", "Capture Flag (Pole)", "models/entities/flag_stick.mdl", (0, 1, 2) );
		foreach ( var army in Army.All ) yield return UniformLocker.Definition( mount, army, SoldierPicture.ModelOf( army, army.IsOlder ? null : Loadouts.Roles[0] ) );
		foreach ( var kind in LoadoutCrate.Kind.All ) yield return LoadoutCrate.Definition( mount, kind );
	}
}
