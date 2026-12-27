namespace Source1.Mcv;

/// <summary>
/// A setting on a spawned weapon model that makes it more than a prop. While it is on, players can pick the prop up like a dropped weapon,
/// and get the weapon that the model shows.
/// </summary>
[Title( "Live Weapon" )]
[Category( "Source 1" )]
[Icon( "pan_tool" )]
public sealed class LiveWeapon : Component, Component.IPressable
{
	/// <summary>Whether players can pick this prop up as a real weapon, by walking over it or pressing use.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost )] public bool Live { get; set; }

	/// <summary>Seconds between two checks for players who touch the prop.</summary>
	const float TouchCheckInterval = 0.25f;
	/// <summary>Seconds until the next check after an inventory has refused the weapon.</summary>
	const float RefusalCooldown = 2;
	TimeUntil _nextTouchCheck;

	/// <summary>The prefab of the weapon that this prop shows, or null.</summary>
	string WeaponPrefabPath => GetComponent<ModelRenderer>() is { } look ? WeaponModelLookup.FindPrefab( look ) : null;

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || !_nextTouchCheck ) return;
		_nextTouchCheck = TouchCheckInterval;
		UpdateWeight();
		if ( !Live ) return;
		foreach ( var inventory in Scene.GetAll<BaseInventoryComponent>().ToArray() )
			if ( inventory.PickupMode == BaseInventoryComponent.PickupBehaviour.Touch && IsTouchedBy( inventory )
				&& GiveTo( inventory ) is not null ) return;
	}

	/// <summary>What the model looked like when its weight was last set.</summary>
	(Model Model, string Skin, ulong Parts) _weighedLook;

	/// <summary>Gives the prop the weight of the weapon it shows, which can change with its bodygroups or skin.</summary>
	void UpdateWeight()
	{
		if ( GetComponent<ModelRenderer>() is not { } look
			|| (look.Model, look.MaterialGroup, look.BodyGroups) is var currentLook && currentLook == _weighedLook ) return;
		_weighedLook = currentLook;
		var weight = GetComponent<WeaponWeight>( true );
		var isNew = !weight.IsValid();
		if ( isNew ) weight = AddComponent<WeaponWeight>();
		weight.ScriptWeight = WeaponModelLookup.FindWeapon( look )?.Mass ?? 0;
		if ( isNew && Network.Active ) Network.Refresh( weight );
	}

	/// <summary>Like an inventory's own check for items in reach, which doesn't find props.</summary>
	bool IsTouchedBy( BaseInventoryComponent inventory )
	{
		var reach = new Sphere( inventory.WorldPosition, inventory.PickupRadius );
		return GameObject.GetBounds().ClosestPoint( reach.Center ).Distance( reach.Center ) <= reach.Radius
			&& Scene.FindInPhysics( reach ).Any( found => found.GetComponentInParent<LiveWeapon>() == this );
	}

	/// <summary>
	/// Puts the weapon in the world and has the inventory pick it up, so that the inventory's own rules apply. Returns the weapon, or the
	/// pair of guns that it became part of. The weapon is destroyed already if the inventory had one like it and only took its rounds. Null
	/// if the inventory refused it; then the prop stays.
	/// </summary>
	BaseCombatWeapon GiveTo( BaseInventoryComponent inventory )
	{
		if ( GameObject.IsDestroyed || WeaponPrefabPath is not { } path || !IsUsefulTo( inventory, path )
			|| GameObject.GetPrefab( path ) is not { } prefab ) return null;

		var clone = prefab.Clone( new CloneConfig { Transform = WorldTransform.WithScale( 1 ), StartEnabled = false } );
		clone.NetworkSpawn( false, inventory.Network.Owner );
		var weapon = clone.GetComponent<BaseCombatWeapon>( true );
		inventory.PickupWorldItem( weapon );
		if ( !clone.IsDestroyed && weapon.Inventory != inventory )
		{
			clone.Destroy();
			_nextTouchCheck = RefusalCooldown;
			return null;
		}

		GameObject.Destroy();
		return (weapon as Firearm)?.JoinedPair ?? weapon;
	}

	/// <summary>An inventory holds one of each weapon. It takes a second one only for its rounds, or to make a pair of the two.</summary>
	static bool IsUsefulTo( BaseInventoryComponent inventory, string path )
	{
		var held = inventory.Items.OfType<BaseCombatWeapon>().FirstOrDefault( item => item.GameObject.PrefabInstanceSource == path );
		if ( held is null || GunPairs.FindPairPartner( inventory, path ) is not null ) return true;
		return held.UsesAmmo && (HasRoom( held.PrimaryAmmoType ) || HasRoom( held.SecondaryAmmoType ));

		bool HasRoom( BaseAmmoResource ammo ) => ammo is not null && inventory.GetAmmo( ammo ) < ammo.MaxReserve;
	}

	/// <summary>The inventory of the player who presses use, or null if the prop is only a prop to them.</summary>
	BaseInventoryComponent FindInventory( Component source )
	{
		if ( !Live || source?.GetComponentInParent<BaseInventoryComponent>( true ) is not { } inventory ) return null;
		if ( inventory.PickupMode == BaseInventoryComponent.PickupBehaviour.None ) return null;
		return WeaponPrefabPath is { } path && IsUsefulTo( inventory, path ) ? inventory : null;
	}

	// With the setting off, pressing use carries the prop about like any other.
	bool IPressable.CanPress( IPressable.Event e ) => FindInventory( e.Source ) is not null;

	IPressable.Tooltip? IPressable.GetTooltip( IPressable.Event e )
	{
		if ( FindInventory( e.Source ) is null ) return null;
		var name = GameObject.GetPrefab( WeaponPrefabPath )?.GetComponent<BaseCombatWeapon>( true )?.DisplayName;
		return new IPressable.Tooltip( name, "touch_app", "Pick up" );
	}

	bool IPressable.Press( IPressable.Event e )
	{
		RequestPickup( e.Source.GameObject );
		return true;
	}

	[Rpc.Host]
	void RequestPickup( GameObject source )
	{
		if ( PlayerRequest.FindSender( source ) is not { } player || FindInventory( player ) is not { } inventory ) return;
		if ( !PlayerRequest.IsInReach( player, GameObject ) ) return;
		// Pressing use puts the weapon in hand. Walking over it only does so if it's better than the one in hand.
		if ( GiveTo( inventory ) is { } weapon && weapon.IsValid() && weapon.Inventory == inventory ) inventory.Switch( weapon );
	}
}
