using System;
using FlagSide = Source1.Mcv.Teams.FlagSide;

namespace Source1.Mcv;

/// <summary>
/// An army that soldiers belong to: the two of the Vietnam War, and the three of the Second World War that the game has a soldier for. The
/// Americans of both wars are on one side, the Germans fight everyone, and the Soviets fight only the Germans.
/// </summary>
/// <param name="Id">The name that <see cref="Soldier.Side"/> has for the army.</param>
/// <param name="Title">The army's name in menus.</param>
/// <param name="File">The game's file that lists what the army's soldiers carry, or null for
/// <see cref="Soviets"/>, which stands in for one.</param>
/// <param name="Section">The name of the army's part in that file.</param>
/// <param name="Friendly">
/// Whether its soldiers are allies in s&amp;box's terms, unless someone changes that: they follow a player who asks, and other games' NPCs
/// treat them as the player's friends. How they regard a player themselves goes by the player's side.
/// </param>
/// <param name="Flag">The side that its soldiers take capture flags for.</param>
/// <param name="Faces">The models of its soldiers, one for each face.</param>
/// <param name="Voice">The prefix of its soldiers' voice lines, or null if the voice goes by the soldier's face.</param>
internal sealed record Army( string Id, string Title, string File, string Section, bool Friendly, FlagSide Flag, string[] Faces,
	string Voice = null )
{
	/// <summary>The game's loadout files for the Vietnam War and for the Second World War.</summary>
	const string Vietnam = "resource/vietnam_loadout.txt", Older = "resource/vietnam_loadout_dov.txt";

	/// <summary>
	/// A voice prefix that the game has no lines for. It recorded no Russian, so its Soviets only make the sounds that need no words.
	/// </summary>
	internal const string Speechless = "Soviet_Soldier";

	internal static readonly Army[] All =
	[
		new( Loadouts.American, "US", Vietnam, Loadouts.American, true, FlagSide.US, Soldiers.Americans ),
		new( Loadouts.Vietnamese, "VC", Vietnam, Loadouts.Vietnamese, false, FlagSide.VC, Soldiers.VietCong ),
		// The game plays the Second World War with the same two teams, and names them alike in its file: there "VC" has the German weapons.
		new( "WW2_US", "WW2 American", Older, Loadouts.American, true, FlagSide.US,
			["models/player/soldier_ww2_usa_head01.mdl"], "American_White" ),
		new( "WW2_GER", "WW2 German", Older, Loadouts.Vietnamese, false, FlagSide.German,
			["models/player/soldier_ww2_ger_head01.mdl"], "German_Soldier" ),
		new( "WW2_SOV", "WW2 Soviet", null, "SOV", true, FlagSide.Soviet,
			["models/player/soldier_ww2_sov_head01.mdl"], Speechless ),
	];

	/// <summary>Whether the army is one of the Second World War.</summary>
	internal bool IsOlder => File != Vietnam;

	/// <summary>
	/// The name of the game's text that says what a class is called. In the Second World War the same six classes have other names, after
	/// what they carry. The loadout of <see cref="Soviets"/> is made for the usual classes, so those keep their usual names.
	/// </summary>
	internal string TitleOf( string role )
	{
		if ( File != Older ) return $"vietnam_playerclass{role}";
		var olderRole = role switch
		{
			"assault" => "rifleman",
			"medic" => "assault",
			"gunner" => "machinegunner",
			"engineer" => "rocket",
			"radioman" => "support",
			_ => role
		};
		return $"dov_playerclass{olderRole}";
	}

	/// <summary>The army with this <see cref="Id"/>, or null if there is none.</summary>
	internal static Army Of( string id ) => All.FirstOrDefault( army => army.Id.Equals( id, StringComparison.OrdinalIgnoreCase ) );

	/// <summary>
	/// What the Soviets carry, written like the game's own loadout files. The game has a soldier for them but no loadout. This one is
	/// from the game's Workshop, made for the Eastern Front, and has the same Soviet guns as the game's own loadout for 1945. The game
	/// has no Soviet grenade that old, so Chinese ones stand in. The shovel is this mount's choice, because the Workshop loadout gives
	/// the Soviets the blades of the Americans.
	/// </summary>
	internal const string Soviets = """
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
