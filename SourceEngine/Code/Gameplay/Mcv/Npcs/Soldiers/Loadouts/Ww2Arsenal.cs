using System;

namespace Source1.Mcv;

/// <summary>
/// Every weapon that an army of the Second World War could have had: those that its country made by the end of the war, and captured ones
/// that it took into use. The country is in the weapon's script, and the year in the game's table (<see cref="WeaponFacts.GetYear"/>).
/// </summary>
internal sealed class Ww2Arsenal
{
	const int LastWarYear = 1945;
	const float CapturedChance = 0.2f;
	/// <summary>Weapons with this origin are from the war, even if the table has no year for them.</summary>
	const string NaziGermanyOrigin = "#nazi_germany";

	/// <summary>
	/// Captured guns that the German army gave designations of its own, such as MP 717(r) for the PPSh-41 and Gewehr 24(t) for the vz. 24.
	/// It had some for American guns too. Those are left out, because the two armies would be hard to tell apart with them.
	/// </summary>
	static readonly string[] CapturedByGermans =
	[
		"weapon_vz24", "weapon_m91", "weapon_m38", "weapon_m38s", "weapon_svt40", "weapon_svt40s", "weapon_mas36",
		"weapon_ppsh41", "weapon_ppsh41d", "weapon_pps43", "weapon_mas38", "weapon_stenmk2",
		"weapon_dp28", "weapon_fm24", "weapon_bren", "weapon_ptrd",
		"weapon_hp", "weapon_tt33", "weapon_m1895", "weapon_lebel", "weapon_ruby"
	];

	/// <summary>Where an army's weapons come from.</summary>
	/// <param name="Countries">Its own countries, as weapon scripts name them.</param>
	/// <param name="Captured">Script names of the weapons that it captured.</param>
	readonly record struct WeaponSource( string[] Countries, string[] Captured );

	/// <summary>By <see cref="Army.Id"/>.</summary>
	static readonly Dictionary<string, WeaponSource> WeaponSources = new()
	{
		["WW2_US"] = new( ["#united_states_of_america"], [] ),
		["WW2_GER"] = new( [NaziGermanyOrigin, "#germany", "#germany2"], CapturedByGermans )
	};

	readonly WeaponFacts _facts;
	readonly WeaponScriptData[] _weapons;
	readonly string[] _captured;

	Ww2Arsenal( WeaponFacts facts, WeaponScriptData[] weapons, string[] captured ) =>
		(_facts, _weapons, _captured) = (facts, weapons, captured);

	/// <summary>Null for an army that only has what its loadout file says.</summary>
	internal static Ww2Arsenal CreateFor( Army army, IEnumerable<WeaponScriptData> weapons, WeaponFacts facts )
	{
		if ( facts is null || !WeaponSources.TryGetValue( army.Id, out var sources ) ) return null;
		return new( facts, [.. weapons.Where( IsAvailable )], sources.Captured );

		bool IsAvailable( WeaponScriptData weapon )
		{
			if ( IsVariant( weapon.ClassName ) ) return false;
			if ( IsCaptured( sources.Captured, weapon.ClassName ) ) return true;
			if ( !sources.Countries.Contains( weapon.Origin, StringComparer.OrdinalIgnoreCase ) ) return false;
			return facts.GetYear( weapon.ClassName ) is { } year ? year <= LastWarYear
				: NaziGermanyOrigin.Equals( weapon.Origin, StringComparison.OrdinalIgnoreCase );
		}
	}

	/// <summary>
	/// Whether a weapon is a pair of guns, a cut down gun of the Vietnam War's special forces, or a gun of the zombie mode. The game's
	/// table gives those the year of the plain gun, which is too early.
	/// </summary>
	static bool IsVariant( string weapon ) =>
		weapon.StartsWith( "weapon_dual_", StringComparison.OrdinalIgnoreCase )
			|| weapon.EndsWith( "_sog", StringComparison.OrdinalIgnoreCase )
			|| weapon.EndsWith( "_zombie", StringComparison.OrdinalIgnoreCase );

	static bool IsCaptured( string[] captured, string weapon ) => captured.Contains( weapon, StringComparer.OrdinalIgnoreCase );

	/// <summary>
	/// Whether a weapon is old enough, or of unknown age. One of the bayonets in the game's own loadout file for this war is newer.
	/// </summary>
	internal bool IsFromWarYears( string weapon ) => _facts.GetYear( weapon ) is not > LastWarYear;

	/// <summary>Script names of what a class can carry in a slot, sorted into classes much as in the game's own loadouts.</summary>
	internal IEnumerable<string> GetWeapons( string role, string slot ) =>
		_weapons.Where( weapon => BelongsInSlot( weapon.WeaponType?.ToLowerInvariant(), role, slot ) ).Select( weapon => weapon.ClassName );

	internal IEnumerable<string> MeleeWeapons =>
		_weapons.Where( weapon => "melee".Equals( weapon.WeaponType, StringComparison.OrdinalIgnoreCase ) )
			.Select( weapon => weapon.ClassName );

	static bool BelongsInSlot( string type, string role, string slot ) => slot switch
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
	/// Narrows a list down to the army's own weapons or to the captured ones, so that few soldiers carry a captured gun, however many of
	/// those there are.
	/// </summary>
	internal IEnumerable<string> PickOwnOrCaptured( IEnumerable<string> names )
	{
		var groups = names.ToLookup( name => IsCaptured( _captured, name ) );
		return groups.Count < 2 ? names : groups[Game.Random.Float() < CapturedChance];
	}
}
