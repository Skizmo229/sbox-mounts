using System;

namespace Source1.Mcv;

/// <summary>
/// What the game's files say about each weapon: its script, the English texts that the script points to, and the game's table of when each one
/// was first made. Whatever they don't say is left out.
/// </summary>
internal sealed class WeaponFacts
{
	const string Texts = "resource/vietnam_english.txt", Years = "resource/loadouts/mcv_weapon_by_year.csv", Icons = "materials/panorama/images/icons/equipment";
	/// <summary>Whether a texture is one of the game's pictures, by its path.</summary>
	internal static bool IsIcon( string path ) => path?.Contains( Icons, StringComparison.OrdinalIgnoreCase ) == true && path.StartsWith( "mount://mcv/", StringComparison.OrdinalIgnoreCase );
	/// <summary>Whether it's one of them the way the game draws it, and not turned to point left.</summary>
	internal static bool IsPicture( string path ) => IsIcon( path ) && !path.Contains( ".svg.left." );

	readonly MilitaryConflictVietnam _mount;
	readonly IReadOnlyDictionary<string, string> _texts;
	readonly Dictionary<string, int> _years = new( StringComparer.OrdinalIgnoreCase );
	readonly Dictionary<string, Texture> _icons = [];

	internal WeaponFacts( MilitaryConflictVietnam mount, VmtNode texts )
	{
		_mount = mount;
		_texts = texts.GetBlock( "Tokens" )?.Values ?? texts.Values;
		if ( !mount.TryOpenContentFile( Years, out var stream ) ) return;
		using var reader = new System.IO.StreamReader( stream );
		// Its name, the year, where that is from, and the scripts it goes for. The ones nobody can put a year to have 0.
		foreach ( var row in reader.ReadToEnd().Split( '\n' ).Select( line => line.Split( ',' ) ) )
			if ( row.Length >= 4 && int.TryParse( row[1], out var year ) && year > 0 )
				foreach ( var weapon in row[^1].Split( ';', StringSplitOptions.TrimEntries ) ) _years[weapon] = year;
	}

	/// <summary>Null until the game's files can be read.</summary>
	internal static WeaponFacts Read( MilitaryConflictVietnam mount ) => mount.ReadResource( Texts ) is { } texts ? new( mount, texts ) : null;

	/// <summary>One of the game's English texts by its name, or null if it has none.</summary>
	internal string Text( string name ) => name is not null && _texts.TryGetValue( name.TrimStart( '#' ), out var text ) && text.Length > 0 ? text : null;

	/// <summary>
	/// For the guns whose script points to a text that the game doesn't have. The Cobra and the Rhogun are Rhodesian guns of those names, and
	/// the others are put together the way that the game names a belt, a pair or a SOG gun.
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

	/// <summary>What the game calls it. Several can have the one name.</summary>
	internal string Name( ScriptWeapon weapon ) => Text( weapon.PrintName ) ?? Unnamed.GetValueOrDefault( weapon.ClassName );

	/// <summary>Letters on these two are drawn in reverse, so they are only right the other way round.</summary>
	static bool IsBackwards( string name ) => name.ToLowerInvariant() is "weapon_mk3a2" or "weapon_stielhand_explosive";

	/// <summary>The picture that the game has for it in its own menus, pointing right, or null.</summary>
	internal Texture Icon( ScriptWeapon weapon ) => Icon( weapon.ClassName );

	/// <summary>The same by its name, for things that aren't weapons but have a picture too.</summary>
	internal Texture Icon( string name ) => Icon( name, IsBackwards( name ) );

	/// <summary>The same picture for the weapon bar, where weapons point left.</summary>
	internal Texture BarIcon( ScriptWeapon weapon ) => Icon( weapon.ClassName, true );

	Texture Icon( string name, bool mirrored )
	{
		var file = $"{Icons}/{name.ToLowerInvariant()}.svg";
		var path = $"mount://{_mount.Ident}/{file}{(mirrored ? ".left" : "")}.vtex";
		if ( _icons.TryGetValue( path, out var icon ) && icon.IsValid() ) return icon;
		return _mount.GetContentPath( file ) is null ? null : _icons[path] = VectorIconLoader.Draw( _mount, file, path, square: false, mirrored );
	}

	/// <summary>When it was first made. A pair is two of the one gun.</summary>
	internal int? Year( string weapon )
	{
		const string pair = "weapon_dual_";
		return _years.TryGetValue( weapon, out var year ) || (weapon.StartsWith( pair, StringComparison.OrdinalIgnoreCase ) && _years.TryGetValue( $"weapon_{weapon[pair.Length..]}", out year )) ? year : null;
	}

	/// <summary>In the order that they are shown in. Empty for what has no history, such as bare hands and a box of bandages.</summary>
	internal Dictionary<string, string> About( ScriptWeapon weapon )
	{
		var facts = new Dictionary<string, string>();
		void Add( string name, string value )
		{
			if ( value is not null ) facts[name] = value;
		}

		var (caliber, origin, year) = (Text( weapon.Caliber ), weapon.Origin is ['#', ..] and not "#not_available" ? Text( weapon.Origin ) : null, Year( weapon.ClassName )?.ToString());
		if ( (caliber ?? origin ?? year) is null ) return facts;

		var type = weapon.WeaponType?.ToLowerInvariant();
		// The game has no text for the type of its charges.
		Add( "Weapon type", Text( type == "c4" ? "Grenade" : weapon.WeaponType ) );
		Add( "Fire types", FireTypes( weapon, type ) );
		Add( "Caliber", caliber );
		Add( "Country of origin", origin );
		Add( "First produced", year );
		// A rifle grenade's is that of its rifle too.
		if ( weapon.Mass > 0 && type != "riflegrenade" ) Add( "Weight", $"{weapon.Mass * 2.20462f:0.0} lb ({weapon.Mass:0.##} kg)" );
		// The script of a rifle with a launcher under it, and of that launcher, have the speeds of both.
		var speed = IsLauncher( type ) || type is "crossbow" or "flaregun" ? weapon.LaunchSpeed : weapon.MuzzleSpeed;
		if ( speed > 0 ) Add( "Muzzle velocity", $"{speed * 3.28084f:N0} ft/s ({speed:N0} m/s)" );
		Add( "Rate of fire", FireRate( weapon ) );
		if ( weapon.ClipSize > 0 ) Add( "Capacity", weapon.PrimaryReserveMax is > 0 and var spare ? $"{weapon.ClipSize}, and {spare} spare" : $"{weapon.ClipSize}" );
		Add( "Damage", Damage( weapon, type ) );
		if ( weapon.Fuse.y > 0 && type is not "riflegrenade" )
			Add( "Fuse", weapon.Fuse.x < weapon.Fuse.y ? $"{weapon.Fuse.x:0.#} to {weapon.Fuse.y:0.#} seconds" : $"{weapon.Fuse.y:0.#} seconds" );
		return facts;
	}

	static bool IsLauncher( string type ) => type is "grenadelauncher" or "rocketlauncher" or "riflegrenade";

	/// <summary>Of a gun that fires on by itself. For the others, it's only how fast the game lets one be fired.</summary>
	static string FireRate( ScriptWeapon weapon )
	{
		if ( IsLauncher( weapon.WeaponType?.ToLowerInvariant() ) || weapon.CycleTime is not > 0 || !weapon.Modes.Any( mode => mode is FireModes.Auto or FireModes.Fast or FireModes.Slow or FireModes.Burst ) ) return null;
		var rate = $"{60 / weapon.CycleTime.Value:0} rpm";
		return weapon.Modes.Contains( FireModes.Slow ) && weapon.ModeDelays.GetValueOrDefault( FireModes.Slow ) is > 0 and var slow ? $"{60 / slow:0} or {rate}" : rate;
	}

	/// <summary>Guns worked by hand between shots whose type doesn't say so. The game's menu names them one by one as well.</summary>
	static readonly HashSet<string> WorkedByHand = ["weapon_m38s", "weapon_m1903s", "weapon_m40", "weapon_kar98k_s", "weapon_vz54s", "weapon_welrod", "weapon_type67", "weapon_vcpistol"];

	string FireTypes( ScriptWeapon weapon, string type )
	{
		if ( weapon.Barrels > 1 ) return Text( "vietnam_fire_mode_single_all" );
		if ( IsLauncher( type ) || weapon.Modes is [FireModes.Semi] && (type is "boltactionrifle" or "ptrd" or "crossbow" or "flaregun" || type == "shotgun" && weapon.ClassName != "weapon_auto5"
			|| WorkedByHand.Contains( weapon.ClassName )) ) return Text( "vietnam_fire_mode_single" );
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

	static string Damage( ScriptWeapon weapon, string type )
	{
		const float feet = 1 / 12f, meters = 0.0254f;
		if ( IsLauncher( type ) || type is "grenade" or "incendiary" or "mine" or "c4" )
			return weapon is { ExplosionDamage: > 0, ExplosionRadius: > 0 and var radius } ? $"{weapon.ExplosionDamage:0} within {radius * feet:0} ft ({radius * meters:0.0} m)" : null;
		// Flames and the saw do theirs many times a second.
		if ( weapon.ScriptDamage is not > 0 || type is "flamethrower" or "chainsaw" or "smokegrenade" or "equipment" ) return null;
		if ( weapon.Bullets > 1 ) return $"{weapon.ScriptDamage:0} for each of {weapon.Bullets} pellets";
		return type == "melee" && weapon.AlternateDamage > 0 ? $"{weapon.ScriptDamage:0}, heavy swing {weapon.AlternateDamage:0}" : $"{weapon.ScriptDamage:0}";
	}
}
