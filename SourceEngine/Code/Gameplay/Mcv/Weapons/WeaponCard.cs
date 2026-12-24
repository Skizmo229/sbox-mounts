using System;
using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>
/// A card in the corner of a player's own screen about the weapon they have just picked up: its picture, its name and what the game says about it,
/// with a window under it for the keys of what it does besides attacking. Both close by themselves, or as soon as the player does anything but move
/// and look around.
/// </summary>
[Hide]
public sealed class WeaponCard : Component
{
	/// <summary>In seconds.</summary>
	const float Duration = 10, Fade = 0.25f;

	// Above the health display, where neither the weapon bar, the notices, the ammunition nor a vehicle's display is.
	const string Style = """
		.cards { position: absolute; left: 2vw; bottom: calc( 2vw + 112px ); flex-direction: column; width: 390px; }
		.weapon { flex-direction: column; padding: 14px 20px 16px 20px; font-family: Poppins; color: white; background-color: rgba( 0, 0, 0, 0.6 ); border-radius: 10px; }
		""";

	/// <summary>What <see cref="Describe"/> writes looks like this.</summary>
	internal const string FactsStyle = """
		.icon { width: 100%; height: 88px; margin-bottom: 10px; background-size: contain; background-position: center; background-repeat: no-repeat; }
		.name { font-size: 22px; font-weight: 800; margin-bottom: 8px; }
		.line { flex-direction: row; }
		.fact { font-size: 15px; width: 145px; flex-shrink: 0; opacity: 0.7; line-height: 20px; }
		.value { font-size: 15px; font-weight: 600; flex-grow: 1; flex-shrink: 1; line-height: 20px; }
		""" + ShotTargets.Style;

	Weapon _weapon;
	BaseInventoryComponent _inventory;
	Panel _cards, _keys;
	string _written = "";
	TimeUntil _nextKeys;
	float _age;
	bool _isUp;

	internal bool IsAbout( Weapon weapon ) => _weapon == weapon;

	internal static WeaponCard Show( Weapon weapon, Texture icon, string name, Dictionary<string, string> facts, ScriptWeapon gun )
	{
		var go = new GameObject( weapon.Scene, true, "MCV weapon card" ) { NetworkMode = NetworkMode.Never };
		go.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		var screen = go.AddComponent<ScreenPanel>();
		// Below the game's own menus.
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

	/// <summary>Writes a weapon's name with its picture over it, what there is to say about it, and for a gun how many shots it takes.</summary>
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

	/// <summary>Some are only known once the weapon's models have loaded, and some change with how it's set.</summary>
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
		// One that's used up is gone for good, and can still be read about.
		var isGivenUp = _weapon.IsValid() && _weapon.Inventory != _inventory;
		if ( _age > Duration || isGivenUp || !_inventory.IsValid() )
		{
			GameObject.Destroy();
			return;
		}
		// The card of a weapon from the spawn menu waits, unseen, until that is closed.
		if ( !Mouse.Active )
		{
			_age += RealTime.Delta;
			// It fades from as far as it had come in.
			if ( _isUp && ActsNow() ) _age = MathF.Max( _age, Duration - MathF.Min( _age, Fade ) );
		}
		// The key that closes a menu isn't done with the weapon in hand.
		_isUp = !Mouse.Active;
		ShowKeys();
		_cards.Style.Opacity = IsHudHidden || OpenMenu.IsThere ? 0 : MathF.Min( _age, Duration - _age ).LerpInverse( 0, Fade );
	}

	/// <summary>Whether the player does anything but move about and look around: shooting, aiming, reloading, using, dropping, changing weapons.</summary>
	static bool ActsNow()
	{
		if ( Input.Down( "attack1" ) || Input.Down( "attack2" ) ) return true;
		var pressed = Input.ActionNames.Where( action => Input.Pressed( action ) ).ToArray();
		if ( pressed.Length == 0 ) return false;
		// One key can be bound to a way of moving and to something else as well.
		var moves = Input.ActionNames.Where( IsMovement ).Select( action => Input.GetButtonOrigin( action ) ).ToHashSet();
		return pressed.Any( action => !IsMovement( action ) && !moves.Contains( Input.GetButtonOrigin( action ) ) );
	}

	static bool IsMovement( string action ) => Input.GetGroupName( action ) == "Movement";

	/// <summary>Anything in the Sandbox game can hide its own health display, the camera that takes pictures for one. This goes with it.</summary>
	static bool IsHudHidden => Game.TypeLibrary.GetType( "Hud" )?.Methods.FirstOrDefault( method => method.Name == "IsVisible" ) is { IsStatic: true, Parameters: [{ ParameterType.IsEnum: true } element] } isVisible
		&& Enum.TryParse( element.ParameterType, "Vitals", out var vitals ) && !isVisible.InvokeWithReturn<bool>( null, [vitals] );

	static Panel Add( Panel parent, string classes ) => new( parent, classes );

	static void Write( Panel parent, string classes, string text ) => new Label { Parent = parent, Text = text }.AddClass( classes );
}

/// <summary>
/// Watches what the player at this screen carries, and shows the card of each of the game's weapons that comes to it, wherever it is from. There
/// is one card at a time: the newest takes the place of the one before.
/// </summary>
public sealed class WeaponCards : GameObjectSystem<WeaponCards>
{
	const float Interval = 0.1f;
	/// <summary>The seconds in which a player who has just spawned is given what they start with. Nobody picked that up.</summary>
	const float Arming = 2;
	/// <summary>Several weapons with less than this between them came together, and only one of them gets a card.</summary>
	const float Settling = 0.3f;
	/// <summary>One that is dropped and taken up again within this has no second card.</summary>
	const float Again = 60;

	HashSet<Weapon> _carried = [];
	readonly List<Weapon> _arrived = [];
	readonly Dictionary<string, RealTimeSince> _shown = [];
	BaseInventoryComponent _inventory;
	RealTimeUntil _nextLook, _armed, _settled;
	WeaponCard _card;

	public WeaponCards( Scene scene ) : base( scene ) => Listen( Stage.FinishUpdate, 0, Look, nameof( WeaponCards ) );

	void Look()
	{
		if ( !_nextLook || Application.IsDedicatedServer || !Game.IsPlaying || Sandbox.Mounting.Directory.Get( "mcv" ) is not MilitaryConflictVietnam { IsMounted: true } mount ) return;
		_nextLook = Interval;

		var player = Scene.GetAll<PlayerController>().FirstOrDefault( player => !player.IsProxy );
		var inventory = player.IsValid() ? player.GetComponentInChildren<BaseInventoryComponent>( true ) : null;
		if ( inventory != _inventory )
		{
			_inventory = inventory;
			_armed = Arming;
			_arrived.Clear();
		}
		if ( !inventory.IsValid() ) return;

		var carried = inventory.Items.OfType<Weapon>().ToHashSet();
		if ( _armed && carried.Where( weapon => !_carried.Contains( weapon ) && IsNews( weapon ) ).ToArray() is { Length: > 0 } arrived )
		{
			_arrived.AddRange( arrived );
			_settled = Settling;
		}
		_carried = carried;
		if ( _arrived.Count == 0 || !_settled ) return;

		// The one in hand is the one they are looking at.
		var weapon = _arrived.Find( weapon => weapon == inventory.ActiveItem ) ?? _arrived.FindLast( carried.Contains );
		_arrived.Clear();
		if ( weapon.IsValid() ) Show( mount, weapon );
	}

	/// <summary>A rifle's launcher comes with it, and the gun that is left of a pair was in hand before.</summary>
	static bool IsNews( Weapon weapon ) => Script( weapon ) is not null && !LinkedLauncher.IsLinked( weapon ) && weapon is not Firearm { IsLeftOver: true, WasDropped: false };

	/// <summary>What its card would say, or null if it gets none: it's off, it had one just now, or there is nothing to say.</summary>
	Dictionary<string, string> FactsFor( WeaponFacts about, Weapon weapon, ScriptWeapon script )
	{
		if ( about is null || script is null || weapon.GetComponent<WeaponOptions>( true ) is { StatsCard: false } ) return null;
		if ( _shown.TryGetValue( script.ClassName, out var since ) && since < Again ) return null;
		var facts = about.About( script );
		return facts.Count > 0 || WeaponKeys.Of( weapon ).Any() ? facts : null;
	}

	/// <summary>Whether the keys of a weapon that the player here holds are on the screen or about to be, so that nothing else has to tell them.</summary>
	internal static bool TellsKeys( Weapon weapon )
	{
		if ( weapon.Scene.GetSystem<WeaponCards>() is not { } cards ) return false;
		if ( cards._card.IsValid() && cards._card.IsAbout( weapon ) ) return true;
		return cards._armed && cards._inventory.IsValid() && weapon.Inventory == cards._inventory && (!cards._carried.Contains( weapon ) || cards._arrived.Contains( weapon ))
			&& IsNews( weapon ) && cards.FactsFor( WeaponOptions.Facts, weapon, Script( weapon ) ) is not null;
	}

	/// <summary>Tells the player here which keys a weapon in their hands has, unless the window under its card does.</summary>
	internal static void Explain( Weapon weapon, string text )
	{
		if ( !TellsKeys( weapon ) ) Hint.Show( weapon.Scene, text );
	}

	void Show( MilitaryConflictVietnam mount, Weapon weapon )
	{
		if ( Script( weapon ) is not { } script || mount.WeaponFacts is not { } about || FactsFor( about, weapon, script ) is not { } facts ) return;
		_shown[script.ClassName] = 0;
		if ( _card.IsValid() ) _card.GameObject.Destroy();
		_card = WeaponCard.Show( weapon, about.Icon( script ) ?? weapon.DisplayIcon, about.Name( script ) ?? weapon.DisplayName, facts, MilitaryConflictVietnam.IsGun( script ) ? script : null );
	}

	/// <summary>The game's script of a weapon, or null if it is another game's. A weapon can come over the network before its models do.</summary>
	internal static ScriptWeapon Script( Weapon weapon ) => (weapon.Setup.Data ?? WeaponSetup.ReadData( weapon )
		?? (weapon.GameObject.PrefabInstanceSource is { Length: > 0 } path && GameObject.GetPrefab( path )?.GetComponent<Weapon>( true ) is { } prefab ? WeaponSetup.ReadData( prefab ) : null)) as ScriptWeapon;
}
