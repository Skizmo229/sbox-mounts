namespace Source1.Mcv;

// What soldiers can carry and wear.
public sealed partial class MilitaryConflictVietnam
{
	Loadouts _vietnamLoadouts;

	/// <summary>Default loadouts of both armies of the Vietnam War, or null until the game's files can be read.</summary>
	internal Loadouts VietnamLoadouts => _vietnamLoadouts ??= ReadKeyValues( "resource/vietnam_loadout.txt" ) is { } loadout
		? new( loadout, ReadKeyValues( "resource/vietnam_loadout_outfits.txt" ) ) : null;

	/// <summary>Default loadouts of the armies of the Second World War, by <see cref="Army.Id"/>.</summary>
	readonly Dictionary<string, Loadouts> _ww2Loadouts = [];
	/// <summary>Loadouts that the server's settings ask for instead, by their file or by <see cref="Army.Id"/>.</summary>
	readonly Dictionary<string, Loadouts> _overriddenLoadouts = [];

	/// <summary>What an army's soldiers can carry and wear under the server's settings. Null if the game doesn't have the file.</summary>
	internal Loadouts GetLoadouts( Army army )
	{
		if ( GetDefaultLoadouts( army ) is not { } defaults ) return null;
		var isWw2 = army?.IsWw2 == true;
		var key = isWw2
			? SoldierWeaponPicker.AllWw2Weapons ? army.Id : null
			: SoldierWeaponPicker.VietnamLoadoutOverride;
		if ( key is null ) return defaults;
		if ( _overriddenLoadouts.TryGetValue( key, out var loadouts ) ) return loadouts;

		if ( isWw2 )
		{
			var arsenal = Ww2Arsenal.CreateFor( army, _weaponScripts, WeaponFacts );
			loadouts = arsenal is null ? defaults : defaults.With( arsenal );
		}
		else
		{
			// The game's special loadout has two grave accents behind one of its values. Nothing after them could be read without this.
			var weapons = ReadKeyValues( key, "`" );
			loadouts = weapons is null ? defaults : defaults.With( weapons );
		}
		return _overriddenLoadouts[key] = loadouts;
	}

	/// <summary>What an army's soldiers can carry and wear if the server's settings aren't changed.</summary>
	internal Loadouts GetDefaultLoadouts( Army army )
	{
		if ( army is null || !army.IsWw2 ) return VietnamLoadouts;
		if ( _ww2Loadouts.TryGetValue( army.Id, out var loadouts ) ) return loadouts;
		var file = army.LoadoutFile is { } path ? ReadKeyValues( path )
			: ScriptManifest.Parse( Army.SovietLoadout, army.Id, message => Log.Trace( message ) ).FirstOrDefault( node => node.IsBlock );
		return file is null ? null : _ww2Loadouts[army.Id] = new( file, null );
	}
}
