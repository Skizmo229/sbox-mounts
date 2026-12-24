namespace Source1.Mcv;

/// <summary>
/// What a map holds for single game modes: the flags of conquest and capture the flag, and the explosives and crates of
/// demolition. They stay hidden, without collision, until their setting asks for them.
/// </summary>
[Title( "MCV Map Objectives" ), Category( "Source Engine" )]
public sealed class MapObjectives : Component
{
	[Group( "Military Conflict: Vietnam" )]
	[ConVar( "mcv_objective_flags", ConVarFlags.Saved | ConVarFlags.Replicated | ConVarFlags.Server | ConVarFlags.GameSetting,
		Help = "Show the flags of conquest and capture the flag points on Military Conflict: Vietnam maps. Conquest's can be captured, by soldiers too." )]
	public static bool ShowFlags { get; set; }

	[Group( "Military Conflict: Vietnam" )]
	[ConVar( "mcv_demolition_objects", ConVarFlags.Saved | ConVarFlags.Replicated | ConVarFlags.Server | ConVarFlags.GameSetting,
		Help = "Show the explosives and supply crates of the demolition mode on Military Conflict: Vietnam maps." )]
	public static bool ShowDemolition { get; set; }

	[Property] public List<GameObject> FlagObjects { get; set; } = [];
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
