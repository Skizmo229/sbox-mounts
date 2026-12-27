using System;

namespace Source1.Mcv;

/// <summary>
/// The models of the soldiers of the Vietnam War, with their names and voices as in the game's file resource/vietnam_teams.txt.
/// </summary>
internal static class SoldierModels
{
	const string Folder = "models/player/";
	internal static readonly string[] Americans =
	[
		Folder + "soldier_us_head01.mdl", Folder + "soldier_us_head02.mdl",
		Folder + "soldier_us_head03.mdl", Folder + "soldier_us_head04.mdl"
	];
	internal static readonly string[] VietCong =
	[
		Folder + "soldier_vc_head01.mdl", Folder + "soldier_vc_head02.mdl", Folder + "soldier_vc_head03.mdl"
	];

	/// <summary>The name of a model in the game's rules on clothes, such as american01. Empty for any other model.</summary>
	internal static string GetCharacter( string model ) =>
		Array.IndexOf( Americans, model ) is >= 0 and var american ? $"american0{american + 1}"
		: Array.IndexOf( VietCong, model ) is >= 0 and var vietnamese ? $"vietnamese0{vietnamese + 1}"
		: "";

	internal static string GetVoicePrefix( string model ) => GetCharacter( model ) switch
	{
		"american02" => "American_Black",
		"american03" => "American_Vietnamese",
		"american04" => "American_Australian",
		"vietnamese01" => "Vietnamese_Southern",
		"vietnamese02" => "Vietnamese_Northern",
		"vietnamese03" => "Vietnamese_Female",
		_ => "American_White"
	};

	/// <summary>Whether a hat is a helmet. Anything softer would show through a gas mask.</summary>
	internal static bool FitsGasMask( string hat ) => hat is not null
		&& (hat.StartsWith( "hat_helmet", StringComparison.OrdinalIgnoreCase )
			|| hat.StartsWith( "hat_brp", StringComparison.OrdinalIgnoreCase )
			|| hat.StartsWith( "hat_nva", StringComparison.OrdinalIgnoreCase ));
}
