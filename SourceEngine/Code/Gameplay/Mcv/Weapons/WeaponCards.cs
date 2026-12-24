namespace Source1.Mcv;

/// <summary>
/// Watches what the player at this screen carries, and shows the card of each weapon of the game's that comes to them, wherever it is from.
/// There is one card at a time: a new one takes the place of the one before.
/// </summary>
public sealed class WeaponCards : GameObjectSystem<WeaponCards>
{
	/// <summary>Seconds between two looks at what the player carries.</summary>
	const float Interval = 0.1f;
	/// <summary>
	/// Seconds after a player has spawned in which their weapons get no card. They start with those and haven't picked them up.
	/// </summary>
	const float Arming = 2;
	/// <summary>Seconds within which weapons count as having come together. Only one of them gets a card.</summary>
	const float Settling = 0.3f;
	/// <summary>Seconds within which a weapon that is dropped and taken up again gets no second card.</summary>
	const float Again = 60;

	/// <summary>
	/// The weapons that the player carried at the last look, and those of them that came lately and have had no card yet.
	/// </summary>
	HashSet<Weapon> _carried = [];
	readonly List<Weapon> _arrived = [];
	/// <summary>The time since each weapon had a card, by its class.</summary>
	readonly Dictionary<string, RealTimeSince> _shown = [];
	BaseInventoryComponent _inventory;
	/// <summary>
	/// When to look at the inventory again, when the time after spawning is over, and when no more weapons are expected to come together
	/// with the last one.
	/// </summary>
	RealTimeUntil _nextLook, _armed, _settled;
	WeaponCard _card;

	public WeaponCards( Scene scene ) : base( scene ) => Listen( Stage.FinishUpdate, 0, Look, nameof( WeaponCards ) );

	void Look()
	{
		if ( !_nextLook || Application.IsDedicatedServer || !Game.IsPlaying ) return;
		if ( Sandbox.Mounting.Directory.Get( "mcv" ) is not MilitaryConflictVietnam { IsMounted: true } mount ) return;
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

		// If several weapons came together, the card is for the one in the player's hands, as that is the one they look at.
		var weapon = _arrived.Find( weapon => weapon == inventory.ActiveItem ) ?? _arrived.FindLast( carried.Contains );
		_arrived.Clear();
		if ( weapon.IsValid() ) Show( mount, weapon );
	}

	/// <summary>
	/// Whether a weapon that came to the player may get a card. A rifle's launcher comes along with the rifle, and the gun that is left of
	/// a pair was in their hands before, so those get none.
	/// </summary>
	static bool IsNews( Weapon weapon ) => Script( weapon ) is not null && !LinkedLauncher.IsLinked( weapon )
		&& weapon is not Firearm { IsLeftOver: true, WasDropped: false };

	/// <summary>
	/// The facts for a weapon's card, or null if the weapon gets no card: its card is turned off, it had one a short while ago, or there is
	/// nothing to say about it.
	/// </summary>
	Dictionary<string, string> FactsFor( WeaponFacts about, Weapon weapon, ScriptWeapon script )
	{
		if ( about is null || script is null ) return null;
		if ( weapon.GetComponent<WeaponOptions>( true ) is { StatsCard: false } ) return null;
		if ( _shown.TryGetValue( script.ClassName, out var since ) && since < Again ) return null;
		var facts = about.About( script );
		return facts.Count > 0 || WeaponKeys.Of( weapon ).Any() ? facts : null;
	}

	/// <summary>
	/// Whether the player at this machine sees a card with the keys of a weapon they hold, or is about to. Then nothing else has to tell
	/// them the keys.
	/// </summary>
	internal static bool TellsKeys( Weapon weapon )
	{
		if ( weapon.Scene.GetSystem<WeaponCards>() is not { } cards ) return false;
		if ( cards._card.IsValid() && cards._card.IsAbout( weapon ) ) return true;
		if ( !cards._armed || !cards._inventory.IsValid() || weapon.Inventory != cards._inventory ) return false;
		var hasJustCome = !cards._carried.Contains( weapon ) || cards._arrived.Contains( weapon );
		return hasJustCome && IsNews( weapon ) && cards.FactsFor( WeaponOptions.Facts, weapon, Script( weapon ) ) is not null;
	}

	/// <summary>
	/// Shows the player at this machine a hint about the keys of a weapon in their hands, unless a card tells them the keys.
	/// </summary>
	internal static void Explain( Weapon weapon, string text )
	{
		if ( !TellsKeys( weapon ) ) Hint.Show( weapon.Scene, text );
	}

	void Show( MilitaryConflictVietnam mount, Weapon weapon )
	{
		if ( Script( weapon ) is not { } script || mount.WeaponFacts is not { } about ) return;
		if ( FactsFor( about, weapon, script ) is not { } facts ) return;
		_shown[script.ClassName] = 0;
		if ( _card.IsValid() ) _card.GameObject.Destroy();
		var icon = about.Icon( script ) ?? weapon.DisplayIcon;
		var name = about.Name( script ) ?? weapon.DisplayName;
		_card = WeaponCard.Show( weapon, icon, name, facts, MilitaryConflictVietnam.IsGun( script ) ? script : null );
	}

	/// <summary>
	/// The script of a weapon, or null if the weapon is another game's. A weapon can come over the network before its models have loaded,
	/// so this also looks in the weapon's prefab.
	/// </summary>
	internal static ScriptWeapon Script( Weapon weapon )
	{
		if ( (weapon.Setup.Data ?? WeaponSetup.ReadData( weapon )) is { } data ) return data as ScriptWeapon;
		if ( weapon.GameObject.PrefabInstanceSource is not { Length: > 0 } path ) return null;
		var prefab = GameObject.GetPrefab( path )?.GetComponent<Weapon>( true );
		return prefab is null ? null : WeaponSetup.ReadData( prefab ) as ScriptWeapon;
	}
}
