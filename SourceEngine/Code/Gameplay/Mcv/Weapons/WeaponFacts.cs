using System;

namespace Source1.Mcv;

/// <summary>
/// What the game's files say about each weapon, for its card: the numbers in its script, the English texts that the script points to, and
/// the game's table of when each weapon was first made. Facts that the files don't have are left out.
/// </summary>
internal sealed class WeaponFacts
{
	const string Texts = "resource/vietnam_english.txt", Years = "resource/loadouts/mcv_weapon_by_year.csv";
	readonly MilitaryConflictVietnam _mount;
	readonly IReadOnlyDictionary<string, string> _texts;
	/// <summary>The year each weapon was first made, by its class.</summary>
	readonly Dictionary<string, int> _years = new( StringComparer.OrdinalIgnoreCase );

	internal WeaponFacts( MilitaryConflictVietnam mount, VmtNode texts )
	{
		_mount = mount;
		_texts = texts.GetBlock( "Tokens" )?.Values ?? texts.Values;
		if ( !mount.TryOpenContentFile( Years, out var stream ) ) return;
		using var reader = new System.IO.StreamReader( stream );
		// A row has the weapon's name, the year, where the year is from, and last the classes of the scripts it is for, with semicolons
		// between them. The year is 0 for a weapon whose year nobody knows.
		foreach ( var row in reader.ReadToEnd().Split( '\n' ).Select( line => line.Split( ',' ) ) )
			if ( row.Length >= 4 && int.TryParse( row[1], out var year ) && year > 0 )
				foreach ( var weapon in row[^1].Split( ';', StringSplitOptions.TrimEntries ) ) _years[weapon] = year;
	}

	/// <summary>Reads the game's texts and years, or returns null while the game's files can't be read.</summary>
	internal static WeaponFacts Read( MilitaryConflictVietnam mount ) =>
		mount.ReadResource( Texts ) is { } texts ? new( mount, texts ) : null;

	/// <summary>One of the game's English texts by its name, or null if the game doesn't have it.</summary>
	internal string Text( string name ) =>
		name is not null && _texts.TryGetValue( name.TrimStart( '#' ), out var text ) && text.Length > 0 ? text : null;

	/// <summary>
	/// The names of the guns whose script points to a text that the game doesn't have. The Cobra and the Rhogun are Rhodesian guns of those
	/// names. The others are put together the way the game names a gun with a belt, a pair or a SOG gun.
	/// </summary>
	static readonly Dictionary<string, string> Unnamed = new( StringComparer.OrdinalIgnoreCase )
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

	/// <summary>What the game calls a weapon, or null if it has no name for it. Several weapons can have the same name.</summary>
	internal string Name( ScriptWeapon weapon ) => Text( weapon.PrintName ) ?? Unnamed.GetValueOrDefault( weapon.ClassName );

	/// <summary>The picture of a weapon in the game's own menus, where it points right. Null if there is none.</summary>
	internal Texture Icon( ScriptWeapon weapon ) => _mount.Pictures.Of( weapon.ClassName );

	/// <summary>The same picture for the weapon bar, where weapons point left.</summary>
	internal Texture BarIcon( ScriptWeapon weapon ) => _mount.Pictures.Of( weapon.ClassName, true );

	/// <summary>The year a weapon was first made, or null if the game doesn't say. A pair of guns has the year of the single gun.</summary>
	internal int? Year( string weapon )
	{
		const string pair = "weapon_dual_";
		if ( _years.TryGetValue( weapon, out var year ) ) return year;
		if ( !weapon.StartsWith( pair, StringComparison.OrdinalIgnoreCase ) ) return null;
		return _years.TryGetValue( $"weapon_{weapon[pair.Length..]}", out year ) ? year : null;
	}

	/// <summary>
	/// The facts about a weapon by their names, in the order the card shows them. Empty for what has no history, such as bare hands and a
	/// box of bandages.
	/// </summary>
	internal Dictionary<string, string> About( ScriptWeapon weapon )
	{
		var facts = new Dictionary<string, string>();
		void Add( string name, string value )
		{
			if ( value is not null ) facts[name] = value;
		}

		var caliber = Text( weapon.Caliber );
		var origin = weapon.Origin is ['#', ..] and not "#not_available" ? Text( weapon.Origin ) : null;
		var year = Year( weapon.ClassName )?.ToString();
		if ( (caliber ?? origin ?? year) is null ) return facts;

		var type = weapon.WeaponType?.ToLowerInvariant();
		// The game has no text for the type of C4 and dynamite.
		Add( "Weapon type", Text( type == "c4" ? "Grenade" : weapon.WeaponType ) );
		Add( "Fire types", FireTypes( weapon, type ) );
		Add( "Caliber", caliber );
		Add( "Country of origin", origin );
		Add( "First produced", year );
		// The weight in the script of a rifle grenade includes its rifle.
		if ( weapon.Mass > 0 && type != "riflegrenade" ) Add( "Weight", $"{weapon.Mass * 2.20462f:0.0} lb ({weapon.Mass:0.##} kg)" );
		// The scripts of a rifle with a launcher under it and of that launcher have the speeds of both the bullet and the grenade.
		var speed = IsLauncher( type ) || type is "crossbow" or "flaregun" ? weapon.LaunchSpeed : weapon.MuzzleSpeed;
		if ( speed > 0 ) Add( "Muzzle velocity", $"{speed * 3.28084f:N0} ft/s ({speed:N0} m/s)" );
		Add( "Rate of fire", FireRate( weapon ) );
		var hasSpare = weapon.PrimaryReserveMax is > 0;
		if ( weapon.ClipSize > 0 )
			Add( "Capacity", hasSpare ? $"{weapon.ClipSize}, and {weapon.PrimaryReserveMax} spare" : $"{weapon.ClipSize}" );
		Add( "Damage", Damage( weapon, type ) );
		if ( weapon.Fuse.y > 0 && type is not "riflegrenade" )
		{
			var (shortest, longest) = (weapon.Fuse.x, weapon.Fuse.y);
			Add( "Fuse", shortest < longest ? $"{shortest:0.#} to {longest:0.#} seconds" : $"{longest:0.#} seconds" );
		}
		return facts;
	}

	static bool IsLauncher( string type ) => type is "grenadelauncher" or "rocketlauncher" or "riflegrenade";

	/// <summary>
	/// The rate of a gun that goes on firing while the trigger is held, or null for others. For those, the script's rate is only how fast
	/// the game lets the player fire.
	/// </summary>
	static string FireRate( ScriptWeapon weapon )
	{
		if ( IsLauncher( weapon.WeaponType?.ToLowerInvariant() ) || weapon.CycleTime is not > 0 ) return null;
		if ( !weapon.Modes.Any( mode => mode is FireModes.Auto or FireModes.Fast or FireModes.Slow or FireModes.Burst ) ) return null;
		var rate = $"{60 / weapon.CycleTime.Value:0} rpm";
		var hasSlowRate = weapon.Modes.Contains( FireModes.Slow );
		return hasSlowRate && weapon.ModeDelays.GetValueOrDefault( FireModes.Slow ) is > 0 and var slow ? $"{60 / slow:0} or {rate}" : rate;
	}

	/// <summary>
	/// Guns that are worked by hand between shots, but whose type doesn't say so. The game's menu names them one by one as well.
	/// </summary>
	static readonly HashSet<string> WorkedByHand =
	[
		"weapon_m38s", "weapon_m1903s", "weapon_m40", "weapon_kar98k_s", "weapon_vz54s", "weapon_welrod", "weapon_type67", "weapon_vcpistol"
	];

	/// <summary>Whether a weapon has to be loaded or worked by hand after each shot.</summary>
	static bool FiresSingleShots( ScriptWeapon weapon, string type )
	{
		if ( IsLauncher( type ) ) return true;
		if ( weapon.Modes is not [FireModes.Semi] ) return false;
		if ( type is "boltactionrifle" or "ptrd" or "crossbow" or "flaregun" ) return true;
		// The Auto-5 is the one shotgun that loads itself.
		return type == "shotgun" && weapon.ClassName != "weapon_auto5" || WorkedByHand.Contains( weapon.ClassName );
	}

	/// <summary>The game's texts for how a weapon can fire, or null if it has none.</summary>
	string FireTypes( ScriptWeapon weapon, string type )
	{
		if ( weapon.Barrels > 1 ) return Text( "vietnam_fire_mode_single_all" );
		if ( FiresSingleShots( weapon, type ) ) return Text( "vietnam_fire_mode_single" );
		if ( weapon.Modes.Contains( FireModes.SingleAction ) )
			return Text( (weapon.Modes.Contains( FireModes.DoubleAction ), weapon.Modes.Contains( FireModes.Fanning )) switch
			{
				(true, true) => "vietnam_weapon_rev_all",
				(true, false) => "vietnam_weapon_rev_double",
				(false, true) => "vietnam_weapon_rev_single_fan",
				_ => "vietnam_weapon_rev_single"
			} );
		var modes = weapon.Modes.Select( mode => Text( mode switch
		{
			FireModes.Auto => "vietnam_weapon_auto",
			FireModes.Semi => "vietnam_weapon_semi",
			FireModes.Burst => "vietnam_weapon_burst",
			FireModes.Fast => "vietnam_fire_mode_fast",
			_ => "vietnam_fire_mode_slow"
		} ) ).OfType<string>().ToArray();
		return modes.Length > 0 ? string.Join( " | ", modes ) : null;
	}

	/// <summary>The damage of a weapon as its card says it, or null where a number would tell nothing.</summary>
	static string Damage( ScriptWeapon weapon, string type )
	{
		// How long a unit is, in feet and in meters.
		const float feet = 1 / 12f, meters = 0.0254f;
		if ( IsLauncher( type ) || type is "grenade" or "incendiary" or "mine" or "c4" )
		{
			if ( weapon is not { ExplosionDamage: > 0, ExplosionRadius: > 0 and var radius } ) return null;
			return $"{weapon.ExplosionDamage:0} within {radius * feet:0} ft ({radius * meters:0.0} m)";
		}
		// Flames and the chainsaw do their damage many times a second.
		if ( weapon.ScriptDamage is not > 0 || type is "flamethrower" or "chainsaw" or "smokegrenade" or "equipment" ) return null;
		if ( weapon.Bullets > 1 ) return $"{weapon.ScriptDamage:0} for each of {weapon.Bullets} pellets";
		var damage = $"{weapon.ScriptDamage:0}";
		return type == "melee" && weapon.AlternateDamage > 0 ? $"{damage}, heavy swing {weapon.AlternateDamage:0}" : damage;
	}
}
