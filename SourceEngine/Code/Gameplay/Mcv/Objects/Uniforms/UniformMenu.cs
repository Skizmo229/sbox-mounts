using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>
/// The menu of a <see cref="UniformLocker"/>. It lists the kinds of things to wear and the choices of the open kind, and shows a soldier
/// who wears everything that is chosen.
/// </summary>
[Hide]
public sealed class UniformMenu : StationMenu
{
	const string PreviewStyle = """
		.only { font-size: 15px; width: 390px; opacity: 0.7; padding: 10px; white-space: normal; }
		.look { position: relative; flex-grow: 1; flex-shrink: 1; margin-left: 12px; align-items: center; justify-content: center;
			border-radius: 6px; overflow: hidden; background-image: linear-gradient( to bottom, #4a5046, #23261f ); }
		.soldier { position: absolute; left: 0; top: 0; width: 100%; height: 100%; cursor: move; transition: opacity 0.15s; }
		.loading .soldier { opacity: 0; }
		.wait { font-size: 15px; opacity: 0; }
		.loading .wait { opacity: 0.7; }
		""";

	UniformLocker _locker;
	Wardrobe _wardrobe;
	SoldierLook _look;
	/// <summary>Null if the army has nothing to choose from.</summary>
	ChoicePicker<SoldierLook> _picker;
	Panel _previewFrame;
	SoldierPreview _preview;

	private protected override string Style => ChoicePicker<SoldierLook>.Style + PreviewStyle;
	private protected override string Heading => $"{_locker.Army.Title} Uniforms";

	/// <summary>What the cookies with the player's last look start with. A locker that is set to a class has its own.</summary>
	string CookieName => _locker.Role is { } role ? $"mcv.uniform.{_locker.ArmyId}.{role}" : $"mcv.uniform.{_locker.ArmyId}";

	private protected override bool Prepare( EquipmentStation station ) =>
		(_locker = station as UniformLocker) is not null && (_wardrobe = Wardrobe.Create( station.Army )) is not null;

	private protected override void Build( Panel middle )
	{
		_look = _wardrobe.MakeValid( ChooseInitialLook() );
		if ( _wardrobe.GetCategories( _look ).Any() )
			_picker = new( middle ) { OnChosen = SelectLook, OnOpened = category => _preview.FocusHead( category.IsOnHead ) };
		else AddLabel( middle, "only", "The game has one soldier for this army, in one uniform." );
		_previewFrame = new( middle, "look loading" );
		AddLabel( _previewFrame, "wait", "Getting dressed..." );
		_preview = new() { Parent = _previewFrame };
		_preview.AddClass( "soldier" );

		if ( PlayerSoldier.FindDressed( Player.GameObject ) is not null ) AddButton( "Your Own Clothes", TakeOff );
		if ( _picker is not null ) AddButton( "Random", () => SelectLook( _wardrobe.CreateRandom( _locker.Role ) ) );
		AddButton( "Wear", Wear ).AddClass( "main" );
		SelectLook( _look );
	}

	/// <summary>What the player wears of this army, or last wore, or else something that one of the game's bots could wear.</summary>
	SoldierLook ChooseInitialLook()
	{
		if ( PlayerSoldier.FindDressed( Player.GameObject ) is { } soldier && soldier.ArmyId == _locker.ArmyId
			&& SoldierLook.Parse( soldier.ModelPath, soldier.OutfitJson ) is { } worn ) return worn;
		var saved = SoldierLook.Parse(
			Game.Cookies.GetString( $"{CookieName}.face", null ), Game.Cookies.GetString( $"{CookieName}.clothes", null ) );
		return saved ?? _wardrobe.CreateRandom( _locker.Role );
	}

	/// <summary>Selects a look, or the nearest one that the game allows.</summary>
	void SelectLook( SoldierLook look )
	{
		_look = _wardrobe.MakeValid( look );
		_preview.Show( _locker.Army, _look );
		_picker?.Show( _wardrobe.GetCategories( _look ), _look );
	}

	/// <summary>Saves the look and closes the menu.</summary>
	void Wear()
	{
		var outfitJson = Json.Serialize( _look.Outfit );
		Game.Cookies.SetString( $"{CookieName}.face", _look.ModelPath );
		Game.Cookies.SetString( $"{CookieName}.clothes", outfitJson );
		_locker.Wear( Player.GameObject, _look.ModelPath, outfitJson );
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
		_previewFrame?.SetClass( "loading", !_preview.IsReady );
	}
}
