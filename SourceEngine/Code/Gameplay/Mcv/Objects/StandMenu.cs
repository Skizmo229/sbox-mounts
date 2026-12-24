using System;
using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>
/// The menu of a <see cref="SoldierStand"/>, on the screen of the player who opened it. It closes when they walk away. Nobody else sees
/// anything of it before the player has made a choice.
/// </summary>
[Hide]
public abstract class StandMenu : Component
{
	const string Window = """
		.window { position: absolute; left: 50%; top: 50%; width: 1180px; height: 820px; margin-left: -590px; margin-top: -410px; flex-direction: column; pointer-events: all;
			font-family: Poppins; color: white; background-color: rgba( 18, 20, 18, 0.94 ); border-radius: 10px; }
		.top { flex-direction: row; align-items: center; height: 64px; flex-shrink: 0; padding-left: 24px; padding-right: 16px; }
		.heading { font-size: 24px; font-weight: 800; flex-grow: 1; }
		.close { width: 36px; height: 36px; border-radius: 6px; align-items: center; justify-content: center; font-family: Material Icons; font-size: 24px; cursor: pointer; }
		.close:hover { background-color: rgba( 255, 255, 255, 0.15 ); }
		.middle { flex-direction: row; flex-grow: 1; flex-shrink: 1; min-height: 0; padding-left: 16px; padding-right: 16px; }
		.bottom { flex-direction: row; align-items: center; justify-content: flex-end; height: 76px; flex-shrink: 0; padding-right: 16px; }
		.button { height: 44px; align-items: center; justify-content: center; padding-left: 22px; padding-right: 22px; margin-left: 10px; font-size: 16px; font-weight: 700; border-radius: 6px; cursor: pointer; background-color: rgba( 255, 255, 255, 0.14 ); }
		.button:hover { background-color: rgba( 255, 255, 255, 0.24 ); }
		.button.main { color: #1a1d16; background-color: #c8d29a; }
		.button.main:hover { background-color: #dce5b4; }
		""";

	/// <summary>The menu that is open on this screen, or null.</summary>
	static StandMenu _current;

	SoldierStand _stand;
	/// <summary>The row of buttons.</summary>
	Panel _bottom;
	/// <summary>The player at this screen.</summary>
	private protected PlayerController Player { get; private set; }

	/// <summary>Opens a menu for the player at this screen. If the menu of this stand is open already, it is closed instead.</summary>
	internal static void Toggle<T>( SoldierStand stand, PlayerController player ) where T : StandMenu, new()
	{
		var last = _current.IsValid() ? _current._stand : null;
		if ( _current.IsValid() ) _current.GameObject.Destroy();
		_current = null;
		if ( last == stand ) return;

		var go = new GameObject( stand.Scene, true, "MCV menu" ) { NetworkMode = NetworkMode.Never };
		go.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		var screen = go.AddComponent<ScreenPanel>();
		// This is above the weapon cards and the player's own display.
		screen.ZIndex = 50;
		var menu = go.AddComponent<T>();
		(menu._stand, menu.Player) = (stand, player);
		if ( !menu.Prepare( stand ) )
		{
			go.Destroy();
			return;
		}
		OpenMenu.Current = _current = menu;

		var overlay = screen.AddOverlay();
		overlay.StyleSheet.Parse( Window + menu.Style );
		var window = new Panel( overlay, "window" );
		var top = new Panel( window, "top" );
		Write( top, "heading", menu.Heading );
		Write( top, "close", "close" ).AddEventListener( "onclick", go.Destroy );
		var middle = new Panel( window, "middle" );
		menu._bottom = new( window, "bottom" );
		menu.Build( middle );
	}

	/// <summary>Reads what there is to choose from. False if the game isn't mounted.</summary>
	private protected abstract bool Prepare( SoldierStand stand );
	private protected abstract string Heading { get; }
	/// <summary>The style sheet of what <see cref="Build"/> makes.</summary>
	private protected abstract string Style { get; }
	/// <summary>Fills the menu between its heading and its buttons.</summary>
	private protected abstract void Build( Panel middle );

	private protected Label AddButton( string title, Action press )
	{
		var button = Write( _bottom, "button", title );
		button.AddEventListener( "onclick", press );
		return button;
	}

	/// <summary>Adds a line of text with a class of the style sheet to a panel.</summary>
	internal static Label Write( Panel parent, string classes, string text )
	{
		var label = new Label { Parent = parent, Text = text };
		label.AddClass( classes );
		return label;
	}

	protected override void OnUpdate()
	{
		var isLeft = !_stand.IsValid() || !Player.IsValid() || !_stand.IsInReach( Player );
		if ( Input.EscapePressed ) (Input.EscapePressed, isLeft) = (false, true);
		if ( isLeft ) GameObject.Destroy();
	}
}
