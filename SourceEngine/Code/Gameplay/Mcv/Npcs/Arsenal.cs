using System;

namespace Source1.Mcv;

/// <summary>
/// Every weapon that an army of the Second World War could have had: those that its country made by the end of the war, and those
/// of other countries that it took into use. The weapon's script says which country made it, and the game has a table of the year
/// in which each weapon was first made.
/// </summary>
internal sealed class Arsenal
{
	// The last year of the war, and how likely a soldier is to choose from the captured weapons.
	const int LastYear = 1945;
	const float CapturedChance = 0.2f;

	/// <summary>
	/// The captured guns that the German army gave designations of its own, such as MP 717(r) for the PPSh-41 and Gewehr 24(t) for the vz.
	/// 24. It had designations for American guns too, but with those the two armies would be hard to tell apart.
	/// </summary>
	static readonly string[] CapturedByGermans =
	[
		"weapon_vz24", "weapon_m91", "weapon_m38", "weapon_m38s", "weapon_svt40", "weapon_svt40s", "weapon_mas36",
		"weapon_ppsh41", "weapon_ppsh41d", "weapon_pps43", "weapon_mas38", "weapon_stenmk2",
		"weapon_dp28", "weapon_fm24", "weapon_bren", "weapon_ptrd",
		"weapon_hp", "weapon_tt33", "weapon_m1895", "weapon_lebel", "weapon_ruby"
	];

	/// <summary>For each army, its own countries, as the weapon scripts name them, and the weapons it captured.</summary>
	static readonly Dictionary<string, (string[] Countries, string[] Captured)> Armies = new()
	{
		["WW2_US"] = (["#united_states_of_america"], []),
		["WW2_GER"] = ([WartimeGermany, "#germany", "#germany2"], CapturedByGermans)
	};

	// The weapons that this country made are of the war, even those that the table has no year for.
	const string WartimeGermany = "#nazi_germany";

	readonly WeaponFacts _facts;
	readonly ScriptWeapon[] _weapons;
	readonly string[] _captured;

	Arsenal( WeaponFacts facts, ScriptWeapon[] weapons, string[] captured ) => (_facts, _weapons, _captured) = (facts, weapons, captured);

	/// <summary>The weapons of an army, or null for an army that only has what its loadout file says.</summary>
	internal static Arsenal Of( Army army, IEnumerable<ScriptWeapon> weapons, WeaponFacts facts )
	{
		if ( facts is null || !Armies.TryGetValue( army.Id, out var side ) ) return null;
		return new( facts, [.. weapons.Where( IsTheirs )], side.Captured );

		bool IsTheirs( ScriptWeapon weapon )
		{
			if ( IsVariant( weapon.ClassName ) ) return false;
			if ( IsCaptured( side.Captured, weapon.ClassName ) ) return true;
			if ( !side.Countries.Contains( weapon.Origin, StringComparer.OrdinalIgnoreCase ) ) return false;
			return facts.Year( weapon.ClassName ) is { } year ? year <= LastYear
				: WartimeGermany.Equals( weapon.Origin, StringComparison.OrdinalIgnoreCase );
		}
	}

	/// <summary>
	/// Whether a weapon is a pair of guns, a cut down gun of the Vietnam War's special forces, or a gun of the zombie mode. These are left
	/// out, because the table gives them the year of the plain gun.
	/// </summary>
	static bool IsVariant( string weapon )
		=> weapon.StartsWith( "weapon_dual_", StringComparison.OrdinalIgnoreCase )
		|| weapon.EndsWith( "_sog", StringComparison.OrdinalIgnoreCase )
			|| weapon.EndsWith( "_zombie", StringComparison.OrdinalIgnoreCase );

	static bool IsCaptured( string[] captured, string weapon ) => captured.Contains( weapon, StringComparer.OrdinalIgnoreCase );

	/// <summary>
	/// Whether the army can keep a weapon that its own loadout file has. One of the bayonets in there is newer than the war.
	/// </summary>
	internal bool Allows( string weapon ) => _facts.Year( weapon ) is not > LastYear;

	/// <summary>The weapons that a class can carry in a slot, sorted into classes much as the game's own loadouts are.</summary>
	internal IEnumerable<string> Weapons( string role, string slot ) =>
		_weapons.Where( weapon => Fits( weapon.WeaponType?.ToLowerInvariant(), role, slot ) ).Select( weapon => weapon.ClassName );

	internal IEnumerable<string> Blades =>
		_weapons.Where( weapon => "melee".Equals( weapon.WeaponType, StringComparison.OrdinalIgnoreCase ) )
			.Select( weapon => weapon.ClassName );

	/// <summary>Whether a type of weapon belongs in a slot of a class.</summary>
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

	/// <summary>
	/// Leaves only the army's own weapons of a list or only the captured ones, so that few soldiers carry another country's gun,
	/// however many captured guns there are.
	/// </summary>
	internal IEnumerable<string> Favor( IEnumerable<string> names )
	{
		var groups = names.ToLookup( name => IsCaptured( _captured, name ) );
		return groups.Count < 2 ? names : groups[Game.Random.Float() < CapturedChance];
	}
}
