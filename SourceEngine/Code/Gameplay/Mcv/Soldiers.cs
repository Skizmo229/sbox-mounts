using System;

namespace Source1.Mcv;

/// <summary>
/// The soldiers' names, voices and arms, as the game's resource/vietnam_teams.txt pairs them. Every pair of arms has uniforms for
/// skins, in the order of the soldiers' own, and the same choices of sleeves and gloves.
/// </summary>
internal static class Soldiers
{
	const string Folder = "models/weapons/v_hands/v_hands_";
	internal const string American = Folder + "us1.mdl";
	internal const string Vietnamese = Folder + "vcs.mdl";

	/// <summary>A pair of arms, the skin that goes with the soldier's first, and whether a soldier without a choice of sleeves has short ones.</summary>
	readonly record struct Arms( string Model, int FirstSkin = 0, bool ShortSleeves = false );

	static readonly Dictionary<string, Arms> Pairs = new( StringComparer.OrdinalIgnoreCase )
	{
		["soldier_us_head01"] = new( "us1" ), ["soldier_us_head02"] = new( "us2" ), ["soldier_us_head03"] = new( "us3" ),
		["soldier_us_head04"] = new( "us1" ), ["soldier_us_head05"] = new( "us3" ),
		["soldier_vc_head01"] = new( "vcs" ), ["soldier_vc_head02"] = new( "vcl" ), ["soldier_vc_head03"] = new( "vcf_test" ),
		// One pair serves every army, with a uniform for each.
		["soldier_ww2_ger_head01"] = new( "ww2" ), ["soldier_ww2_usa_head01"] = new( "ww2", 1 ), ["soldier_ww2_sov_head01"] = new( "ww2", 2 ),
		// The older classes share arms whose skins are the uniforms over again for each of three skin tones.
		["us_assault"] = new( "uss", 0, true ), ["us_radioman"] = new( "uss", 0, true ), ["us_gunner"] = new( "uss", 5, true ),
		["us_medic"] = new( "usl", 5 ), ["us_engineer"] = new( "usl", 10 ), ["us_sniper"] = new( "usl", 10 ),
		["vc_assault"] = new( "vcs", 0, true ), ["vc_gunner"] = new( "vcs", 0, true ), ["vc_radioman"] = new( "vcs", 0, true ),
		["vc_medic"] = new( "vcl" ), ["vc_medic2"] = new( "vcl" ), ["vc_engineer"] = new( "vcl" ), ["vc_sniper"] = new( "vcl" )
	};

	static Arms? Of( Model soldier )
	{
		const string extension = ".mdl.vmdl";
		return System.IO.Path.GetFileName( soldier?.Name ) is { } file && file.EndsWith( extension, StringComparison.OrdinalIgnoreCase )
			&& Pairs.TryGetValue( file[..^extension.Length], out var arms ) ? arms : null;
	}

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

	internal static void SetSkin( SkinnedModelRenderer renderer, int skin )
	{
		var groups = Enumerable.Range( 0, renderer.Model.MaterialGroupCount ).Select( renderer.Model.GetMaterialGroupName ).ToArray();
		renderer.MaterialGroup = groups.Contains( $"Skin {skin}" ) ? $"Skin {skin}" : groups.FirstOrDefault();
	}

	/// <summary>The arms of whoever wears this model, or null for anyone but a soldier of the game's.</summary>
	internal static string ArmsOf( Model soldier ) => Of( soldier ) is { } arms ? $"{Folder}{arms.Model}.mdl" : null;

	/// <summary>Puts a soldier's uniform and gloves on their arms.</summary>
	internal static void Dress( SkinnedModelRenderer arms, SkinnedModelRenderer soldier )
	{
		var pair = Of( soldier?.Model );
		var skin = 0;
		if ( pair is { } worn )
		{
			if ( soldier.MaterialGroup?.StartsWith( "Skin ", StringComparison.Ordinal ) == true ) int.TryParse( soldier.MaterialGroup.AsSpan( "Skin ".Length ), out skin );
			skin += worn.FirstSkin;
		}
		SetSkin( arms, skin );
		Choose( "cloth_top", pair?.ShortSleeves == true ? 1 : 0 );
		Choose( "gloves", 0 );

		void Choose( string part, int otherwise )
		{
			if ( arms.Model.Parts.Get( part ) is not null )
				arms.SetBodyGroup( part, pair is not null && SoldierParts.Find( soldier.Model, part ) is { } worn ? soldier.GetBodyGroup( worn.Index ) : otherwise );
		}
	}
}
