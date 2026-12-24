using System;

namespace Source1.Mcv;

/// <summary>
/// Making a pair of two guns, and one gun of a pair. Picking up a second gun of a kind that the game has as a pair turns the two into that
/// pair, and dropping one gun of a pair leaves the other in hand. A pair and a single gun are different weapons, so each time the host
/// makes the new weapon and removes the old one.
/// </summary>
public partial class Firearm
{
	/// <summary>Whether this is the gun that stayed in hand when a player dropped the other one of a pair.</summary>
	[Sync( SyncFlags.FromHost )] public bool IsLeftOver { get; private set; }

	/// <summary>On the host: the pair that this gun became half of when it was picked up. The gun itself is destroyed then.</summary>
	internal Firearm Joined { get; private set; }

	// On the host: the skins that the two guns had before they became this pair. The pair shows both in the skin of the right one.
	(int Right, int Left)? _skins;

	/// <summary>The path of the prefab of one gun of a pair, or null if the game doesn't have that gun by itself.</summary>
	internal static string SingleOf( string path ) => Sibling( path, name => name switch
	{
		// The script calls this pair dual_robust, but its guns are the sawed-off ones.
		"dual_robust" => "robust_sog",
		_ when name.StartsWith( "dual_", StringComparison.Ordinal ) => name["dual_".Length..],
		_ => null
	} );

	/// <summary>The path of the prefab of a gun's pair, or null if the game has none.</summary>
	internal static string PairOf( string path ) => Sibling( path, name => name switch
	{
		"robust" => null,
		"robust_sog" => "dual_robust",
		_ => $"dual_{name}"
	} );
	/// <summary>The path of the weapon in the same folder with another name, or null if the mount has no such weapon.</summary>
	/// <param name="path">The path of a weapon's prefab.</param>
	/// <param name="named">Gives the other name for a weapon's name, or null for none.</param>
	static string Sibling( string path, Func<string, string> named )
	{
		if ( string.IsNullOrEmpty( path ) || named( System.IO.Path.GetFileNameWithoutExtension( path ) ) is not { } name ) return null;
		var sibling = $"{path[..(path.LastIndexOf( '/' ) + 1)]}{name}.prefab";
		return Sandbox.Mounting.Directory.Get( MountContent.Of( path ) )?.GetByPath( sibling ) is null ? null : sibling;
	}

	string PrefabPath => GameObject.PrefabInstanceSource;

	/// <summary>The gun with this prefab in an inventory, or null.</summary>
	static Firearm Carried( BaseInventoryComponent inventory, string path ) =>
		path is null ? null : inventory.Items.OfType<Firearm>().FirstOrDefault( gun => gun.PrefabPath == path );

	/// <summary>
	/// The gun in an inventory that would become a pair with another gun of this prefab, or null. There is none if the inventory has that
	/// pair already. Only players put pairs together.
	/// </summary>
	/// <param name="inventory">The inventory to look in.</param>
	/// <param name="path">The path of the prefab of the other gun.</param>
	/// <param name="other">The other gun, if it may be in the inventory itself.</param>
	internal static Firearm PartnerFor( BaseInventoryComponent inventory, string path, Firearm other = null )
	{
		if ( !inventory.GameObject.Root.GetComponent<PlayerController>().IsValid() ) return null;
		if ( PairOf( path ) is not { } pair || Carried( inventory, pair ) is not null ) return null;
		return inventory.Items.OfType<Firearm>().FirstOrDefault( gun => gun != other && gun.PrefabPath == path );
	}

	/// <summary>
	/// On the host: turns this gun and the one like it that its new holder has already into a pair. False if the holder has none, or if the
	/// game has no such pair.
	/// </summary>
	bool JoinPair( BaseInventoryComponent inventory )
	{
		if ( PartnerFor( inventory, PrefabPath, this ) is not { } held ) return false;
		if ( held.Make( PairOf( PrefabPath ), inventory, held.SkinChoice ) is not { } pair ) return false;

		// The player picks the pair up as any other weapon, so they get the notice and the sound for it.
		inventory.PickupWorldItem( pair );
		if ( pair.Inventory != inventory )
		{
			pair.GameObject.Destroy();
			return false;
		}

		Setup.ConfigureAmmo( this );
		// A gun that nobody has carried yet still has its spare rounds in the magazine too. They go to the reserve.
		var rounds = Clip1 < 0 ? ClipMaxSize : Clip1;
		var chambered = WasDropped ? WeaponCards.Script( this )?.ChamberedRounds ?? 0 : 0;
		var loaded = Math.Min( rounds, ClipMaxSize + chambered );
		pair.Clip1 = Math.Max( held.Clip1, 0 ) + loaded;
		pair._skins = (held.SkinChoice, SkinChoice);
		MoveReserve( inventory, held.PrimaryAmmoType, pair.PrimaryAmmoType );
		inventory.GiveAmmo( pair.PrimaryAmmoType, rounds - loaded );
		Replace( inventory, held, pair );
		Joined = pair;
		GameObject.Destroy();
		return true;
	}

	/// <summary>Drops the left gun of the pair and keeps the right one, each with the rounds that are in it.</summary>
	[Rpc.Host( NetFlags.OwnerOnly )]
	internal void DropOne()
	{
		if ( !IsPair || !CanBeDropped || Inventory is not { } inventory || !inventory.IsValid() || inventory.ActiveItem != this ) return;
		if ( SingleOf( PrefabPath ) is not { } single ) return;
		// A player who carries a third gun like these two drops that one, and keeps the pair.
		if ( Carried( inventory, single ) is { } third )
		{
			KeepInHand( inventory, this, () => inventory.Drop( third ) );
			return;
		}

		var rounds = Math.Max( Clip1, 0 );
		// The guns get back the skins they had before, unless the player has changed the pair's skin since.
		var skins = _skins is { } own && own.Right == SkinChoice ? own : (Right: SkinChoice, Left: SkinChoice);
		if ( Make( single, inventory, skins.Left ) is not { } left ) return;
		if ( inventory.Add( left ) )
		{
			left.Clip1 = RoundsIn( rounds, true );
			KeepInHand( inventory, this, () => inventory.Drop( left ) );
		}
		// If the left gun couldn't be dropped, the pair stays as it was.
		if ( left.Inventory is not null || left.IsHeld || !left.WasDropped )
		{
			left.GameObject.Destroy();
			return;
		}

		if ( Make( single, inventory, skins.Right, true ) is not { } right ) return;
		if ( !inventory.Add( right ) )
		{
			right.GameObject.Destroy();
			return;
		}
		right.Clip1 = RoundsIn( rounds, false );
		MoveReserve( inventory, PrimaryAmmoType, right.PrimaryAmmoType );
		Replace( inventory, this, right );
	}

	/// <summary>
	/// On the host: makes a gun with this one's settings, with no rounds in it and in nobody's inventory yet. Null if there is no such gun.
	/// </summary>
	/// <param name="path">The path of the prefab of the gun to make.</param>
	/// <param name="inventory">The inventory of the player it's for.</param>
	/// <param name="skin">The new gun's <see cref="SkinChoice"/>.</param>
	/// <param name="isLeftOver">The new gun's <see cref="IsLeftOver"/>.</param>
	Firearm Make( string path, BaseInventoryComponent inventory, int skin, bool isLeftOver = false )
	{
		if ( GameObject.GetPrefab( path ) is not { } prefab ) return null;
		var clone = prefab.Clone( new CloneConfig { Transform = inventory.WorldTransform.WithScale( 1 ), StartEnabled = false } );
		if ( clone.GetComponent<Firearm>( true ) is not { } gun )
		{
			clone.Destroy();
			return null;
		}
		(gun.Clip1, gun.SkinChoice, gun.IsLeftOver) = (0, skin, isLeftOver);
		gun.ModeIndex = Math.Max( WeaponCards.Script( gun )?.Modes.IndexOf( Mode ) ?? 0, 0 );
		if ( GetComponent<WeaponOptions>( true ) is { } options && gun.GetComponent<WeaponOptions>( true ) is { } copied )
			(copied.GameIcon, copied.StatsCard, copied.Spins) = (options.GameIcon, options.StatsCard, options.Spins);
		if ( GetComponent<WeaponWeight>( true ) is { } weight && gun.GetComponent<WeaponWeight>( true ) is { } newWeight )
			newWeight.IsOriginal = weight.IsOriginal;
		clone.NetworkSpawn( false, inventory.Network.Owner );
		return gun;
	}

	/// <summary>
	/// Moves the spare rounds of one kind to another kind, as each weapon has a reserve of its own. Rounds that don't fit stay where they
	/// are.
	/// </summary>
	static void MoveReserve( BaseInventoryComponent inventory, BaseAmmoResource from, BaseAmmoResource to )
	{
		if ( from is null || to is null || from == to ) return;
		if ( inventory.GetAmmo( from ) is var rounds && rounds is <= 0 or int.MaxValue ) return;
		inventory.SetAmmo( from, rounds - inventory.GiveAmmo( to, rounds ) );
	}

	/// <summary>
	/// Removes a gun from an inventory for another one that is in there already. The other one is in hand afterward if the first one was.
	/// </summary>
	static void Replace( BaseInventoryComponent inventory, Firearm old, Firearm now ) =>
		KeepInHand( inventory, inventory.ActiveItem == old ? now : inventory.ActiveItem, () => inventory.Remove( old ) );

	/// <summary>
	/// Makes a change that takes something out of an inventory, with an item of choice in hand afterward. An inventory that loses something
	/// switches to the item of the highest value it has left. So the item has the highest of all values during the change, and no other
	/// weapon comes to hand in between.
	/// </summary>
	static void KeepInHand( BaseInventoryComponent inventory, BaseInventoryItem item, Action change )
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
