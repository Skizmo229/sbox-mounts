using Source1.Mcv;

namespace Source1.Valve;

/// <summary>Things of the game's objective modes to place by hand: crates of dynamite, and flags to capture.</summary>
public sealed partial class MilitaryConflictVietnam
{
	[Entities.Definitions]
	public static IEnumerable<EntityDefinition> Objectives()
	{
		const string mount = "mcv";
		// The two crates the game's maps hand dynamite out of.
		yield return DynamiteCrate.Definition( mount, "dynamite_crate", "Dynamite Crate", "models/props_military/crate_a_dynamite.mdl" );
		yield return DynamiteCrate.Definition( mount, "dynamite_crate_small", "Dynamite Crate (Small)", "models/props_military/crate_c_dynamite.mdl" );
		// The maps set skins 0 for the US, 1 for the Viet Cong and 2 for no one on both models.
		yield return CaptureFlag.Definition( mount, "capture_flag", "Capture Flag", "models/entities/flag_tripod.mdl", (0, 1, 2) );
		yield return CaptureFlag.Definition( mount, "capture_flag_pole", "Capture Flag (Pole)", "models/entities/flag_stick.mdl", (0, 1, 2) );
	}
}
