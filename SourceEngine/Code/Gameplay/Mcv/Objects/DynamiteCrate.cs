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
	[Property] public string Weapon { get; set; } = "dynamite";
	/// <summary>Who can take from the crate (the game's explosive_owner). A player's side is that of their uniform or loadout.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost )] public Sides Side { get; set; }
	/// <summary>How many one player can take before they have to wait, or 0 for no limit.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Range( 0, 10 ), Step( 1 )] public int MostPerPlayer { get; set; } = 3;
	/// <summary>Seconds until a player can take another one for each that they took.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Range( 0, 300 ), Step( 5 )] public float RefillDelay { get; set; } = 60;

	/// <summary>
	/// For each player, by the id of their connection, the times at which they can again take each of the ones that they took. A player who
	/// comes back from the dead is a new object, so that object's id wouldn't do.
	/// </summary>
	readonly Dictionary<Guid, List<TimeUntil>> _taken = [];

	string PrefabPath => $"mount://{MountName}/entities/weapons/{Weapon}.prefab";
	/// <summary>What the messages to players call the explosive.</summary>
	string Explosive => string.Equals( Weapon, "c4", StringComparison.OrdinalIgnoreCase ) ? "C4" : "dynamite";

	/// <summary>The explosive of this crate that someone already carries, or null.</summary>
	BaseInventoryItem Carried( BaseInventoryComponent inventory ) => inventory.Items.FirstOrDefault( item =>
		string.Equals( item.GameObject.PrefabInstanceSource, PrefabPath, StringComparison.OrdinalIgnoreCase ) );

	bool IPressable.CanPress( IPressable.Event e ) => e.Source?.GetComponentInParent<PlayerController>().IsValid() == true;

	IPressable.Tooltip? IPressable.GetTooltip( IPressable.Event e ) =>
		new IPressable.Tooltip( "Explosives", "local_fire_department",
			Side == Sides.Both ? $"Take {Explosive}" : $"Take {Explosive} ({Side} only)" );

	bool IPressable.Press( IPressable.Event e )
	{
		Take( e.Source.GameObject );
		return true;
	}

	/// <summary>Gives the player one, or tells them why not.</summary>
	[Rpc.Host]
	void Take( GameObject source )
	{
		var player = source?.Root.GetComponent<PlayerController>();
		if ( !player.IsValid() || (Rpc.Caller is not null && player.Network.Owner != Rpc.Caller) ) return;
		var eye = player.EyeTransform.Position;
		if ( eye.Distance( GameObject.GetBounds().ClosestPoint( eye ) ) > player.ReachLength ) return;
		if ( player.GetComponent<BaseInventoryComponent>() is not { } inventory ) return;

		var side = Teams.OfPlayer( player );
		if ( Side != Sides.Both && side.ToString() != Side.ToString() )
		{
			Aid.Refuse( player, "Your team doesn't own these explosives." );
			return;
		}

		var held = Carried( inventory );
		if ( held is BaseCombatWeapon weapon && (weapon.PrimaryAmmoType is null || weapon.Inventory.GetAmmo( weapon.PrimaryAmmoType ) > 0) )
		{
			Aid.Refuse( player, $"You already carry {Explosive}." );
			return;
		}

		// The ones whose time is up don't count anymore.
		var id = player.Network.Owner?.Id ?? player.GameObject.Id;
		var taken = _taken.TryGetValue( id, out var list ) ? list : _taken[id] = [];
		taken.RemoveAll( back => back );
		if ( MostPerPlayer > 0 && taken.Count >= MostPerPlayer )
		{
			var wait = (int)MathF.Ceiling( taken.Min( back => (float)back ) );
			Aid.Refuse( player, $"You have wasted enough explosives. More in {wait} s." );
			return;
		}

		// A player whose last one is used up still has the item. It only needs a round.
		BaseInventoryItem given = null;
		if ( held is BaseCombatWeapon empty && empty.PrimaryAmmoType is { } ammo )
		{
			inventory.SetAmmo( ammo, 1 );
			given = empty;
		}
		else if ( GameObject.GetPrefab( PrefabPath ) is { } prefab ) given = inventory.Pickup( prefab );
		if ( given is null )
		{
			Aid.Refuse( player, $"You can't carry any {Explosive}." );
			return;
		}
		if ( inventory.ActiveItem != given ) inventory.Switch( given );
		taken.Add( RefillDelay );
		Aid.PlaySound( "BaseCombatCharacter.AmmoPickup", WorldPosition );
		Hint.Tell( player, MostPerPlayer > 0
			? $"You took {Explosive} ({MostPerPlayer - taken.Count} more for now)." : $"You took {Explosive}." );
	}

	/// <summary>A crate for the spawn menu, with one of the game's models.</summary>
	internal static EntityDefinition Definition( string mount, string name, string title, string model ) =>
		new( mount, EntityKind.Building, name, title, model, null )
		{
			Description = "Press use to take dynamite",
			RequiredPrefabs = ["entities/weapons/dynamite.prefab"],
			Build = p =>
			{
				p.Root.NetworkMode = NetworkMode.Object;
				p.Root.Tags.Add( "removable" );
				p.AddModel( p.Root );
				p.Model.Collider = p.Root.AddComponent<ModelCollider>();
				p.Root.AddComponent<DynamiteCrate>().MountName = mount;
				MenuPicture.Thing.Set( p.Root );
			}
		};
}
