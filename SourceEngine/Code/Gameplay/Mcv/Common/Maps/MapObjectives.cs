namespace Source1.Mcv;

/// <summary>
/// Hides a map's objects that belong to single game modes until a setting shows them: the flags of conquest and capture the flag, and the
/// explosives and crates of demolition.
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

	/// <summary>What mcv_objective_flags shows.</summary>
	[Property] public List<GameObject> FlagObjects { get; set; } = [];
	/// <summary>What mcv_demolition_objects shows: explosives and crates.</summary>
	[Property] public List<GameObject> DemolitionObjects { get; set; } = [];

	protected override void OnUpdate()
	{
		SetEnabled( FlagObjects, ShowFlags );
		SetEnabled( DemolitionObjects, ShowDemolition );
	}

	private static void SetEnabled( List<GameObject> objects, bool enabled )
	{
		foreach ( var item in objects )
			if ( item.IsValid() && item.Enabled != enabled ) item.Enabled = enabled;
	}
}
