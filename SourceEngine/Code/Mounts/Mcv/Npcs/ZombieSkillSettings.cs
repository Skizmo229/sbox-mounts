using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Source1.Mcv;

/// <summary>The zombies' numbers from the installed game's cfg/zombie_skill.cfg.</summary>
sealed class ZombieSkillSettings
{
	readonly Dictionary<string, float> _values = new( StringComparer.OrdinalIgnoreCase );

	/// <summary>Every line of the file has the name of a setting and its number, both with or without quotation marks.</summary>
	internal static ZombieSkillSettings Read()
	{
		var settings = new ZombieSkillSettings();
		if ( Sandbox.Mounting.Directory.Get( McvMount.Ident ) is not SourceGameMount mount
			|| !mount.TryOpenContentFile( "cfg/zombie_skill.cfg", out var stream ) ) return settings;
		using var reader = new System.IO.StreamReader( stream );
		while ( reader.ReadLine() is { } line )
		{
			var match = Regex.Match( line, "^\\s*\"?(\\w+)\"?\\s+\"?([-+0-9.]+)\"?" );
			if ( match.Success
				&& float.TryParse( match.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var value ) )
				settings._values[match.Groups[1].Value] = value;
		}
		return settings;
	}

	/// <param name="name">Name of the setting without "zombie_".</param>
	/// <param name="fallback">For a setting that the installed game doesn't have.</param>
	internal float this[string name, float fallback] => _values.TryGetValue( $"zombie_{name}", out var value ) ? value : fallback;
}
