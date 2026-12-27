namespace Source1.Mcv;

// The server's settings for what newly spawned soldiers carry.
partial class SoldierWeaponPicker
{
	const ConVarFlags SettingFlags = ConVarFlags.Saved | ConVarFlags.Replicated | ConVarFlags.Server | ConVarFlags.GameSetting;

	/// <summary>The years that the game has loadouts for.</summary>
	public enum LoadoutYears
	{
		[Title( "Any" )] Any,
		[Title( "1918" )] Year1918 = 1918,
		[Title( "1941" )] Year1941 = 1941,
		[Title( "1945" )] Year1945 = 1945,
		[Title( "1953" )] Year1953 = 1953,
		[Title( "1963" )] Year1963 = 1963,
		[Title( "1964" )] Year1964 = 1964,
		[Title( "1965" )] Year1965 = 1965,
		[Title( "1966" )] Year1966 = 1966,
		[Title( "1967" )] Year1967 = 1967,
		[Title( "1968" )] Year1968 = 1968,
		[Title( "1969" )] Year1969 = 1969,
		[Title( "1970" )] Year1970 = 1970
	}

	[Title( "Loadout Year" ), Group( "Military Conflict: Vietnam" ), Order( -3 )]
	[ConVar( "mcv_npc_loadout_year", SettingFlags,
		Help = "Newly spawned US and VC soldiers only carry weapons first made by this year, from the game's own loadout for it." )]
	public static LoadoutYears LoadoutYear { get; set; }

	[Title( "Special Loadout" ), Group( "Military Conflict: Vietnam" ), Order( -2 )]
	[ConVar( "mcv_npc_loadout_special", SettingFlags,
		Help = "Newly spawned US and VC soldiers carry the game's special loadout, which has more and rarer weapons. "
			+ "It goes together with a year." )]
	public static bool SpecialLoadout { get; set; }

	[Title( "All WW2 Weapons" ), Group( "Military Conflict: Vietnam" ), Order( -1 )]
	[ConVar( "mcv_npc_ww2_all_weapons", SettingFlags,
		Help = "Newly spawned WW2 American and German soldiers carry any weapon that their country made by 1945, "
			+ "and now and then a German has a captured one." )]
	public static bool AllWw2Weapons { get; set; }

	/// <summary>The game's loadout file for the Vietnam War that the settings ask for, or null for the default one.</summary>
	internal static string VietnamLoadoutOverride => (SpecialLoadout, LoadoutYear) switch
	{
		(false, LoadoutYears.Any) => null,
		(true, LoadoutYears.Any) => "resource/vietnam_loadout_special.txt",
		(var special, var year) => $"resource/loadouts/vietnam_loadout_{(special ? "special_" : "")}{(int)year}.txt"
	};
}
