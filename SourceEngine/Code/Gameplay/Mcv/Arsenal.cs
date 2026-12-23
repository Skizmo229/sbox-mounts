using System;

namespace Source1.Mcv;

/// <summary>
/// Every weapon that an army of the Second World War could have had: those made in its country by the end of the war, and those of other
/// countries that it took into use. The country is the weapon script's, and the year is from the game's table of when each was first made.
/// </summary>
internal sealed class Arsenal
{
	const int LastYear = 1945;
	const float CapturedChance = 0.2f;

	/// <summary>
	/// The captured guns that the German army gave designations of its own, such as MP 717(r) for the PPSh-41 and Gewehr 24(t) for the vz. 24.
	/// It had ones for the Americans' too, but those would leave the two armies hard to tell apart.
	/// </summary>
	static readonly string[] CapturedByGermans =
	[
		"weapon_vz24", "weapon_m91", "weapon_m38", "weapon_m38s", "weapon_svt40", "weapon_svt40s", "weapon_mas36",
		"weapon_ppsh41", "weapon_ppsh41d", "weapon_pps43", "weapon_mas38", "weapon_stenmk2", "weapon_dp28", "weapon_fm24", "weapon_bren", "weapon_ptrd",
		"weapon_hp", "weapon_tt33", "weapon_m1895", "weapon_lebel", "weapon_ruby"
	];

	static readonly Dictionary<string, (string[] Countries, string[] Captured)> Armies = new()
	{
		["WW2_US"] = (["#united_states_of_america"], []),
		["WW2_GER"] = ([WartimeGermany, "#germany", "#germany2"], CapturedByGermans)
	};

	// What this country made is of the war whether or not the table has a year for it.
	const string WartimeGermany = "#nazi_germany";

	readonly WeaponFacts _facts;
	readonly ScriptWeapon[] _weapons;
	readonly string[] _captured;

	Arsenal( WeaponFacts facts, ScriptWeapon[] weapons, string[] captured ) => (_facts, _weapons, _captured) = (facts, weapons, captured);

	/// <summary>Null for an army that has only what its file says.</summary>
	internal static Arsenal Of( Army army, IEnumerable<ScriptWeapon> weapons, WeaponFacts facts )
	{
		if ( facts is null || !Armies.TryGetValue( army.Id, out var side ) ) return null;
		return new( facts, [.. weapons.Where( weapon => !IsVariant( weapon.ClassName ) && (IsCaptured( side.Captured, weapon.ClassName )
			|| side.Countries.Contains( weapon.Origin, StringComparer.OrdinalIgnoreCase ) && (facts.Year( weapon.ClassName ) is { } year ? year <= LastYear : WartimeGermany.Equals( weapon.Origin, StringComparison.OrdinalIgnoreCase ))) )], side.Captured );
	}

	/// <summary>Pairs, the cut down guns of the Vietnam War's special forces, and those of the zombie mode go by the year of the plain gun.</summary>
	static bool IsVariant( string weapon ) => weapon.StartsWith( "weapon_dual_", StringComparison.OrdinalIgnoreCase )
		|| weapon.EndsWith( "_sog", StringComparison.OrdinalIgnoreCase ) || weapon.EndsWith( "_zombie", StringComparison.OrdinalIgnoreCase );

	static bool IsCaptured( string[] captured, string weapon ) => captured.Contains( weapon, StringComparer.OrdinalIgnoreCase );

	/// <summary>Whether something in the army's own file can stay. One of its bayonets is newer than the war.</summary>
	internal bool Allows( string weapon ) => _facts.Year( weapon ) is not > LastYear;

	/// <summary>What there is for a class to carry in a slot, sorted much as the game's own loadouts are.</summary>
	internal IEnumerable<string> Weapons( string role, string slot ) =>
		_weapons.Where( weapon => Fits( weapon.WeaponType?.ToLowerInvariant(), role, slot ) ).Select( weapon => weapon.ClassName );

	internal IEnumerable<string> Blades => _weapons.Where( weapon => "melee".Equals( weapon.WeaponType, StringComparison.OrdinalIgnoreCase ) ).Select( weapon => weapon.ClassName );

	static bool Fits( string type, string role, string slot ) => slot switch
	{
		"primary" => type switch
		{
			"battlerifle" or "boltactionrifle" => role is "assault",
			"rifle" => role is "assault" or "radioman",
			"carbine" => role is "engineer" or "radioman",
			"submachinegun" => role is "medic" or "engineer",
			"shotgun" => role is "assault" or "engineer",
			"machinegun" => role is "gunner",
			"sniperrifle" => role is "sniper",
			_ => false
		},
		"secondary" => type is "pistol" or "revolver" or "machinepistol",
		"explosive" => type is "grenade" or "smokegrenade",
		"equipment" => type switch
		{
			"rocketlauncher" or "ptrd" => role is "engineer",
			"flaregun" => role is "sniper",
			_ => false
		},
		_ => false
	};

	/// <summary>Leaves only the army's own or only the captured ones, so that few soldiers carry another country's gun however many there are.</summary>
	internal IEnumerable<string> Favor( IEnumerable<string> names )
	{
		var groups = names.ToLookup( name => IsCaptured( _captured, name ) );
		return groups.Count < 2 ? names : groups[Game.Random.Float() < CapturedChance];
	}
}
