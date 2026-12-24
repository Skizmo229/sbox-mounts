using System;

namespace Source1.Mcv;

/// <summary>
/// The soldiers' names and voices, as the game's resource/vietnam_teams.txt pairs them.
/// </summary>
internal static class Soldiers
{
	const string Bodies = "models/player/";
	internal static readonly string[] Americans = [Bodies + "soldier_us_head01.mdl", Bodies + "soldier_us_head02.mdl", Bodies + "soldier_us_head03.mdl", Bodies + "soldier_us_head04.mdl"];
	internal static readonly string[] VietCong = [Bodies + "soldier_vc_head01.mdl", Bodies + "soldier_vc_head02.mdl", Bodies + "soldier_vc_head03.mdl"];

	/// <summary>The name the game's clothing rules know a soldier by, such as american01.</summary>
	internal static string CharacterOf( string model ) => Array.IndexOf( Americans, model ) is >= 0 and var us ? $"american0{us + 1}"
		: Array.IndexOf( VietCong, model ) is >= 0 and var vc ? $"vietnamese0{vc + 1}" : "";

	/// <summary>The prefix of a soldier's voice lines.</summary>
	internal static string VoiceOf( string model ) => CharacterOf( model ) switch
	{
		"american02" => "American_Black",
		"american03" => "American_Vietnamese",
		"american04" => "American_Australian",
		"vietnamese01" => "Vietnamese_Southern",
		"vietnamese02" => "Vietnamese_Northern",
		"vietnamese03" => "Vietnamese_Female",
		_ => "American_White"
	};

	internal static bool IsHelmet( string hat ) => hat is not null && (hat.StartsWith( "hat_helmet", StringComparison.OrdinalIgnoreCase )
		|| hat.StartsWith( "hat_brp", StringComparison.OrdinalIgnoreCase ) || hat.StartsWith( "hat_nva", StringComparison.OrdinalIgnoreCase ));
}
