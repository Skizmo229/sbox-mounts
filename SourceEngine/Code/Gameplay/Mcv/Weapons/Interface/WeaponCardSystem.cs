namespace Source1.Mcv;

/// <summary>
/// Shows a <see cref="WeaponCard"/> for each of the game's weapons that the local player receives, whoever gives it to them. A new card
/// replaces the one before. With <see cref="StatsKey"/> the player opens the card of the weapon in their hands, which then stays and
/// follows their choice of weapon until they press the key again.
/// </summary>
public sealed class WeaponCardSystem : GameObjectSystem<WeaponCardSystem>
{
	const float ScanInterval = 0.1f;
	/// <summary>Weapons that arrive this soon after a player spawns are the ones they start with. Those get no card.</summary>
	const float SpawnGraceTime = 2;
	/// <summary>Weapons that arrive within this time count as one delivery, and only one of them gets a card.</summary>
	const float ArrivalGroupTime = 0.3f;
	/// <summary>A weapon that is dropped and picked up again within this time gets no second card.</summary>
	const float RepeatDelay = 60;

	/// <summary>What the player carried at the last scan.</summary>
	HashSet<Weapon> _carried = [];
	/// <summary>The current delivery: weapons that have arrived and had no card yet.</summary>
	readonly List<Weapon> _arrived = [];
	/// <summary>Time since each weapon's last card, by the weapon's class.</summary>
	readonly Dictionary<string, RealTimeSince> _sinceShown = [];
	BaseInventoryComponent _inventory;
	RealTimeUntil _nextScan;
	RealTimeUntil _spawnGraceEnds;
	RealTimeUntil _arrivalGroupEnds;
	WeaponCard _card;
	/// <summary>Whether the player has asked for the cards to stay.</summary>
	bool _staysOpen;
	/// <summary>The weapon that such a card was last shown for, or null if there was none.</summary>
	Weapon _shownFor;

	public WeaponCardSystem( Scene scene ) : base( scene ) => Listen( Stage.FinishUpdate, 0, ScanInventory, nameof( WeaponCardSystem ) );

	void ScanInventory()
	{
		if ( Application.IsDedicatedServer || !Game.IsPlaying || MilitaryConflictVietnam.Mounted is not { } mount ) return;
		UpdateOpenCard( mount );
		if ( !_nextScan ) return;
		_nextScan = ScanInterval;

		var player = Scene.GetAll<PlayerController>().FirstOrDefault( player => !player.IsProxy );
		var inventory = player.IsValid() ? player.GetComponentInChildren<BaseInventoryComponent>( true ) : null;
		if ( inventory != _inventory )
		{
			_inventory = inventory;
			_spawnGraceEnds = SpawnGraceTime;
			_arrived.Clear();
		}
		if ( !inventory.IsValid() ) return;

		var carried = inventory.Items.OfType<Weapon>().ToHashSet();
		if ( _spawnGraceEnds
			&& carried.Where( weapon => !_carried.Contains( weapon ) && CanHaveCard( weapon ) ).ToArray() is { Length: > 0 } arrived )
		{
			_arrived.AddRange( arrived );
			_arrivalGroupEnds = ArrivalGroupTime;
		}
		_carried = carried;
		if ( _staysOpen ) _arrived.Clear();
		if ( _arrived.Count == 0 || !_arrivalGroupEnds ) return;

		// Of several weapons, the one in the player's hands gets the card.
		var weapon = _arrived.Find( weapon => weapon == inventory.ActiveItem ) ?? _arrived.FindLast( carried.Contains );
		_arrived.Clear();
		if ( weapon.IsValid() ) ShowCard( mount, weapon );
	}

	/// <summary>Opens and closes the card by the key, and keeps it on the weapon in the player's hands.</summary>
	void UpdateOpenCard( MilitaryConflictVietnam mount )
	{
		if ( !_inventory.IsValid() ) return;
		// In a vehicle, the key is for the vehicle's facts.
		var isSeated = _inventory.GetComponentInParent<Sandbox.Movement.ISitTarget>() is not null;
		if ( StatsKey.IsPressed && !isSeated )
		{
			_staysOpen = !_card.IsValid();
			_shownFor = null;
			CloseCard();
		}
		if ( !_staysOpen || _inventory.ActiveItem as Weapon is var weapon && weapon == _shownFor && (weapon is null || _card.IsValid()) ) return;
		_shownFor = weapon;
		CloseCard();
		if ( !weapon.IsValid() || FindScript( weapon ) is not { } script || mount.WeaponFacts is not { } source ) return;
		ShowCard( source, weapon, script, source.GetFacts( script ) );
	}

	void CloseCard()
	{
		if ( _card.IsValid() ) _card.GameObject.Destroy();
		_card = null;
	}

	/// <summary>A launcher that comes with its rifle gets no card, nor does the gun that is left of a pair.</summary>
	static bool CanHaveCard( Weapon weapon ) => FindScript( weapon ) is not null && !LinkedLauncher.IsLinked( weapon )
		&& weapon is not Firearm { IsFromSplitPair: true, WasDropped: false };

	/// <summary>Null if the weapon gets no card: it is turned off, was shown a short while ago, or would be empty.</summary>
	Dictionary<string, string> FactsFor( WeaponFacts source, Weapon weapon, WeaponScriptData script )
	{
		if ( source is null || script is null ) return null;
		if ( weapon.GetComponent<WeaponOptions>( true ) is { StatsCard: false } ) return null;
		if ( _sinceShown.TryGetValue( script.ClassName, out var since ) && since < RepeatDelay ) return null;
		var facts = source.GetFacts( script );
		return facts.Count > 0 || WeaponKeys.GetKeys( weapon ).Any() ? facts : null;
	}

	/// <summary>Whether a card with this weapon's keys is on the screen or about to be. Other hints are redundant then.</summary>
	internal static bool ShowsKeysOf( Weapon weapon )
	{
		if ( weapon.Scene.GetSystem<WeaponCardSystem>() is not { } cards ) return false;
		if ( cards._card.IsValid() && cards._card.IsAbout( weapon ) ) return true;
		if ( !cards._spawnGraceEnds || !cards._inventory.IsValid() || weapon.Inventory != cards._inventory ) return false;
		var hasJustCome = !cards._carried.Contains( weapon ) || cards._arrived.Contains( weapon );
		return hasJustCome && CanHaveCard( weapon ) && cards.FactsFor( WeaponOptions.Facts, weapon, FindScript( weapon ) ) is not null;
	}

	/// <summary>Shows the local player a hint about a weapon's keys, unless a card shows them.</summary>
	internal static void ShowKeyHint( Weapon weapon, string text )
	{
		if ( !ShowsKeysOf( weapon ) ) Hint.Show( weapon.Scene, text );
	}

	void ShowCard( MilitaryConflictVietnam mount, Weapon weapon )
	{
		if ( FindScript( weapon ) is not { } script || mount.WeaponFacts is not { } source ) return;
		if ( FactsFor( source, weapon, script ) is not { } facts ) return;
		_sinceShown[script.ClassName] = 0;
		CloseCard();
		ShowCard( source, weapon, script, facts );
	}

	void ShowCard( WeaponFacts source, Weapon weapon, WeaponScriptData script, Dictionary<string, string> facts )
	{
		var icon = source.GetIcon( script ) ?? weapon.DisplayIcon;
		var name = source.GetName( script ) ?? weapon.DisplayName;
		_card = WeaponCard.Show( weapon, icon, name, facts, MilitaryConflictVietnam.IsGun( script ) ? script : null, _staysOpen );
	}

	/// <summary>Null for another game's weapon. Looks in the prefab too, as a weapon can arrive before its models have loaded.</summary>
	internal static WeaponScriptData FindScript( Weapon weapon )
	{
		if ( (weapon.Setup.Data ?? WeaponSetup.ReadData( weapon )) is { } data ) return data as WeaponScriptData;
		if ( weapon.GameObject.PrefabInstanceSource is not { Length: > 0 } path ) return null;
		var prefab = GameObject.GetPrefab( path )?.GetComponent<Weapon>( true );
		return prefab is null ? null : WeaponSetup.ReadData( prefab ) as WeaponScriptData;
	}
}
