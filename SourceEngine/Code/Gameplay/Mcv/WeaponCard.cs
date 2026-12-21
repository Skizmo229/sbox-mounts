using System;
using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>
/// A card in the corner of a player's own screen about the weapon they have just picked up: its picture, its name and what the game says about it.
/// It closes by itself.
/// </summary>
[Hide]
public sealed class WeaponCard : Component
{
	/// <summary>In seconds.</summary>
	const float Duration = 10, Fade = 0.25f;

	// Above the health display, where neither the weapon bar, the notices, the ammunition nor a vehicle's display is.
	const string Style = """
		.weapon { position: absolute; left: 2vw; bottom: calc( 2vw + 112px ); flex-direction: column; width: 390px; padding: 14px 20px 16px 20px; font-family: Poppins; color: white; background-color: rgba( 0, 0, 0, 0.6 ); border-radius: 10px; }
		.icon { width: 100%; height: 88px; margin-bottom: 10px; background-size: contain; background-position: center; background-repeat: no-repeat; }
		.name { font-size: 22px; font-weight: 800; margin-bottom: 8px; }
		.line { flex-direction: row; }
		.fact { font-size: 15px; width: 145px; flex-shrink: 0; opacity: 0.7; line-height: 20px; }
		.value { font-size: 15px; font-weight: 600; flex-grow: 1; flex-shrink: 1; line-height: 20px; }
		""";

	Weapon _weapon;
	BaseInventoryComponent _inventory;
	Panel _card;
	float _age;

	internal static WeaponCard Show( Weapon weapon, Texture icon, string name, Dictionary<string, string> facts, ScriptWeapon gun )
	{
		var go = new GameObject( weapon.Scene, true, "MCV weapon card" ) { NetworkMode = NetworkMode.Never };
		go.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		var screen = go.AddComponent<ScreenPanel>();
		// Below the game's own menus.
		screen.ZIndex = 10;
		var overlay = screen.AddOverlay();
		overlay.StyleSheet.Parse( Style + ShotTargets.Style );

		var card = go.AddComponent<WeaponCard>();
		(card._weapon, card._inventory, card._card) = (weapon, weapon.Inventory, Add( overlay, "weapon" ));
		card._card.Style.Opacity = 0;
		if ( icon.IsValid() ) Add( card._card, "icon" ).Style.BackgroundImage = icon;
		Write( card._card, "name", name );
		foreach ( var (fact, value) in facts )
		{
			var line = Add( card._card, "line" );
			Write( line, "fact", fact );
			Write( line, "value", value );
		}
		if ( gun is not null ) ShotTargets.Add( card._card, gun );
		return card;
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
		if ( !Mouse.Active ) _age += RealTime.Delta;
		_card.Style.Opacity = IsHudHidden ? 0 : MathF.Min( _age, Duration - _age ).LerpInverse( 0, Fade );
	}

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
		if ( !_nextLook || Application.IsDedicatedServer || !Game.IsPlaying || Sandbox.Mounting.Directory.Get( "mcv" ) is not Valve.MilitaryConflictVietnam { IsMounted: true } mount ) return;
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
		if ( _armed && carried.Where( weapon => !_carried.Contains( weapon ) && Script( weapon ) is not null && !LinkedLauncher.IsLinked( weapon ) ).ToArray() is { Length: > 0 } arrived )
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

	void Show( Valve.MilitaryConflictVietnam mount, Weapon weapon )
	{
		if ( weapon.GetComponent<WeaponOptions>( true ) is { StatsCard: false } ) return;
		if ( Script( weapon ) is not { } script || mount.WeaponFacts is not { } about || about.About( script ) is not { Count: > 0 } facts ) return;
		if ( _shown.TryGetValue( script.ClassName, out var since ) && since < Again ) return;
		_shown[script.ClassName] = 0;
		if ( _card.IsValid() ) _card.GameObject.Destroy();
		_card = WeaponCard.Show( weapon, about.Icon( script ) ?? weapon.DisplayIcon, about.Name( script ) ?? weapon.DisplayName, facts, Valve.MilitaryConflictVietnam.IsGun( script ) ? script : null );
	}

	/// <summary>The game's script of a weapon, or null if it is another game's. A weapon can come over the network before its models do.</summary>
	internal static ScriptWeapon Script( Weapon weapon ) => (weapon.Setup.Data ?? WeaponSetup.ReadData( weapon )
		?? (weapon.GameObject.PrefabInstanceSource is { Length: > 0 } path && GameObject.GetPrefab( path )?.GetComponent<Weapon>( true ) is { } prefab ? WeaponSetup.ReadData( prefab ) : null)) as ScriptWeapon;
}
