using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>
/// The menu of a <see cref="LoadoutCrate"/>. It lists the classes, the slots of the chosen class and what can go in the open slot, and
/// shows what the game says about the weapon in that slot. Every class remembers what the player last took for it.
/// </summary>
[Hide]
public sealed class LoadoutMenu : StationMenu
{
	const string DetailsStyle = """
		.about { flex-direction: column; flex-grow: 1; flex-shrink: 1; margin-left: 12px; padding: 20px;
			border-radius: 6px; overflow: hidden; background-image: linear-gradient( to bottom, #4a5046, #23261f ); }
		""";

	LoadoutCrate _crate;
	Armory _armory;
	LoadoutChoice _loadout;
	/// <summary>What was chosen for the other classes since the menu was opened.</summary>
	readonly Dictionary<string, LoadoutChoice> _unsavedLoadouts = [];
	ChoicePicker<LoadoutChoice> _picker;
	Panel _details;
	/// <summary>The script name of the weapon in the details.</summary>
	string _shownWeapon;

	private protected override string Style => ChoicePicker<LoadoutChoice>.Style + WeaponCard.FactsStyle + DetailsStyle;
	private protected override string Heading =>
		$"{_crate.Army.Title} Loadout{(_crate.Role is { } role ? $": {_armory.GetClassTitle( role )}" : "")}";

	/// <summary>The cookie with the class that the player last took. Those with the weapons of each class start with this.</summary>
	string CookieName => $"mcv.loadout.{(_crate.Army.IsWw2 ? "crate." : "")}{_crate.ArmyId}";

	private protected override bool Prepare( EquipmentStation station ) =>
		(_crate = station as LoadoutCrate) is not null && (_armory = Armory.Create( station.Army )) is not null;

	private protected override void Build( Panel middle )
	{
		_picker = new( middle ) { OnChosen = SelectLoadout, OnOpened = _ => UpdateDetails() };
		_details = new( middle, "about" );
		AddButton( "Random", () => SelectLoadout( _armory.CreateRandom( _crate.Role ?? _loadout.Role ) ) );
		AddButton( "Equip", Equip ).AddClass( "main" );
		SelectLoadout( LoadSaved( _crate.Role ?? Game.Cookies.GetString( CookieName, Loadouts.Roles[0] ) ) );
	}

	LoadoutChoice LoadSaved( string role ) => LoadoutChoice.Parse( Game.Cookies.GetString( $"{CookieName}.{role}", null ) );

	/// <summary>Selects a loadout, or the nearest one that the game allows.</summary>
	void SelectLoadout( LoadoutChoice loadout )
	{
		// What the player had chosen for another class is still there when they come back to that class.
		if ( _loadout is not null && loadout?.Role != _loadout.Role ) _unsavedLoadouts[_loadout.Role] = _loadout;
		_loadout = _armory.MakeValid( loadout, _crate.Role );
		_picker.Show( _armory.GetCategories( _loadout, _crate.Role,
			role => _unsavedLoadouts.GetValueOrDefault( role ) ?? LoadSaved( role ) ), _loadout );
		UpdateDetails();
	}

	/// <summary>Shows the weapon in the open slot, if it isn't shown already.</summary>
	void UpdateDetails()
	{
		var name = Armory.GetWeaponInSlot( _loadout, _picker.OpenCategory.Title );
		if ( name == _shownWeapon ) return;
		_shownWeapon = name;
		_details.DeleteChildren( true );
		if ( _armory.FindScript( name ) is not { } script || WeaponOptions.Facts is not { } facts ) return;
		var gun = MilitaryConflictVietnam.IsGun( script ) ? script : null;
		WeaponCard.WriteFacts( _details, facts.GetIcon( script ), _armory.GetWeaponTitle( name ), facts.GetFacts( script ), gun );
	}

	/// <summary>Saves the choice and closes the menu.</summary>
	void Equip()
	{
		var loadoutJson = Json.Serialize( _loadout );
		Game.Cookies.SetString( CookieName, _loadout.Role );
		Game.Cookies.SetString( $"{CookieName}.{_loadout.Role}", loadoutJson );
		_crate.Equip( Player.GameObject, loadoutJson );
		GameObject.Destroy();
	}
}
