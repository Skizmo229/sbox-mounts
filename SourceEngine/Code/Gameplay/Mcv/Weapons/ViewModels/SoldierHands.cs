using System;

namespace Source1.Mcv;

/// <summary>
/// The first-person arms of each of the game's soldiers, as resource/vietnam_teams.txt pairs them. Every pair of arms has a skin for each
/// uniform, in the order of the soldiers' own skins, and the same choices of sleeves and gloves.
/// </summary>
internal static class SoldierHands
{
	const string Folder = "models/weapons/v_hands/v_hands_";
	/// <summary>For a player who isn't one of the game's soldiers, with an American weapon.</summary>
	internal const string American = Folder + "us1.mdl";
	/// <summary>The same with a Vietnamese weapon.</summary>
	internal const string Vietnamese = Folder + "vcs.mdl";

	/// <param name="ModelSuffix">End of the name of the arms' model.</param>
	/// <param name="FirstSkin">Skin of the arms that goes with the soldier's first skin.</param>
	/// <param name="ShortSleeves">For a soldier whose own model has no choice of sleeves.</param>
	readonly record struct Arms( string ModelSuffix, int FirstSkin = 0, bool ShortSleeves = false );

	/// <summary>By the name of the soldier's model.</summary>
	static readonly Dictionary<string, Arms> ArmsBySoldier = new( StringComparer.OrdinalIgnoreCase )
	{
		["soldier_us_head01"] = new( "us1" ),
		["soldier_us_head02"] = new( "us2" ),
		["soldier_us_head03"] = new( "us3" ),
		["soldier_us_head04"] = new( "us1" ),
		["soldier_us_head05"] = new( "us3" ),
		["soldier_vc_head01"] = new( "vcs" ),
		["soldier_vc_head02"] = new( "vcl" ),
		["soldier_vc_head03"] = new( "vcf_test" ),
		// One pair of arms with a uniform for each army
		["soldier_ww2_ger_head01"] = new( "ww2" ),
		["soldier_ww2_usa_head01"] = new( "ww2", 1 ),
		["soldier_ww2_sov_head01"] = new( "ww2", 2 ),
		// The older models of the classes share arms, whose skins are all uniforms with a first skin tone, then with a second and a third.
		["us_assault"] = new( "uss", 0, true ),
		["us_radioman"] = new( "uss", 0, true ),
		["us_gunner"] = new( "uss", 5, true ),
		["us_medic"] = new( "usl", 5 ),
		["us_engineer"] = new( "usl", 10 ),
		["us_sniper"] = new( "usl", 10 ),
		["vc_assault"] = new( "vcs", 0, true ),
		["vc_gunner"] = new( "vcs", 0, true ),
		["vc_radioman"] = new( "vcs", 0, true ),
		["vc_medic"] = new( "vcl" ),
		["vc_medic2"] = new( "vcl" ),
		["vc_engineer"] = new( "vcl" ),
		["vc_sniper"] = new( "vcl" )
	};

	/// <summary>Null for a model that isn't one of the game's soldiers.</summary>
	static Arms? Find( Model soldier )
	{
		const string extension = ".mdl.vmdl";
		if ( System.IO.Path.GetFileName( soldier?.Name ) is not { } file ) return null;
		if ( !file.EndsWith( extension, StringComparison.OrdinalIgnoreCase ) ) return null;
		return ArmsBySoldier.TryGetValue( file[..^extension.Length], out var arms ) ? arms : null;
	}

	/// <summary>Path of the arms for a soldier's model, or null for any other model.</summary>
	internal static string FindArmsModel( Model soldier ) => Find( soldier ) is { } arms ? $"{Folder}{arms.ModelSuffix}.mdl" : null;

	/// <summary>Gives the arms the uniform, sleeves and gloves of the body they belong to, which needn't be a soldier's.</summary>
	internal static void ApplyUniform( SkinnedModelRenderer arms, SkinnedModelRenderer soldier )
	{
		var pair = Find( soldier?.Model );
		var skin = 0;
		if ( pair is { } worn )
		{
			ModelSkins.TryParse( soldier.MaterialGroup, out skin );
			skin += worn.FirstSkin;
		}
		ModelSkins.Set( arms, skin );
		SetPart( "cloth_top", pair?.ShortSleeves == true ? 1 : 0 );
		SetPart( "gloves", 0 );

		// Follows the soldier's own model, if that has the same bodygroup.
		void SetPart( string part, int fallback )
		{
			if ( arms.Model.Parts.Get( part ) is null ) return;
			var worn = pair is null ? null : SoldierBodyGroups.FindBodyGroup( soldier.Model, part );
			arms.SetBodyGroup( part, worn is not null ? soldier.GetBodyGroup( worn.Index ) : fallback );
		}
	}
}
