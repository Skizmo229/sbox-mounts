using System;
using FlagSide = Source1.Mcv.CaptureFlag.FlagSide;

namespace Source1.Mcv;

/// <summary>
/// An army that soldiers belong to: the two of the Vietnam War, and the three of the Second World War that the game has a soldier
/// for. The older war's Americans side with the newer's, the Germans fight everyone, and the Soviets fight only the Germans.
/// </summary>
/// <param name="Id">What <see cref="Soldier.Side"/> calls it.</param>
/// <param name="File">The game's file of what its soldiers carry, or null for <see cref="Soviets"/>.</param>
/// <param name="Section">The part of that file which is theirs.</param>
/// <param name="Friendly">Whether they are on the player's side unless someone changes it.</param>
/// <param name="Voice">The prefix of their voice lines, or null for one that goes by the soldier's face.</param>
internal sealed record Army( string Id, string Title, string File, string Section, bool Friendly, FlagSide Flag, string[] Faces, string Voice = null )
{
	const string Vietnam = "resource/vietnam_loadout.txt", Older = "resource/vietnam_loadout_dov.txt";

	/// <summary>A prefix that no voice has. The game recorded no Russian, and only gives its Soviets the shouts that need no words.</summary>
	internal const string Speechless = "Soviet_Soldier";

	internal static readonly Army[] All =
	[
		new( Loadouts.American, "US", Vietnam, Loadouts.American, true, FlagSide.US, Soldiers.Americans ),
		new( Loadouts.Vietnamese, "VC", Vietnam, Loadouts.Vietnamese, false, FlagSide.VC, Soldiers.VietCong ),
		// The game plays its older war with the same two teams, and its file names them alike: there "VC" has the German weapons.
		new( "WW2_US", "WW2 American", Older, Loadouts.American, true, FlagSide.US, ["models/player/soldier_ww2_usa_head01.mdl"], "American_White" ),
		new( "WW2_GER", "WW2 German", Older, Loadouts.Vietnamese, false, FlagSide.German, ["models/player/soldier_ww2_ger_head01.mdl"], "German_Soldier" ),
		new( "WW2_SOV", "WW2 Soviet", null, "SOV", true, FlagSide.Soviet, ["models/player/soldier_ww2_sov_head01.mdl"], Speechless ),
	];

	internal bool IsOlder => File != Vietnam;

	/// <summary>
	/// Which of the game's texts says what a class is called. Its older war has other names for the same six, by what they carry. The loadout of
	/// <see cref="Soviets"/> is made for the usual ones.
	/// </summary>
	internal string TitleOf( string role ) => File != Older ? $"vietnam_playerclass{role}" : $"dov_playerclass{role switch
	{
		"assault" => "rifleman",
		"medic" => "assault",
		"gunner" => "machinegunner",
		"engineer" => "rocket",
		"radioman" => "support",
		_ => role
	}}";

	internal static Army Of( string id ) => All.FirstOrDefault( army => army.Id.Equals( id, StringComparison.OrdinalIgnoreCase ) );

	/// <summary>
	/// What the Soviets carry, in the form of the game's own files. The game has a soldier for them but no loadout. This one is from its
	/// Workshop, made for the Eastern Front, and has the same Soviet guns as the game's own loadout for 1945. The game has no Soviet
	/// grenade that old, so Chinese ones stand in. The shovel is this mount's choice, as that loadout leaves them the blades of the Americans.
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
