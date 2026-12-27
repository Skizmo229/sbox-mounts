using System;
using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>
/// The menu of an <see cref="EquipmentStation"/>, on the screen of the player who opened it: a window with a heading and a row of buttons.
/// It closes when they walk away. Nobody else sees anything of it before the player has made a choice.
/// </summary>
[Hide]
public abstract class StationMenu : Component
{
	const string WindowStyle = """
		.window { position: absolute; left: 50%; top: 50%; width: 1180px; height: 820px; margin-left: -590px; margin-top: -410px;
			flex-direction: column; pointer-events: all;
			font-family: Poppins; color: white; background-color: rgba( 18, 20, 18, 0.94 ); border-radius: 10px; }
		.top { flex-direction: row; align-items: center; height: 64px; flex-shrink: 0; padding-left: 24px; padding-right: 16px; }
		.heading { font-size: 24px; font-weight: 800; flex-grow: 1; }
		.close { width: 36px; height: 36px; border-radius: 6px; align-items: center; justify-content: center;
			font-family: Material Icons; font-size: 24px; cursor: pointer; }
		.close:hover { background-color: rgba( 255, 255, 255, 0.15 ); }
		.middle { flex-direction: row; flex-grow: 1; flex-shrink: 1; min-height: 0; padding-left: 16px; padding-right: 16px; }
		.bottom { flex-direction: row; align-items: center; justify-content: flex-end; height: 76px; flex-shrink: 0; padding-right: 16px; }
		.button { height: 44px; align-items: center; justify-content: center; padding-left: 22px; padding-right: 22px; margin-left: 10px;
			font-size: 16px; font-weight: 700; border-radius: 6px; cursor: pointer; background-color: rgba( 255, 255, 255, 0.14 ); }
		.button:hover { background-color: rgba( 255, 255, 255, 0.24 ); }
		.button.main { color: #1a1d16; background-color: #c8d29a; }
		.button.main:hover { background-color: #dce5b4; }
		""";

	static StationMenu _current;

	EquipmentStation _station;
	Panel _buttonRow;
	/// <summary>The player at this screen.</summary>
	private protected PlayerController Player { get; private set; }

	private protected abstract string Heading { get; }
	/// <summary>The style sheet of what <see cref="Build"/> makes.</summary>
	private protected abstract string Style { get; }
	/// <summary>Reads what there is to choose from. False if the game isn't mounted.</summary>
	private protected abstract bool Prepare( EquipmentStation station );
	/// <summary>Fills the window between its heading and its buttons.</summary>
	private protected abstract void Build( Panel middle );

	/// <summary>Opens a menu for the player at this screen. If this station's menu is open already, it is closed instead.</summary>
	internal static void Toggle<T>( EquipmentStation station, PlayerController player ) where T : StationMenu, new()
	{
		var last = _current.IsValid() ? _current._station : null;
		if ( _current.IsValid() ) _current.GameObject.Destroy();
		_current = null;
		if ( last == station ) return;

		var go = new GameObject( station.Scene, true, "MCV menu" ) { NetworkMode = NetworkMode.Never };
		go.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		var screen = go.AddComponent<ScreenPanel>();
		// Above the weapon cards and the player's own display.
		screen.ZIndex = 50;
		var menu = go.AddComponent<T>();
		(menu._station, menu.Player) = (station, player);
		if ( !menu.Prepare( station ) )
		{
			go.Destroy();
			return;
		}
		ActiveMenu.Current = _current = menu;

		var overlay = screen.AddOverlay();
		overlay.StyleSheet.Parse( WindowStyle + menu.Style );
		var window = new Panel( overlay, "window" );
		var top = new Panel( window, "top" );
		AddLabel( top, "heading", menu.Heading );
		AddLabel( top, "close", "close" ).AddEventListener( "onclick", go.Destroy );
		var middle = new Panel( window, "middle" );
		menu._buttonRow = new( window, "bottom" );
		menu.Build( middle );
	}

	protected override void OnUpdate()
	{
		var shouldClose = !_station.IsValid() || !Player.IsValid() || !_station.IsInReach( Player );
		if ( Input.EscapePressed ) (Input.EscapePressed, shouldClose) = (false, true);
		if ( shouldClose ) GameObject.Destroy();
	}

	private protected Label AddButton( string title, Action press )
	{
		var button = AddLabel( _buttonRow, "button", title );
		button.AddEventListener( "onclick", press );
		return button;
	}

	/// <param name="cssClass">A class of the style sheet.</param>
	internal static Label AddLabel( Panel parent, string cssClass, string text )
	{
		var label = new Label { Parent = parent, Text = text };
		label.AddClass( cssClass );
		return label;
	}
}
