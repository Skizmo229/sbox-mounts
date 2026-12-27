using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>
/// The lines on the screen while a radio operator's binoculars are in hand: the strike, whether it can be called, and the keys. The game
/// shows the same.
/// </summary>
sealed class StrikeReadout
{
	GameObject _object;
	Label _title;
	Label _state;
	Label _changeHint;

	/// <summary>A line that is null is hidden.</summary>
	internal void Show( Scene scene, string title, string state, string changeHint )
	{
		if ( !_object.IsValid() ) Create( scene );
		_title.Text = title;
		SetLine( _state, state );
		SetLine( _changeHint, changeHint );
	}

	internal void Remove()
	{
		if ( _object.IsValid() ) _object.Destroy();
		_object = null;
	}

	static void SetLine( Label line, string text )
	{
		if ( text is not null ) line.Text = text;
		line.Style.Display = text is null ? DisplayMode.None : DisplayMode.Flex;
	}

	void Create( Scene scene )
	{
		_object = new GameObject( scene, true, "MCV strike readout" ) { NetworkMode = NetworkMode.Never };
		_object.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		var column = _object.AddComponent<ScreenPanel>().AddOverlay();
		column.Style.Top = Length.Percent( 80 );
		column.Style.Height = Length.Auto;
		column.Style.FlexDirection = FlexDirection.Column;
		column.Style.AlignItems = Align.Center;
		_title = AddLine( column, 22 );
		_state = AddLine( column, 16 );
		_changeHint = AddLine( column, 16 );
	}

	static Label AddLine( Panel parent, int size )
	{
		var line = new Label { Parent = parent };
		line.Style.FontSize = size;
		line.Style.FontWeight = 800;
		line.Style.FontColor = Color.White;
		line.Style.TextAlign = TextAlign.Center;
		line.Style.BackgroundColor = Color.Black.WithAlpha( 0.55f );
		line.Style.PaddingLeft = line.Style.PaddingRight = 12;
		line.Style.PaddingTop = line.Style.PaddingBottom = 4;
		return line;
	}
}
