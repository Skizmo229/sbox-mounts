using System;
using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>
/// The card about a weapon that the local player has just picked up: picture, name, facts from the game's files, and below it a window with
/// the weapon's special keys. It closes by itself, or as soon as the player does anything but move and look around. A card that the player
/// has asked for (<see cref="StatsKey"/>) stays.
/// </summary>
[Hide]
public sealed class WeaponCard : Component
{
	/// <summary>In seconds, including both fades.</summary>
	const float VisibleDuration = 10;
	const float FadeTime = 0.25f;

	// The card sits above the health display, clear of the weapon bar, the notices, the ammunition and a vehicle's display.
	const string Style = """
		.cards { position: absolute; left: 2vw; bottom: calc( 2vw + 112px ); flex-direction: column; width: 390px; }
		.weapon { flex-direction: column; padding: 14px 20px 16px 20px; font-family: Poppins; color: white; background-color: rgba( 0, 0, 0, 0.6 ); border-radius: 10px; }
		""";

	/// <summary>For the panels that <see cref="WriteFacts"/> adds.</summary>
	internal const string FactsStyle = """
		.foot { flex-direction: row; align-items: center; margin-top: 10px; font-size: 13px; }
		.foot .stats { padding-left: 7px; padding-right: 7px; margin-right: 8px; font-weight: 700; border-radius: 4px; background-color: rgba( 255, 255, 255, 0.2 ); }
		.icon { width: 100%; height: 88px; margin-bottom: 10px; background-size: contain; background-position: center; background-repeat: no-repeat; }
		.name { font-size: 22px; font-weight: 800; margin-bottom: 8px; }
		.line { flex-direction: row; }
		.fact { font-size: 15px; width: 145px; flex-shrink: 0; opacity: 0.7; line-height: 20px; }
		.value { font-size: 15px; font-weight: 600; flex-grow: 1; flex-shrink: 1; line-height: 20px; }
		""" + ShotTargets.Style;

	Weapon _weapon;
	/// <summary>The inventory that the weapon came to. The card closes when the weapon leaves it.</summary>
	BaseInventoryComponent _inventory;
	/// <summary>Holds the card and the window with the keys.</summary>
	Panel _column;
	/// <summary>Null for a weapon without special keys.</summary>
	Panel _keysWindow;
	/// <summary>The <see cref="WeaponKeys.GetSignature"/> of what <see cref="_keysWindow"/> shows.</summary>
	string _keysSignature = "";
	TimeUntil _nextKeysUpdate;
	/// <summary>Seconds that the card has been visible, not counting the time with a menu open.</summary>
	float _visibleTime;
	bool _wasVisible;
	/// <summary>Whether the card stays until <see cref="WeaponCardSystem"/> takes it away.</summary>
	bool _staysOpen;

	internal bool IsAbout( Weapon weapon ) => _weapon == weapon;

	/// <param name="facts">The facts by their names, in order.</param>
	/// <param name="gun">The script of a gun, to show its accuracy on targets. Null for other weapons.</param>
	/// <param name="staysOpen">Whether the player has asked for the card, so that it doesn't close by itself.</param>
	internal static WeaponCard Show( Weapon weapon, Texture icon, string name, Dictionary<string, string> facts, WeaponScriptData gun,
		bool staysOpen )
	{
		var go = new GameObject( weapon.Scene, true, "MCV weapon card" ) { NetworkMode = NetworkMode.Never };
		go.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		var screen = go.AddComponent<ScreenPanel>();
		// Below the Sandbox game's own menus.
		screen.ZIndex = 10;
		var overlay = screen.AddOverlay();
		overlay.StyleSheet.Parse( Style + FactsStyle + WeaponKeys.Style );

		var card = go.AddComponent<WeaponCard>();
		(card._weapon, card._inventory, card._column) = (weapon, weapon.Inventory, new Panel( overlay, "cards" ));
		card._staysOpen = staysOpen;
		card._column.Style.Opacity = 0;
		var facing = new Panel( card._column, "weapon" );
		WriteFacts( facing, icon, name, facts, gun );
		var foot = new Panel( facing, "foot" );
		AddLabel( foot, "stats", StatsKey.Label );
		AddLabel( foot, "", "closes and opens this" );
		card.UpdateKeys();
		return card;
	}

	/// <summary>Fills a panel with picture, name and facts, and for a gun with its <see cref="ShotTargets"/>.</summary>
	internal static void WriteFacts( Panel parent, Texture icon, string name, Dictionary<string, string> facts, WeaponScriptData gun )
	{
		if ( icon.IsValid() ) new Panel( parent, "icon" ).Style.BackgroundImage = icon;
		AddLabel( parent, "name", name );
		foreach ( var (fact, value) in facts )
		{
			var line = new Panel( parent, "line" );
			AddLabel( line, "fact", fact );
			AddLabel( line, "value", value );
		}
		if ( gun is not null ) ShotTargets.AddTo( parent, gun );
	}

	/// <summary>Also used by the other parts of the card.</summary>
	internal static void AddLabel( Panel parent, string classes, string text ) =>
		new Label { Parent = parent, Text = text }.AddClass( classes );

	protected override void OnUpdate()
	{
		// A weapon that has been used up no longer exists, but its card stays so that the player can finish reading.
		var isGivenUp = _weapon.IsValid() && _weapon.Inventory != _inventory;
		if ( _visibleTime > VisibleDuration && !_staysOpen || isGivenUp || !_inventory.IsValid() )
		{
			GameObject.Destroy();
			return;
		}
		// The card waits while a menu is open, such as the spawn menu that the weapon came from.
		if ( !Mouse.Active )
		{
			_visibleTime += RealTime.Delta;
			// If the card is still fading in, it fades out from where it is.
			if ( _staysOpen ) _visibleTime = MathF.Min( _visibleTime, FadeTime );
			else if ( _wasVisible && IsPlayerActing() )
				_visibleTime = MathF.Max( _visibleTime, VisibleDuration - MathF.Min( _visibleTime, FadeTime ) );
		}
		// The key that closes a menu isn't meant for the weapon, so it doesn't close the card either.
		_wasVisible = !Mouse.Active;
		UpdateKeys();
		_column.Style.Opacity = PlayerHud.IsHidden || ActiveMenu.IsOpen ? 0
			: MathF.Min( _visibleTime, VisibleDuration - _visibleTime ).LerpInverse( 0, FadeTime );
	}

	/// <summary>
	/// Rewrites the window with the keys when they have changed. Some keys are only known once the weapon's models have loaded, and some
	/// depend on how the weapon is set.
	/// </summary>
	void UpdateKeys()
	{
		if ( !_nextKeysUpdate || !_weapon.IsValid() ) return;
		_nextKeysUpdate = 0.25f;
		var keys = WeaponKeys.GetKeys( _weapon ).ToArray();
		if ( WeaponKeys.GetSignature( keys ) is var signature && signature == _keysSignature ) return;
		_keysSignature = signature;
		if ( keys.Length > 0 ) WeaponKeys.FillWindow( _keysWindow ??= new Panel( _column, "keys" ), keys );
		else
		{
			_keysWindow?.Delete( true );
			_keysWindow = null;
		}
	}

	/// <summary>Whether the player presses anything but keys for moving and looking around.</summary>
	static bool IsPlayerActing()
	{
		if ( Input.Down( "attack1" ) || Input.Down( "attack2" ) ) return true;
		var pressed = Input.ActionNames.Where( action => Input.Pressed( action ) ).ToArray();
		if ( pressed.Length == 0 ) return false;
		// A key that is bound to a movement and to something else counts as a movement.
		var moves = Input.ActionNames.Where( IsMovement ).Select( action => Input.GetButtonOrigin( action ) ).ToHashSet();
		return pressed.Any( action => !IsMovement( action ) && !moves.Contains( Input.GetButtonOrigin( action ) ) );
	}

	static bool IsMovement( string action ) => Input.GetGroupName( action ) == "Movement";
}
