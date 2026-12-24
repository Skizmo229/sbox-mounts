namespace Source1.Mcv;

/// <summary>
/// The objects of a map that belong to single game modes: the flags of conquest and capture the flag, and the explosives and crates of
/// demolition. They are disabled until a setting shows them.
/// </summary>
[Title( "MCV Map Objectives" ), Category( "Source Engine" )]
public sealed class MapObjectives : Component
{
	[Group( "Military Conflict: Vietnam" )]
	[ConVar( "mcv_objective_flags", ConVarFlags.Saved | ConVarFlags.Replicated | ConVarFlags.Server | ConVarFlags.GameSetting,
		Help = "Show the flags of conquest and capture the flag points on Military Conflict: Vietnam maps. "
			+ "Conquest's can be captured, by soldiers too." )]
	public static bool ShowFlags { get; set; }

	[Group( "Military Conflict: Vietnam" )]
	[ConVar( "mcv_demolition_objects", ConVarFlags.Saved | ConVarFlags.Replicated | ConVarFlags.Server | ConVarFlags.GameSetting,
		Help = "Show the explosives and supply crates of the demolition mode on Military Conflict: Vietnam maps." )]
	public static bool ShowDemolition { get; set; }

	/// <summary>The map's flags, which mcv_objective_flags shows.</summary>
	[Property] public List<GameObject> FlagObjects { get; set; } = [];
	/// <summary>The map's explosives and crates, which mcv_demolition_objects shows.</summary>
	[Property] public List<GameObject> DemolitionObjects { get; set; } = [];

	protected override void OnUpdate()
	{
		Show( FlagObjects, ShowFlags );
		Show( DemolitionObjects, ShowDemolition );
	}

	private static void Show( List<GameObject> objects, bool shown )
	{
		foreach ( var item in objects )
			if ( item.IsValid() && item.Enabled != shown ) item.Enabled = shown;
	}
}
