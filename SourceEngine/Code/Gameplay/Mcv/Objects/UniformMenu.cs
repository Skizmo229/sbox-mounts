using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>
/// The menu of a <see cref="UniformLocker"/>. It has a list of the kinds of things to wear, a list of what there is of the open kind, and a
/// soldier who wears everything that is chosen.
/// </summary>
[Hide]
public sealed class UniformMenu : StandMenu
{
	const string Picture = """
		.only { font-size: 15px; width: 390px; opacity: 0.7; padding: 10px; white-space: normal; }
		.look { position: relative; flex-grow: 1; flex-shrink: 1; margin-left: 12px; align-items: center; justify-content: center; border-radius: 6px; overflow: hidden; background-image: linear-gradient( to bottom, #4a5046, #23261f ); }
		.soldier { position: absolute; left: 0; top: 0; width: 100%; height: 100%; cursor: move; transition: opacity 0.15s; }
		.loading .soldier { opacity: 0; }
		.wait { font-size: 15px; opacity: 0; }
		.loading .wait { opacity: 0.7; }
		""";

	UniformLocker _locker;
	Wardrobe _wardrobe;
	/// <summary>What is chosen now.</summary>
	Look _look;
	ChoiceLists<Look> _lists;
	/// <summary>The panel with the soldier.</summary>
	Panel _frame;
	SoldierPreview _preview;

	private protected override string Style => ChoiceLists<Look>.Style + Picture;
	private protected override string Heading => $"{_locker.Army.Title} Uniforms";

	private protected override bool Prepare( SoldierStand stand ) =>
		(_locker = stand as UniformLocker) is not null && (_wardrobe = Wardrobe.Of( stand.Army )) is not null;

	/// <summary>
	/// What the menu starts with: what the player wears if it is of this army, or else what they last wore of it, or else something
	/// that one of the game's bots could wear.
	/// </summary>
	Look Start()
	{
		if ( PlayerSoldier.Of( Player.GameObject ) is { } soldier && soldier.Side == _locker.Side
			&& Look.Read( soldier.Face, soldier.Clothes ) is { } worn ) return worn;
		return Look.Read( Game.Cookies.GetString( $"{Saved}.face", null ), Game.Cookies.GetString( $"{Saved}.clothes", null ) )
			?? _wardrobe.Random( _locker.Role );
	}

	/// <summary>The name of the cookies that the player's last look is saved in. A locker that is set to a class has its own.</summary>
	string Saved => _locker.Role is { } role ? $"mcv.uniform.{_locker.Side}.{role}" : $"mcv.uniform.{_locker.Side}";

	private protected override void Build( Panel middle )
	{
		_look = _wardrobe.Fit( Start() );
		if ( _wardrobe.Shelves( _look ).Any() )
			_lists = new( middle ) { Chosen = Try, Opened = shelf => _preview.Frame( shelf.OnHead ) };
		else Write( middle, "only", "The game has one soldier for this army, in one uniform." );
		_frame = new( middle, "look loading" );
		Write( _frame, "wait", "Getting dressed..." );
		_preview = new() { Parent = _frame };
		_preview.AddClass( "soldier" );

		if ( PlayerSoldier.Of( Player.GameObject ) is not null ) AddButton( "Your Own Clothes", TakeOff );
		if ( _lists is not null ) AddButton( "Random", () => Try( _wardrobe.Random( _locker.Role ) ) );
		AddButton( "Wear", Wear ).AddClass( "main" );
		Try( _look );
	}

	/// <summary>Shows a look on the soldier and in the lists, or the nearest one that the game allows.</summary>
	void Try( Look look )
	{
		_look = _wardrobe.Fit( look );
		_preview.Show( _locker.Army, _look );
		_lists?.Show( _wardrobe.Shelves( _look ), _look );
	}

	/// <summary>Saves the look, puts it on and closes the menu.</summary>
	void Wear()
	{
		var clothes = Json.Serialize( _look.Clothes );
		Game.Cookies.SetString( $"{Saved}.face", _look.Face );
		Game.Cookies.SetString( $"{Saved}.clothes", clothes );
		_locker.Wear( Player.GameObject, _look.Face, clothes );
		GameObject.Destroy();
	}

	void TakeOff()
	{
		_locker.TakeOff( Player.GameObject );
		GameObject.Destroy();
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		_frame?.SetClass( "loading", !_preview.IsReady );
	}
}
