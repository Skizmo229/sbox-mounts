using System;

namespace Source1.Mcv;

/// <summary>
/// What the game's files say about each weapon, for its card: numbers from its script, the English texts that the script refers to, and the
/// game's table of when weapons were first made. Facts that the files don't have are left out.
/// </summary>
internal sealed class WeaponFacts
{
	const string TextsPath = "resource/vietnam_english.txt";
	const string YearsPath = "resource/loadouts/mcv_weapon_by_year.csv";

	/// <summary>
	/// Names of guns whose scripts refer to a text that doesn't exist. Cobra and Rhogun are Rhodesian guns. The others follow the way the
	/// game names guns with a belt, pairs and SOG guns.
	/// </summary>
	static readonly Dictionary<string, string> MissingNames = new( StringComparer.OrdinalIgnoreCase )
	{
		["weapon_cobra"] = "Cobra",
		["weapon_dual_cobra"] = "Dual Cobra",
		["weapon_rhogun"] = "Rhogun",
		["weapon_dual_rhogun"] = "Dual Rhogun",
		["weapon_dual_lacoste"] = "Dual Lacoste LDP",
		["weapon_mg43b"] = "MG 34 Belt",
		["weapon_pm63_sog"] = "PM-63 RAK SOG",
		["weapon_dual_pm63_sog"] = "Dual PM-63 RAK SOG"
	};

	/// <summary>Guns that are cycled by hand although their type doesn't say so. The game's menu lists them one by one too.</summary>
	static readonly HashSet<string> ManuallyCycled =
	[
		"weapon_m38s", "weapon_m1903s", "weapon_m40", "weapon_kar98k_s", "weapon_vz54s", "weapon_welrod", "weapon_type67", "weapon_vcpistol"
	];

	readonly MilitaryConflictVietnam _mount;
	readonly IReadOnlyDictionary<string, string> _texts;
	/// <summary>By the weapon's class.</summary>
	readonly Dictionary<string, int> _years = new( StringComparer.OrdinalIgnoreCase );

	internal WeaponFacts( MilitaryConflictVietnam mount, VmtNode texts )
	{
		_mount = mount;
		_texts = texts.GetBlock( "Tokens" )?.Values ?? texts.Values;
		if ( !mount.TryOpenContentFile( YearsPath, out var stream ) ) return;
		using var reader = new System.IO.StreamReader( stream );
		// Columns: name, year (0 if unknown), source of the year, script classes separated by semicolons.
		foreach ( var row in reader.ReadToEnd().Split( '\n' ).Select( line => line.Split( ',' ) ) )
			if ( row.Length >= 4 && int.TryParse( row[1], out var year ) && year > 0 )
				foreach ( var weapon in row[^1].Split( ';', StringSplitOptions.TrimEntries ) ) _years[weapon] = year;
	}

	/// <summary>Null while the game's files can't be read.</summary>
	internal static WeaponFacts Read( MilitaryConflictVietnam mount ) =>
		mount.ReadKeyValues( TextsPath ) is { } texts ? new( mount, texts ) : null;

	/// <summary>Null if the game doesn't have the text.</summary>
	internal string GetText( string name ) =>
		name is not null && _texts.TryGetValue( name.TrimStart( '#' ), out var text ) && text.Length > 0 ? text : null;

	/// <summary>The same for a text of a weapon's script. A weapon from an add-on can have the text itself in place of its name.</summary>
	string GetText( WeaponScriptData weapon, string name ) =>
		weapon.AddOn is not null && name is not (null or ['#', ..]) ? name : GetText( name );

	/// <summary>Null if the game has no name for the weapon. Several weapons can share a name.</summary>
	internal string GetName( WeaponScriptData weapon ) =>
		GetText( weapon, weapon.PrintName ) ?? MissingNames.GetValueOrDefault( weapon.ClassName );

	/// <summary>The icon in the game's own menus, where weapons point right. Null if there is none.</summary>
	internal Texture GetIcon( WeaponScriptData weapon ) => _mount.EquipmentIcons.Find( weapon.ClassName );

	/// <summary>The same icon mirrored for the weapon bar, where weapons point left.</summary>
	internal Texture GetBarIcon( WeaponScriptData weapon ) => _mount.EquipmentIcons.Find( weapon.ClassName, true );

	/// <summary>The year in which a weapon was first made, or null if unknown. A pair of guns has the year of the single gun.</summary>
	internal int? GetYear( string weapon )
	{
		const string pair = "weapon_dual_";
		if ( _years.TryGetValue( weapon, out var year ) ) return year;
		if ( !weapon.StartsWith( pair, StringComparison.OrdinalIgnoreCase ) ) return null;
		return _years.TryGetValue( $"weapon_{weapon[pair.Length..]}", out year ) ? year : null;
	}

	/// <summary>By name, in the order of the card. Empty for things without a history, such as fists and bandages.</summary>
	internal Dictionary<string, string> GetFacts( WeaponScriptData weapon )
	{
		var facts = new Dictionary<string, string>();
		void Add( string name, string value )
		{
			if ( value is not null ) facts[name] = value;
		}

		var caliber = GetText( weapon, weapon.Caliber );
		var hasOrigin = weapon.AddOn is not null || weapon.Origin is ['#', ..];
		var origin = hasOrigin && weapon.Origin != "#not_available" ? GetText( weapon, weapon.Origin ) : null;
		var year = GetYear( weapon.ClassName )?.ToString();
		if ( (caliber ?? origin ?? year) is null ) return facts;

		var type = weapon.WeaponType?.ToLowerInvariant();
		// The game has no text for the type "c4", which is also that of dynamite.
		Add( "Weapon type", GetText( type == "c4" ? "Grenade" : weapon.WeaponType ) );
		Add( "Fire types", FormatFireTypes( weapon, type ) );
		Add( "Caliber", caliber );
		Add( "Country of origin", origin );
		Add( "First produced", year );
		// A rifle grenade's script includes the weight of the rifle.
		if ( weapon.Mass > 0 && type != "riflegrenade" ) Add( "Weight", $"{weapon.Mass * 2.20462f:0.0} lb ({weapon.Mass:0.##} kg)" );
		// Rifles with a launcher, and those launchers, have both speeds in their scripts.
		var speed = IsLauncher( type ) || type is "crossbow" or "flaregun" ? weapon.LaunchSpeed : weapon.MuzzleVelocity;
		if ( speed > 0 ) Add( "Muzzle velocity", $"{speed * 3.28084f:N0} ft/s ({speed:N0} m/s)" );
		Add( "Rate of fire", FormatFireRate( weapon ) );
		var hasSpare = weapon.PrimaryReserveMax is > 0;
		if ( weapon.ClipSize > 0 )
			Add( "Capacity", hasSpare ? $"{weapon.ClipSize}, and {weapon.PrimaryReserveMax} spare" : $"{weapon.ClipSize}" );
		Add( "Damage", FormatDamage( weapon, type ) );
		if ( weapon.FuseTimeRange.y > 0 && type is not "riflegrenade" )
		{
			var (shortest, longest) = (weapon.FuseTimeRange.x, weapon.FuseTimeRange.y);
			Add( "Fuse", shortest < longest ? $"{shortest:0.#} to {longest:0.#} seconds" : $"{longest:0.#} seconds" );
		}
		return facts;
	}

	/// <summary>The game's own words for the ways a weapon can fire. Null if it has none.</summary>
	string FormatFireTypes( WeaponScriptData weapon, string type )
	{
		if ( weapon.Barrels > 1 ) return GetText( "vietnam_fire_mode_single_all" );
		if ( FiresSingleShots( weapon, type ) ) return GetText( "vietnam_fire_mode_single" );
		if ( weapon.Modes.Contains( FireModes.SingleAction ) )
			return GetText( (weapon.Modes.Contains( FireModes.DoubleAction ), weapon.Modes.Contains( FireModes.Fanning )) switch
			{
				(true, true) => "vietnam_weapon_rev_all",
				(true, false) => "vietnam_weapon_rev_double",
				(false, true) => "vietnam_weapon_rev_single_fan",
				_ => "vietnam_weapon_rev_single"
			} );
		var modes = weapon.Modes.Select( mode => GetText( mode switch
		{
			FireModes.Auto => "vietnam_weapon_auto",
			FireModes.Semi => "vietnam_weapon_semi",
			FireModes.Burst => "vietnam_weapon_burst",
			FireModes.Fast => "vietnam_fire_mode_fast",
			_ => "vietnam_fire_mode_slow"
		} ) ).OfType<string>().ToArray();
		return modes.Length > 0 ? string.Join( " | ", modes ) : null;
	}

	/// <summary>Whether a weapon has to be loaded or cycled by hand after each shot.</summary>
	static bool FiresSingleShots( WeaponScriptData weapon, string type )
	{
		if ( IsLauncher( type ) ) return true;
		if ( weapon.Modes is not [FireModes.Semi] ) return false;
		if ( type is "boltactionrifle" or "ptrd" or "crossbow" or "flaregun" ) return true;
		// The Auto-5 is the only semi-automatic shotgun.
		return type == "shotgun" && weapon.RulesName != "weapon_auto5" || ManuallyCycled.Contains( weapon.RulesName );
	}

	/// <summary>Null unless the gun fires while the trigger is held. For others the rate only limits how fast a player can click.</summary>
	static string FormatFireRate( WeaponScriptData weapon )
	{
		if ( IsLauncher( weapon.WeaponType?.ToLowerInvariant() ) || weapon.CycleTime is not > 0 ) return null;
		if ( !weapon.Modes.Any( mode => mode is FireModes.Auto or FireModes.Fast or FireModes.Slow or FireModes.Burst ) ) return null;
		var rate = $"{60 / weapon.CycleTime.Value:0} rpm";
		var hasSlowRate = weapon.Modes.Contains( FireModes.Slow );
		return hasSlowRate && weapon.ModeIntervals.GetValueOrDefault( FireModes.Slow ) is > 0 and var interval
			? $"{60 / interval:0} or {rate}" : rate;
	}

	static bool IsLauncher( string type ) => type is "grenadelauncher" or "rocketlauncher" or "riflegrenade";

	/// <summary>Null where a number would mean nothing.</summary>
	static string FormatDamage( WeaponScriptData weapon, string type )
	{
		// Per inch.
		const float feet = 1 / 12f, meters = 0.0254f;
		if ( IsLauncher( type ) || type is "grenade" or "incendiary" or "mine" or "c4" )
		{
			if ( weapon is not { ExplosionDamage: > 0, ExplosionRadius: > 0 and var radius } ) return null;
			return $"{weapon.ExplosionDamage:0} within {radius * feet:0} ft ({radius * meters:0.0} m)";
		}
		// Flames and the chainsaw do their damage many times a second, so one tick of it says little.
		if ( weapon.ScriptDamage is not > 0 || type is "flamethrower" or "chainsaw" or "smokegrenade" or "equipment" ) return null;
		if ( weapon.Bullets > 1 ) return $"{weapon.ScriptDamage:0} for each of {weapon.Bullets} pellets";
		var damage = $"{weapon.ScriptDamage:0}";
		return type == "melee" && weapon.AlternateDamage > 0 ? $"{damage}, heavy swing {weapon.AlternateDamage:0}" : damage;
	}
}
