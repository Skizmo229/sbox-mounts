namespace Source1.Mcv;

/// <summary>
/// What the loadout crates of the Second World War offer. The game's own file for that war has one or two guns for each class. These lists
/// have more of the game's weapons from before the end of the war, after the Workshop loadouts of one of the game's developers. The first
/// weapon in each slot is what a class has until the player chooses something else.
/// </summary>
internal static class Ww2CrateLoadouts
{
	/// <summary>In the format of the game's loadout files. Null for an army that isn't from that war.</summary>
	internal static string FindText( Army army ) => army?.Id switch
	{
		"WW2_US" => American,
		"WW2_GER" => German,
		"WW2_SOV" => Soviet,
		_ => null
	};

	/// <summary>The M1 Garand that the sniper has is the M1D.</summary>
	const string American = """
		"vietnam_loadout"
		{
			"weapons"
			{
				"US"
				{
					"assault"
					{
						"primary"
						{
							"weapon_m1g" "" "weapon_m1918" "" "weapon_m2c" "" "weapon_m1897" "" "weapon_m37" "" "weapon_auto5" ""
							"weapon_m1903" ""
						}
						"secondary" { "weapon_m1911" "" "weapon_m1917" "" "weapon_swm10" "" }
						"explosive"
						{
							"slot1" { "weapon_mk2" "" "weapon_mk3a2" "" "weapon_m18r" "" "weapon_m18" "" }
							"slot2" { "weapon_mk2" "" "weapon_mk3a2" "" "weapon_molotov" "" "weapon_m18r" "" "weapon_m18" "" }
						}
					}
					"medic"
					{
						"primary" { "weapon_m1a1" "" "weapon_m1928" "" "weapon_m3a1" "" "weapon_m50r" "" "weapon_m55r" "" "weapon_m1c" "" }
						"secondary" { "weapon_m1911" "" "weapon_m1917" "" "weapon_swm10" "" }
						"explosive"
						{
							"slot1" { "weapon_mk2" "" "weapon_mk3a2" "" "weapon_m18r" "" "weapon_m18" "" }
							"slot2" { "weapon_mk2" "" "weapon_mk3a2" "" "weapon_molotov" "" "weapon_m18r" "" "weapon_m18" "" }
						}
						"equipment" { "weapon_medicbox_us" "" }
					}
					"gunner"
					{
						"primary" { "weapon_m1919a6" "" "weapon_m1918_bar" "" "weapon_m1918" "" }
						"secondary" { "weapon_m1911" "" "weapon_m1917" "" "weapon_swm10" "" }
						"explosive"
						{
							"slot1" { "weapon_mk2" "" "weapon_m18r" "" "weapon_m18" "" }
							"slot2" { "weapon_mk2" "" "weapon_m18r" "" "weapon_m18" "" }
						}
						"equipment" { "weapon_ammobox_us" "" }
					}
					"sniper"
					{
						"primary" { "weapon_m1gs" "" "weapon_m1903s" "" "weapon_m1903" "" }
						"secondary" { "weapon_hdm" "" "weapon_welrod" "" "weapon_m1911" "" "weapon_m1917" "" "weapon_swm10" "" }
						"explosive"
						{
							"slot1" { "weapon_mk2" "" "weapon_m18r" "" "weapon_m18" "" }
							"slot2" { "weapon_mk2" "" "weapon_m18r" "" "weapon_m18" "" }
						}
						"equipment" { "weapon_m8" "" }
					}
					"engineer"
					{
						"primary" { "weapon_m1a1" "" "weapon_m3a1" "" "weapon_m55r" "" "weapon_m1897" "" "weapon_m37" "" "weapon_m1c" "" }
						"secondary" { "weapon_m1911" "" "weapon_m1917" "" "weapon_swm10" "" }
						"equipment" { "weapon_bazooka" "" "weapon_m9a1" "" "weapon_dynamite" "" }
					}
					"radioman"
					{
						"primary" { "weapon_m1918" "" "weapon_m2c" "" "weapon_m60r" "" "weapon_m1c" "" "weapon_m1a1" "" "weapon_m3a1" "" }
						"secondary" { "weapon_m1911" "" "weapon_m1917" "" "weapon_swm10" "" }
						"explosive"
						{
							"slot1" { "weapon_mk2" "" "weapon_mk3a2" "" "weapon_m18r" "" "weapon_m18" "" }
							"slot2" { "weapon_mk2" "" "weapon_mk3a2" "" "weapon_molotov" "" "weapon_m18r" "" "weapon_m18" "" }
						}
						"equipment" { "weapon_binoculars_vc" "" }
					}
				}
			}
			"melee"
			{
				"US" { "weapon_m1905_bayonet" "weapon_m1g,weapon_m1903,weapon_m37" "weapon_m1942" "all" }
			}
		}
		""";

	/// <summary>With guns that the German army captured and used. The game has no German flamethrower, so the LPO-50 stands in.</summary>
	const string German = """
		"vietnam_loadout"
		{
			"weapons"
			{
				"VC"
				{
					"assault"
					{
						"primary"
						{
							"weapon_g43" "" "weapon_stg44" "" "weapon_svt40" "" "weapon_kar98k_zf41" "" "weapon_kar98k" ""
							"weapon_vz24" ""
						}
						"secondary"
						{
							"weapon_p38" "" "weapon_luger" "" "weapon_c96" "" "weapon_hp" "" "weapon_mle1935" "" "weapon_ruby" ""
						}
						"explosive"
						{
							"slot1" { "weapon_stielhand_explosive" "" "weapon_stielhand_smoke" "" }
							"slot2" { "weapon_stielhand_explosive" "" "weapon_molotov" "" "weapon_stielhand_smoke" "" }
						}
					}
					"medic"
					{
						"primary" { "weapon_mp40" "" "weapon_ppsh41" "" "weapon_mas38" "" "weapon_stenmk2" "" "weapon_c96_stock" "" }
						"secondary"
						{
							"weapon_p38" "" "weapon_luger" "" "weapon_c96" "" "weapon_hp" "" "weapon_mle1935" "" "weapon_ruby" ""
						}
						"explosive"
						{
							"slot1" { "weapon_stielhand_explosive" "" "weapon_stielhand_smoke" "" }
							"slot2" { "weapon_stielhand_explosive" "" "weapon_molotov" "" "weapon_stielhand_smoke" "" }
						}
						"equipment" { "weapon_medicbox_vc" "" }
					}
					"gunner"
					{
						"primary" { "weapon_mg43" "" "weapon_mg43d" "" "weapon_fm24" "" "weapon_bren" "" "weapon_dp28" "" }
						"secondary"
						{
							"weapon_p38" "" "weapon_luger" "" "weapon_c96" "" "weapon_hp" "" "weapon_mle1935" "" "weapon_ruby" ""
						}
						"explosive"
						{
							"slot1" { "weapon_stielhand_explosive" "" "weapon_stielhand_smoke" "" }
							"slot2" { "weapon_stielhand_explosive" "" "weapon_stielhand_smoke" "" }
						}
						"equipment" { "weapon_ammobox_vc" "" }
					}
					"sniper"
					{
						"primary" { "weapon_kar98k_s" "" "weapon_stg44s" "" "weapon_svt40s" "" "weapon_kar98k_zf41" "" "weapon_kar98k" "" }
						"secondary"
						{
							"weapon_ppk" "" "weapon_welrod" "" "weapon_p38" "" "weapon_luger" "" "weapon_c96" "" "weapon_hp" ""
							"weapon_mle1935" "" "weapon_ruby" ""
						}
						"explosive"
						{
							"slot1" { "weapon_stielhand_explosive" "" "weapon_stielhand_smoke" "" }
							"slot2" { "weapon_stielhand_explosive" "" "weapon_stielhand_smoke" "" }
						}
						"equipment" { "weapon_type97" "" }
					}
					"engineer"
					{
						"primary" { "weapon_mp40" "" "weapon_stg44" "" "weapon_ppsh41" "" "weapon_c96_stock" "" "weapon_kar98k" "" }
						"secondary"
						{
							"weapon_p38" "" "weapon_luger" "" "weapon_c96" "" "weapon_hp" "" "weapon_mle1935" "" "weapon_ruby" ""
						}
						"equipment" { "weapon_panzerschreck" "" "weapon_lpo50" "" "weapon_ptrd" "" "weapon_dynamite" "" }
					}
					"radioman"
					{
						"primary" { "weapon_stg44" "" "weapon_stg44_zf41" "" "weapon_mp40" "" "weapon_g43" "" "weapon_kar98k" "" }
						"secondary"
						{
							"weapon_p38" "" "weapon_luger" "" "weapon_c96" "" "weapon_hp" "" "weapon_mle1935" "" "weapon_ruby" ""
						}
						"explosive"
						{
							"slot1" { "weapon_stielhand_explosive" "" "weapon_stielhand_smoke" "" }
							"slot2" { "weapon_stielhand_explosive" "" "weapon_molotov" "" "weapon_stielhand_smoke" "" }
						}
						"equipment" { "weapon_binoculars_vc" "" }
					}
				}
			}
			"melee"
			{
				"VC" { "weapon_shovel_ger" "all" "weapon_type30_bayonet" "weapon_kar98k" }
			}
		}
		""";

	/// <summary>The game has no Soviet grenade of that time, so Chinese ones stand in. The bazooka came with the American aid.</summary>
	const string Soviet = """
		"vietnam_loadout"
		{
			"weapons"
			{
				"SOV"
				{
					"assault"
					{
						"primary" { "weapon_svt40" "" "weapon_ppsh41d" "" "weapon_ppsh41dd" "" "weapon_m38" "" "weapon_m91" "" }
						"secondary" { "weapon_tt33" "" "weapon_m1895" "" }
						"explosive"
						{
							"slot1" { "weapon_csg" "" "weapon_csg2" "" "weapon_css" "" }
							"slot2" { "weapon_csg" "" "weapon_csg2" "" "weapon_molotov" "" "weapon_css" "" }
						}
					}
					"medic"
					{
						"primary" { "weapon_ppsh41" "" "weapon_pps43" "" "weapon_ppsh41d" "" }
						"secondary" { "weapon_tt33" "" "weapon_m1895" "" }
						"explosive"
						{
							"slot1" { "weapon_csg" "" "weapon_csg2" "" "weapon_css" "" }
							"slot2" { "weapon_csg" "" "weapon_csg2" "" "weapon_molotov" "" "weapon_css" "" }
						}
						"equipment" { "weapon_medicbox_vc" "" }
					}
					"gunner"
					{
						"primary" { "weapon_dp28" "" "weapon_rpd" "" }
						"secondary" { "weapon_tt33" "" "weapon_m1895" "" }
						"explosive"
						{
							"slot1" { "weapon_csg" "" "weapon_csg2" "" "weapon_css" "" }
							"slot2" { "weapon_csg" "" "weapon_csg2" "" "weapon_css" "" }
						}
						"equipment" { "weapon_ammobox_vc" "" }
					}
					"sniper"
					{
						"primary" { "weapon_svt40s" "" "weapon_m38s" "" "weapon_m91" "" }
						"secondary" { "weapon_tt33" "" "weapon_m1895" "" }
						"explosive"
						{
							"slot1" { "weapon_csg" "" "weapon_csg2" "" "weapon_css" "" }
							"slot2" { "weapon_csg" "" "weapon_csg2" "" "weapon_css" "" }
						}
						"equipment" { "weapon_m8" "" }
					}
					"engineer"
					{
						"primary" { "weapon_pps43" "" "weapon_ppsh41" "" "weapon_m38" "" }
						"secondary" { "weapon_tt33" "" "weapon_m1895" "" }
						"equipment" { "weapon_ptrd" "" "weapon_bazooka" "" "weapon_rg42" "" "weapon_dynamite" "" }
					}
					"radioman"
					{
						"primary" { "weapon_ppsh41d" "" "weapon_svt40" "" "weapon_pps43" "" "weapon_m38" "" }
						"secondary" { "weapon_tt33" "" "weapon_m1895" "" }
						"explosive"
						{
							"slot1" { "weapon_csg" "" "weapon_csg2" "" "weapon_css" "" }
							"slot2" { "weapon_csg" "" "weapon_csg2" "" "weapon_molotov" "" "weapon_css" "" }
						}
						"equipment" { "weapon_binoculars_vc" "" }
					}
				}
			}
			"melee"
			{
				"SOV" { "weapon_shovel_ger" "all" "weapon_sickle" "all" }
			}
		}
		""";
}
