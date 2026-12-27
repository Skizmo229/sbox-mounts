using System;
using FlagSide = Source1.Mcv.Teams.FlagSide;

namespace Source1.Mcv;

/// <summary>
/// An army that soldiers belong to: the two of the Vietnam War, and the three of the Second World War that the game has a soldier for.
/// Their sides decide who fights whom (<see cref="Teams.AreAtPeace"/>): the Americans of both wars are on one side, the Germans fight
/// everyone, and the Soviets fight only the Germans.
/// </summary>
/// <param name="Id">Value of <see cref="Soldier.Side"/> for this army.</param>
/// <param name="Title">Name in menus.</param>
/// <param name="LoadoutFile">The game's file with its weapons. Null for the Soviets, who use <see cref="SovietLoadout"/>.</param>
/// <param name="LoadoutSection">Name of the army's blocks in that file.</param>
/// <param name="Friendly">
/// Whether its soldiers belong to s&amp;box's faction of allies by default. Allies follow a player who asks, and other games' NPCs treat
/// them as the player's friends. How they regard a player depends on the player's side instead (<see cref="Soldier.GetRelationship"/>).
/// </param>
/// <param name="Team">The side that its soldiers fight and capture flags for.</param>
/// <param name="Faces">Paths of its soldiers' models, one per face.</param>
/// <param name="VoicePrefix">Prefix of the voice lines, or null if the voice depends on the face.</param>
internal sealed record Army( string Id, string Title, string LoadoutFile, string LoadoutSection, bool Friendly, FlagSide Team,
	string[] Faces, string VoicePrefix = null )
{
	const string VietnamLoadoutFile = "resource/vietnam_loadout.txt";
	const string Ww2LoadoutFile = "resource/vietnam_loadout_dov.txt";

	/// <summary>The game has no lines with this prefix. Its Soviets have no recorded words and only make sounds.</summary>
	internal const string SovietVoicePrefix = "Soviet_Soldier";

	internal static readonly Army[] All =
	[
		new( Loadouts.AmericanSection, "US", VietnamLoadoutFile, Loadouts.AmericanSection, true, FlagSide.US, SoldierModels.Americans ),
		new( Loadouts.VietnameseSection, "VC", VietnamLoadoutFile, Loadouts.VietnameseSection, false, FlagSide.VC, SoldierModels.VietCong ),
		// The game plays the Second World War with the same two teams, so section "VC" of that file has the German weapons.
		new( "WW2_US", "WW2 American", Ww2LoadoutFile, Loadouts.AmericanSection, true, FlagSide.US,
			["models/player/soldier_ww2_usa_head01.mdl"], "American_White" ),
		new( "WW2_GER", "WW2 German", Ww2LoadoutFile, Loadouts.VietnameseSection, false, FlagSide.German,
			["models/player/soldier_ww2_ger_head01.mdl"], "German_Soldier" ),
		new( "WW2_SOV", "WW2 Soviet", null, "SOV", true, FlagSide.Soviet,
			["models/player/soldier_ww2_sov_head01.mdl"], SovietVoicePrefix ),
	];

	internal bool IsWw2 => LoadoutFile != VietnamLoadoutFile;

	/// <summary>
	/// Name of the game's text for a class. The game's Second World War mode calls the same six classes after what they carry.
	/// <see cref="SovietLoadout"/> is made for the usual classes and keeps their names.
	/// </summary>
	internal string GetRoleTitleToken( string role )
	{
		if ( LoadoutFile != Ww2LoadoutFile ) return $"vietnam_playerclass{role}";
		var ww2Role = role switch
		{
			"assault" => "rifleman",
			"medic" => "assault",
			"gunner" => "machinegunner",
			"engineer" => "rocket",
			"radioman" => "support",
			_ => role
		};
		return $"dov_playerclass{ww2Role}";
	}

	/// <summary>The army with this <see cref="Id"/>, or null if there is none.</summary>
	internal static Army Find( string id ) => All.FirstOrDefault( army => army.Id.Equals( id, StringComparison.OrdinalIgnoreCase ) );

	/// <summary>
	/// What the Soviets carry, in the format of the game's loadout files. The game has a soldier for them but no loadout. This one is from
	/// the game's Workshop, made for the Eastern Front, and has the same Soviet guns as the game's own loadout for 1945. The game has no
	/// Soviet grenade that old, so Chinese ones stand in. The Workshop loadout gives the Soviets American melee weapons; the shovel is this
	/// mount's choice.
	/// </summary>
	internal const string SovietLoadout = """
		"vietnam_loadout"
		{
			"weapons"
			{
				"SOV"
				{
					"assault"
					{
						"primary" { "weapon_svt40" "" "weapon_m91" "" "weapon_m38" "" "weapon_ppsh41" "" "weapon_ppsh41d" "" "weapon_pps43" "" }
						"secondary" { "weapon_tt33" "" "weapon_m1895" "" }
						"explosive"
						{
							"slot1" { "weapon_csg" "" "weapon_csg2" "" "weapon_css" "" "weapon_molotov" "" }
							"slot2" { "weapon_csg" "" "weapon_csg2" "" "weapon_css" "" }
						}
					}
					"medic"
					{
						"primary" { "weapon_m91" "" "weapon_m38" "" "weapon_ppsh41" "" "weapon_pps43" "" }
						"secondary" { "weapon_tt33" "" "weapon_m1895" "" }
						"explosive" { "slot1" { "weapon_csg" "" "weapon_csg2" "" } "slot2" { "weapon_css" "" } }
						"equipment" { "weapon_medicbox_vc" "" }
					}
					"gunner"
					{
						"primary" { "weapon_dp28" "" }
						"secondary" { "weapon_tt33" "" "weapon_m1895" "" }
						"explosive" { "slot1" { "weapon_csg" "" "weapon_csg2" "" } "slot2" { "weapon_css" "" } }
						"equipment" { "weapon_ammobox_vc" "" }
					}
					"sniper"
					{
						"primary" { "weapon_m38s" "" "weapon_svt40s" "" "weapon_m91" "" "weapon_m38" "" }
						"secondary" { "weapon_tt33" "" "weapon_m1895" "" }
						"explosive" { "slot1" { "weapon_csg" "" "weapon_csg2" "" "weapon_css" "" } }
					}
					"engineer"
					{
						"primary" { "weapon_m91" "" "weapon_m38" "" "weapon_ppsh41" "" "weapon_pps43" "" }
						"secondary" { "weapon_tt33" "" "weapon_m1895" "" }
						"equipment" { "weapon_ptrd" "" }
					}
					"radioman"
					{
						"primary" { "weapon_m91" "" "weapon_m38" "" "weapon_ppsh41" "" "weapon_pps43" "" }
						"secondary" { "weapon_tt33" "" "weapon_m1895" "" }
						"equipment" { "weapon_binoculars_vc" "" }
					}
				}
			}
			"melee"
			{
				"SOV" { "weapon_shovel_ger" "all" }
			}
		}
		""";
}
