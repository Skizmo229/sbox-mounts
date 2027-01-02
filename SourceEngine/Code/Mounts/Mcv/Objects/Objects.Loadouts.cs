namespace Source1.Mcv;

// What loadout crates have in them.
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>By <see cref="Army.Id"/> and whether the setting for all weapons of the war is on.</summary>
	readonly Dictionary<(string Army, bool HasArsenal), Loadouts> _ww2CrateLoadouts = [];

	/// <summary>What loadout crates offer. Those of the Second World War have lists of their own (<see cref="Ww2CrateLoadouts"/>).</summary>
	internal Loadouts GetCrateLoadouts( Army army )
	{
		if ( Ww2CrateLoadouts.FindText( army ) is not { } text ) return GetLoadouts( army );
		var hasArsenal = SoldierWeaponPicker.AllWw2Weapons;
		if ( _ww2CrateLoadouts.TryGetValue( (army.Id, hasArsenal), out var loadouts ) ) return loadouts;
		if ( GetDefaultLoadouts( army ) is not { } defaults ) return null;
		var file = ScriptManifest.Parse( text, army.Id, message => Log.Trace( message ) ).FirstOrDefault( node => node.IsBlock );
		loadouts = defaults.With( file );
		if ( hasArsenal && Ww2Arsenal.CreateFor( army, _weaponScripts, WeaponFacts ) is { } arsenal ) loadouts = loadouts.With( arsenal );
		return _ww2CrateLoadouts[(army.Id, hasArsenal)] = loadouts;
	}
}
