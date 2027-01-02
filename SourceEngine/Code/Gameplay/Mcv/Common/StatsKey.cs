namespace Source1.Mcv;

/// <summary>
/// The key that opens and closes the facts about the vehicle that the player is in, or else about the weapon in their hands.
/// </summary>
public static class StatsKey
{
	[Title( "Key For Weapon And Vehicle Stats" ), Group( "Military Conflict: Vietnam" )]
	[ConVar( "mcv_stats_key", ConVarFlags.Saved,
		Help = "The key that opens and closes the facts about Military Conflict: Vietnam's weapon in your hands, or the vehicle you are in." )]
	public static string Key { get; set; } = "I";

	internal static bool IsPressed => !string.IsNullOrEmpty( Key ) && Input.Keyboard.Pressed( Key );

	/// <summary>The key as the player reads it.</summary>
	internal static string Label => Key?.ToUpperInvariant() ?? "";
}
