using System;

namespace Source1.Mcv;

/// <summary>
/// Finds the guns that belong together as pairs, and swaps guns in an inventory. The changes to inventories are for the host.
/// </summary>
static class GunPairs
{
	/// <summary>The prefab of one gun of a pair, or null if the game doesn't have that gun by itself.</summary>
	internal static string FindSinglePrefab( string path ) => FindSiblingPrefab( path, name => name switch
	{
		// The script is named dual_robust, but its guns are the sawed-off ones.
		"dual_robust" => "robust_sog",
		_ when name.StartsWith( "dual_", StringComparison.Ordinal ) => name["dual_".Length..],
		_ => null
	} );

	/// <summary>The prefab of a gun's pair, or null if the game has none.</summary>
	internal static string FindPairPrefab( string path ) => FindSiblingPrefab( path, name => name switch
	{
		"robust" => null,
		"robust_sog" => "dual_robust",
		_ => $"dual_{name}"
	} );

	/// <summary>The prefab of the weapon in the same folder with another name, or null if the mount has none.</summary>
	/// <param name="getSiblingName">Gives the other name for a weapon's name, or null.</param>
	static string FindSiblingPrefab( string path, Func<string, string> getSiblingName )
	{
		if ( string.IsNullOrEmpty( path ) ) return null;
		if ( getSiblingName( System.IO.Path.GetFileNameWithoutExtension( path ) ) is not { } name ) return null;
		var sibling = $"{path[..(path.LastIndexOf( '/' ) + 1)]}{name}.prefab";
		return Sandbox.Mounting.Directory.Get( MountContent.Of( path ) )?.GetByPath( sibling ) is null ? null : sibling;
	}

	internal static Firearm FindCarried( BaseInventoryComponent inventory, string path ) =>
		path is null ? null : inventory.Items.OfType<Firearm>().FirstOrDefault( gun => gun.PrefabPath == path );

	/// <summary>A player's gun that would become a pair with another gun of this prefab, or null. A second pair is never made.</summary>
	/// <param name="other">The other gun, if it may be in the inventory itself.</param>
	internal static Firearm FindPairPartner( BaseInventoryComponent inventory, string path, Firearm other = null )
	{
		if ( !inventory.GameObject.Root.GetComponent<PlayerController>().IsValid() ) return null;
		if ( FindPairPrefab( path ) is not { } pair || FindCarried( inventory, pair ) is not null ) return null;
		return inventory.Items.OfType<Firearm>().FirstOrDefault( gun => gun != other && gun.PrefabPath == path );
	}

	/// <summary>Moves spare rounds from one kind to another, as each weapon has a reserve of its own. What doesn't fit stays.</summary>
	internal static void MoveReserve( BaseInventoryComponent inventory, BaseAmmoResource from, BaseAmmoResource to )
	{
		if ( from is null || to is null || from == to ) return;
		if ( inventory.GetAmmo( from ) is var rounds && rounds is <= 0 or int.MaxValue ) return;
		inventory.SetAmmo( from, rounds - inventory.GiveAmmo( to, rounds ) );
	}

	/// <summary>Removes a gun for another one that is in the inventory already, and that takes its place in hand.</summary>
	internal static void ReplaceGun( BaseInventoryComponent inventory, Firearm old, Firearm replacement ) =>
		KeepInHand( inventory, inventory.ActiveItem == old ? replacement : inventory.ActiveItem, () => inventory.Remove( old ) );

	/// <summary>
	/// Makes a change that takes something out of an inventory, with <paramref name="item"/> in hand afterward. An inventory that loses
	/// something switches to the item with the highest <see cref="BaseInventoryItem.Value"/>, so that item gets the highest one meanwhile.
	/// </summary>
	internal static void KeepInHand( BaseInventoryComponent inventory, BaseInventoryItem item, Action change )
	{
		if ( !item.IsValid() )
		{
			change();
			return;
		}
		var value = item.Value;
		item.Value = int.MaxValue;
		change();
		if ( !item.IsValid() ) return;
		item.Value = value;
		inventory.Switch( item );
	}
}
