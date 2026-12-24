using System;

namespace Source1.Mcv;

/// <summary>
/// The arms that each of the game's soldiers has in their own view, as the game's resource/vietnam_teams.txt pairs them. Every pair of arms
/// has one skin for each uniform, in the order of the soldiers' own skins, and the same choices of sleeves and gloves.
/// </summary>
internal static class SoldierHands
{
	const string Folder = "models/weapons/v_hands/v_hands_";
	/// <summary>The arms for a player who isn't one of the game's soldiers, with an American and with a Vietnamese weapon.</summary>
	internal const string American = Folder + "us1.mdl";
	internal const string Vietnamese = Folder + "vcs.mdl";

	/// <summary>A pair of arms.</summary>
	/// <param name="Model">The end of the name of the arms' model.</param>
	/// <param name="FirstSkin">The skin of the arms that goes with the soldier's first skin.</param>
	/// <param name="ShortSleeves">Whether the arms have short sleeves for a soldier whose own model has no choice of sleeves.</param>
	readonly record struct Arms( string Model, int FirstSkin = 0, bool ShortSleeves = false );

	/// <summary>The arms by the name of the soldier's model.</summary>
	static readonly Dictionary<string, Arms> Pairs = new( StringComparer.OrdinalIgnoreCase )
	{
		["soldier_us_head01"] = new( "us1" ), ["soldier_us_head02"] = new( "us2" ), ["soldier_us_head03"] = new( "us3" ),
		["soldier_us_head04"] = new( "us1" ), ["soldier_us_head05"] = new( "us3" ),
		["soldier_vc_head01"] = new( "vcs" ), ["soldier_vc_head02"] = new( "vcl" ), ["soldier_vc_head03"] = new( "vcf_test" ),
		// One pair of arms serves all three armies, with a uniform for each.
		["soldier_ww2_ger_head01"] = new( "ww2" ), ["soldier_ww2_usa_head01"] = new( "ww2", 1 ), ["soldier_ww2_sov_head01"] = new( "ww2", 2 ),
		// The older models of the classes share arms. Their skins are all uniforms with a first skin tone, then all with a second and a
		// third.
		["us_assault"] = new( "uss", 0, true ), ["us_radioman"] = new( "uss", 0, true ), ["us_gunner"] = new( "uss", 5, true ),
		["us_medic"] = new( "usl", 5 ), ["us_engineer"] = new( "usl", 10 ), ["us_sniper"] = new( "usl", 10 ),
		["vc_assault"] = new( "vcs", 0, true ), ["vc_gunner"] = new( "vcs", 0, true ), ["vc_radioman"] = new( "vcs", 0, true ),
		["vc_medic"] = new( "vcl" ), ["vc_medic2"] = new( "vcl" ), ["vc_engineer"] = new( "vcl" ), ["vc_sniper"] = new( "vcl" )
	};

	/// <summary>The arms of a soldier's model, or null for any other model.</summary>
	static Arms? Of( Model soldier )
	{
		const string extension = ".mdl.vmdl";
		if ( System.IO.Path.GetFileName( soldier?.Name ) is not { } file ) return null;
		if ( !file.EndsWith( extension, StringComparison.OrdinalIgnoreCase ) ) return null;
		return Pairs.TryGetValue( file[..^extension.Length], out var arms ) ? arms : null;
	}

	/// <summary>The path of the arms for a soldier's model, or null for any other model.</summary>
	internal static string ArmsOf( Model soldier ) => Of( soldier ) is { } arms ? $"{Folder}{arms.Model}.mdl" : null;

	/// <summary>Gives the arms the uniform, the sleeves and the gloves of a soldier.</summary>
	/// <param name="arms">The renderer of the arms.</param>
	/// <param name="soldier">The renderer of the soldier's body, or of any other body.</param>
	internal static void Dress( SkinnedModelRenderer arms, SkinnedModelRenderer soldier )
	{
		var pair = Of( soldier?.Model );
		var skin = 0;
		if ( pair is { } worn )
		{
			const string prefix = "Skin ";
			if ( soldier.MaterialGroup?.StartsWith( prefix, StringComparison.Ordinal ) == true )
				int.TryParse( soldier.MaterialGroup.AsSpan( prefix.Length ), out skin );
			skin += worn.FirstSkin;
		}
		SoldierParts.SetSkin( arms, skin );
		Choose( "cloth_top", pair?.ShortSleeves == true ? 1 : 0 );
		Choose( "gloves", 0 );

		// Sets a part of the arms to the choice that the soldier's own model has for it, or else to a choice of its own.
		void Choose( string part, int otherwise )
		{
			if ( arms.Model.Parts.Get( part ) is null ) return;
			var worn = pair is null ? null : SoldierParts.Find( soldier.Model, part );
			arms.SetBodyGroup( part, worn is not null ? soldier.GetBodyGroup( worn.Index ) : otherwise );
		}
	}
}
