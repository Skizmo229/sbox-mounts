using System;

namespace Source1.Mcv;

/// <summary>
/// A crate of explosives that gives one to whoever presses use on it, like the crates of the game's demolition mode
/// (vietnam_demolition_controller). Someone who already carries one, or who is on the wrong side, gets nothing. The game's crates never run
/// out unless a map sets a refill time. Here each player can take a few, and gets each of them back after a while.
/// </summary>
[Title( "MCV Dynamite Crate" ), Category( "Source Engine" ), Icon( "inventory_2" )]
public sealed class DynamiteCrate : Component, Component.IPressable
{
	/// <summary>Who can take explosives from a crate.</summary>
	public enum Sides { Both, US, VC }

	[Property] public string MountName { get; set; } = "mcv";
	/// <summary>The weapon that the crate gives, by the name of its prefab: dynamite or c4.</summary>
	[Property] public string WeaponName { get; set; } = "dynamite";
	/// <summary>Who can take from the crate (the game's explosive_owner). A player's side is that of their uniform or loadout.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost )] public Sides Side { get; set; }
	/// <summary>How many one player can take before they have to wait, or 0 for no limit.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Range( 0, 10 ), Step( 1 )] public int MaxPerPlayer { get; set; } = 3;
	/// <summary>Seconds until a player gets back each one that they took.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Range( 0, 300 ), Step( 5 )] public float RefillDelay { get; set; } = 60;

	/// <summary>
	/// When each player gets back those that they took. By the id of their connection, because their object changes when they come back
	/// from the dead.
	/// </summary>
	readonly Dictionary<Guid, List<TimeUntil>> _refillTimes = [];

	string PrefabPath => $"mount://{MountName}/entities/weapons/{WeaponName}.prefab";
	string ExplosiveTitle => string.Equals( WeaponName, "c4", StringComparison.OrdinalIgnoreCase ) ? "C4" : "dynamite";

	bool IPressable.CanPress( IPressable.Event e ) => e.Source?.GetComponentInParent<PlayerController>().IsValid() == true;

	IPressable.Tooltip? IPressable.GetTooltip( IPressable.Event e ) =>
		new IPressable.Tooltip( "Explosives", "local_fire_department",
			Side == Sides.Both ? $"Take {ExplosiveTitle}" : $"Take {ExplosiveTitle} ({Side} only)" );

	bool IPressable.Press( IPressable.Event e )
	{
		Take( e.Source.GameObject );
		return true;
	}

	/// <summary>Gives the player one, or tells them why not.</summary>
	[Rpc.Host]
	void Take( GameObject source )
	{
		if ( PlayerRequest.FindSender( source ) is not { } player || !PlayerRequest.IsInReach( player, GameObject ) ) return;
		if ( player.GetComponent<BaseInventoryComponent>() is not { } inventory ) return;

		var side = Teams.GetPlayerTeam( player );
		if ( Side != Sides.Both && side.ToString() != Side.ToString() )
		{
			SupplyRules.Refuse( player, "Your team doesn't own these explosives." );
			return;
		}

		var held = FindCarried( inventory );
		if ( held is BaseCombatWeapon weapon && (weapon.PrimaryAmmoType is null || weapon.Inventory.GetAmmo( weapon.PrimaryAmmoType ) > 0) )
		{
			SupplyRules.Refuse( player, $"You already carry {ExplosiveTitle}." );
			return;
		}

		// Those whose time is up don't count anymore.
		var id = player.Network.Owner?.Id ?? player.GameObject.Id;
		var taken = _refillTimes.TryGetValue( id, out var list ) ? list : _refillTimes[id] = [];
		taken.RemoveAll( back => back );
		if ( MaxPerPlayer > 0 && taken.Count >= MaxPerPlayer )
		{
			var wait = (int)MathF.Ceiling( taken.Min( back => (float)back ) );
			SupplyRules.Refuse( player, $"You have wasted enough explosives. More in {wait} s." );
			return;
		}

		var given = Give( inventory, held );
		if ( given is null )
		{
			SupplyRules.Refuse( player, $"You can't carry any {ExplosiveTitle}." );
			return;
		}
		if ( inventory.ActiveItem != given ) inventory.Switch( given );
		taken.Add( RefillDelay );
		SupplyRules.PlaySound( "BaseCombatCharacter.AmmoPickup", WorldPosition );
		Hint.ShowTo( player, MaxPerPlayer > 0
			? $"You took {ExplosiveTitle} ({MaxPerPlayer - taken.Count} more for now)." : $"You took {ExplosiveTitle}." );
	}

	/// <summary>The explosive of this crate that someone already carries, or null.</summary>
	BaseInventoryItem FindCarried( BaseInventoryComponent inventory ) => inventory.Items.FirstOrDefault( item =>
		string.Equals( item.GameObject.PrefabInstanceSource, PrefabPath, StringComparison.OrdinalIgnoreCase ) );

	/// <summary>Adds one to an inventory, or returns null if it doesn't fit.</summary>
	/// <param name="held">The item of a player whose last one is used up. It only needs a round.</param>
	BaseInventoryItem Give( BaseInventoryComponent inventory, BaseInventoryItem held )
	{
		if ( held is BaseCombatWeapon empty && empty.PrimaryAmmoType is { } ammo )
		{
			inventory.SetAmmo( ammo, 1 );
			return empty;
		}
		return GameObject.GetPrefab( PrefabPath ) is { } prefab ? inventory.Pickup( prefab ) : null;
	}

	internal static EntityDefinition CreateDefinition( string mount, string name, string title, string model ) =>
		new( mount, EntityKind.Building, name, title, model, null )
		{
			Description = "Press use to take dynamite",
			RequiredPrefabs = ["entities/weapons/dynamite.prefab"],
			Build = p =>
			{
				PlaceablePrefab.AddBody( p, p.Root );
				p.Root.AddComponent<DynamiteCrate>().MountName = mount;
				ThumbnailView.Item.AddTo( p.Root );
			}
		};
}
