using System;
using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>
/// A card in the corner of a player's own screen about the weapon they have just picked up: its picture, its name and what the game says
/// about it. A window under the card has the keys of what the weapon does besides attacking. Both close by themselves, or as soon as the
/// player does anything but move and look around.
/// </summary>
[Hide]
public sealed class WeaponCard : Component
{
	/// <summary>Seconds that the card stays, and seconds of that in which it fades in, and again in which it fades out.</summary>
	const float Duration = 10, Fade = 0.25f;

	// The card is above the health display, where it doesn't cover the weapon bar, the notices, the ammunition or a vehicle's display.
	const string Style = """
		.cards { position: absolute; left: 2vw; bottom: calc( 2vw + 112px ); flex-direction: column; width: 390px; }
		.weapon { flex-direction: column; padding: 14px 20px 16px 20px; font-family: Poppins; color: white; background-color: rgba( 0, 0, 0, 0.6 ); border-radius: 10px; }
		""";

	/// <summary>The style of what <see cref="Describe"/> writes.</summary>
	internal const string FactsStyle = """
		.icon { width: 100%; height: 88px; margin-bottom: 10px; background-size: contain; background-position: center; background-repeat: no-repeat; }
		.name { font-size: 22px; font-weight: 800; margin-bottom: 8px; }
		.line { flex-direction: row; }
		.fact { font-size: 15px; width: 145px; flex-shrink: 0; opacity: 0.7; line-height: 20px; }
		.value { font-size: 15px; font-weight: 600; flex-grow: 1; flex-shrink: 1; line-height: 20px; }
		""" + ShotTargets.Style;

	Weapon _weapon;
	/// <summary>The inventory that the weapon was in when the card came up. The card closes when the weapon leaves it.</summary>
	BaseInventoryComponent _inventory;
	/// <summary>
	/// The panel that holds the card and the window with the keys, and that window, which is null for a weapon without keys.
	/// </summary>
	Panel _cards, _keys;
	/// <summary>The <see cref="WeaponKeys.Signature"/> of the keys that the window shows.</summary>
	string _written = "";
	TimeUntil _nextKeys;
	/// <summary>Seconds for which the card has been seen. Time with a menu open doesn't count.</summary>
	float _age;
	/// <summary>Whether no menu was open on the last frame.</summary>
	bool _isUp;

	internal bool IsAbout( Weapon weapon ) => _weapon == weapon;

	/// <summary>Puts a card for a weapon on the screen.</summary>
	/// <param name="weapon">The weapon.</param>
	/// <param name="icon">The picture at the top.</param>
	/// <param name="name">The name under the picture.</param>
	/// <param name="facts">What the game says about the weapon, by the name of each fact.</param>
	/// <param name="gun">The script of a gun whose shots are shown on targets. Null for other weapons.</param>
	internal static WeaponCard Show( Weapon weapon, Texture icon, string name, Dictionary<string, string> facts, ScriptWeapon gun )
	{
		var go = new GameObject( weapon.Scene, true, "MCV weapon card" ) { NetworkMode = NetworkMode.Never };
		go.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		var screen = go.AddComponent<ScreenPanel>();
		// This keeps the card below the game's own menus.
		screen.ZIndex = 10;
		var overlay = screen.AddOverlay();
		overlay.StyleSheet.Parse( Style + FactsStyle + WeaponKeys.Style );

		var card = go.AddComponent<WeaponCard>();
		(card._weapon, card._inventory, card._cards) = (weapon, weapon.Inventory, Add( overlay, "cards" ));
		card._cards.Style.Opacity = 0;
		Describe( Add( card._cards, "weapon" ), icon, name, facts, gun );
		card.ShowKeys();
		return card;
	}

	/// <summary>
	/// Writes a weapon's name with its picture above it, the facts about it, and for a gun three targets that show how far its shots
	/// spread.
	/// </summary>
	internal static void Describe( Panel stats, Texture icon, string name, Dictionary<string, string> facts, ScriptWeapon gun )
	{
		if ( icon.IsValid() ) Add( stats, "icon" ).Style.BackgroundImage = icon;
		Write( stats, "name", name );
		foreach ( var (fact, value) in facts )
		{
			var line = Add( stats, "line" );
			Write( line, "fact", fact );
			Write( line, "value", value );
		}
		if ( gun is not null ) ShotTargets.Add( stats, gun );
	}

	/// <summary>
	/// Writes the window with the keys again when they have changed. Some are only known once the weapon's models have loaded, and some
	/// depend on how the weapon is set.
	/// </summary>
	void ShowKeys()
	{
		if ( !_nextKeys || !_weapon.IsValid() ) return;
		_nextKeys = 0.25f;
		var keys = WeaponKeys.Of( _weapon ).ToArray();
		if ( WeaponKeys.Signature( keys ) is var signature && signature == _written ) return;
		_written = signature;
		if ( keys.Length > 0 ) WeaponKeys.Write( _keys ??= Add( _cards, "keys" ), keys );
		else
		{
			_keys?.Delete( true );
			_keys = null;
		}
	}

	protected override void OnUpdate()
	{
		// When a weapon has been used up, it's gone altogether. Its card stays, so that the player can still read it.
		var isGivenUp = _weapon.IsValid() && _weapon.Inventory != _inventory;
		if ( _age > Duration || isGivenUp || !_inventory.IsValid() )
		{
			GameObject.Destroy();
			return;
		}
		// While a menu is open, the card waits unseen. The spawn menu, for one, is still open when a weapon from it arrives.
		if ( !Mouse.Active )
		{
			_age += RealTime.Delta;
			// The card fades out from as far as it had faded in.
			if ( _isUp && ActsNow() ) _age = MathF.Max( _age, Duration - MathF.Min( _age, Fade ) );
		}
		// The key press that closes a menu isn't meant for the weapon in hand, so it doesn't close the card.
		_isUp = !Mouse.Active;
		ShowKeys();
		_cards.Style.Opacity = IsHudHidden || OpenMenu.IsThere ? 0 : MathF.Min( _age, Duration - _age ).LerpInverse( 0, Fade );
	}

	/// <summary>
	/// Whether the player does anything but move and look around, such as shooting, aiming, reloading, using, dropping or changing weapons.
	/// </summary>
	static bool ActsNow()
	{
		if ( Input.Down( "attack1" ) || Input.Down( "attack2" ) ) return true;
		var pressed = Input.ActionNames.Where( action => Input.Pressed( action ) ).ToArray();
		if ( pressed.Length == 0 ) return false;
		// One key can be bound to a movement and to another action as well. Then it counts as a movement.
		var moves = Input.ActionNames.Where( IsMovement ).Select( action => Input.GetButtonOrigin( action ) ).ToHashSet();
		return pressed.Any( action => !IsMovement( action ) && !moves.Contains( Input.GetButtonOrigin( action ) ) );
	}

	static bool IsMovement( string action ) => Input.GetGroupName( action ) == "Movement";

	/// <summary>
	/// Whether something in the Sandbox game hides its health display, as the camera that takes pictures does. The card is hidden along
	/// with it.
	/// </summary>
	static bool IsHudHidden
	{
		get
		{
			var isVisible = Game.TypeLibrary.GetType( "Hud" )?.Methods.FirstOrDefault( method => method.Name == "IsVisible" );
			if ( isVisible is not { IsStatic: true, Parameters: [{ ParameterType.IsEnum: true } element] } ) return false;
			return Enum.TryParse( element.ParameterType, "Vitals", out var vitals ) && !isVisible.InvokeWithReturn<bool>( null, [vitals] );
		}
	}

	static Panel Add( Panel parent, string classes ) => new( parent, classes );

	static void Write( Panel parent, string classes, string text ) => new Label { Parent = parent, Text = text }.AddClass( classes );
}
