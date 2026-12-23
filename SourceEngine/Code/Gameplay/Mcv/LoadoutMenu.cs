using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>
/// The menu of a <see cref="LoadoutCrate"/>: the classes and the slots of the chosen one, what can go in the slot they look at, and what the game
/// says about the weapon in it. Every class keeps what was last taken for it.
/// </summary>
[Hide]
public sealed class LoadoutMenu : StandMenu
{
	const string About = """
		.about { flex-direction: column; flex-grow: 1; flex-shrink: 1; margin-left: 12px; padding: 20px; border-radius: 6px; overflow: hidden; background-image: linear-gradient( to bottom, #4a5046, #23261f ); }
		""";

	LoadoutCrate _crate;
	Armory _armory;
	Arms _arms;
	ChoiceLists<Arms> _lists;
	Panel _about;
	string _described;

	private protected override string Style => ChoiceLists<Arms>.Style + WeaponCard.FactsStyle + About;
	private protected override string Heading => $"{_crate.Army.Title} Loadout{(_crate.Role is { } role ? $": {_armory.ClassOf( role )}" : "")}";

	private protected override bool Prepare( SoldierStand stand ) => (_crate = stand as LoadoutCrate) is not null && (_armory = Armory.Of( stand.Army )) is not null;

	string Saved => $"mcv.loadout.{_crate.Side}";

	Arms Last( string role ) => Arms.Read( Game.Cookies.GetString( $"{Saved}.{role}", null ) );

	private protected override void Build( Panel middle )
	{
		_lists = new( middle ) { Chosen = Try, Opened = _ => Describe() };
		_about = new( middle, "about" );
		AddButton( "Random", () => Try( _armory.Random( _crate.Role ?? _arms.Role ) ) );
		AddButton( "Equip", Equip ).AddClass( "main" );
		Try( Last( _crate.Role ?? Game.Cookies.GetString( Saved, Loadouts.Roles[0] ) ) );
	}

	void Try( Arms arms )
	{
		// What they had chosen for the class before is still there when they come back to it.
		if ( _arms is not null && arms?.Role != _arms.Role ) _tried[_arms.Role] = _arms;
		_arms = _armory.Fit( arms, _crate.Role );
		_lists.Show( _armory.Shelves( _arms, _crate.Role, role => _tried.GetValueOrDefault( role ) ?? Last( role ) ), _arms );
		Describe();
	}

	readonly Dictionary<string, Arms> _tried = [];

	/// <summary>Shows the weapon in the slot that is open.</summary>
	void Describe()
	{
		var name = Armory.In( _arms, _lists.Open.Title );
		if ( name == _described ) return;
		_described = name;
		_about.DeleteChildren( true );
		if ( _armory.Script( name ) is not { } script || WeaponOptions.Facts is not { } facts ) return;
		WeaponCard.Describe( _about, facts.Icon( script ), _armory.NameOf( name ), facts.About( script ), MilitaryConflictVietnam.IsGun( script ) ? script : null );
	}

	void Equip()
	{
		var arms = Json.Serialize( _arms );
		Game.Cookies.SetString( Saved, _arms.Role );
		Game.Cookies.SetString( $"{Saved}.{_arms.Role}", arms );
		_crate.Equip( Player.GameObject, arms );
		GameObject.Destroy();
	}
}
