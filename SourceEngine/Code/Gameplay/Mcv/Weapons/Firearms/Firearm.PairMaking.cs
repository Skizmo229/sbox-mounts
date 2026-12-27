using System;

namespace Source1.Mcv;

/// <summary>
/// Making a pair of two guns, and single guns of a pair. A player who picks up a second gun gets the pair, if the game has one, and a
/// player who drops one gun of a pair keeps the other. Pairs and single guns are different weapons, so the host makes the new weapon and
/// removes the old one.
/// </summary>
public partial class Firearm
{
	/// <summary>Whether this gun stayed in hand when its player dropped the other one of a pair.</summary>
	[Sync( SyncFlags.FromHost )] public bool IsFromSplitPair { get; private set; }
	/// <summary>On the host: the pair that this gun became half of when it was picked up. The gun itself is destroyed then.</summary>
	internal Firearm JoinedPair { get; private set; }
	// On the host: the skins of the two guns before they became this pair, which shows both in the skin of the right one.
	(int Right, int Left)? _originalSkins;

	internal string PrefabPath => GameObject.PrefabInstanceSource;

	/// <summary>On the host: turns this gun and the one like it that its new holder has into a pair. False if that can't be.</summary>
	bool TryJoinPair( BaseInventoryComponent inventory )
	{
		if ( GunPairs.FindPairPartner( inventory, PrefabPath, this ) is not { } held ) return false;
		if ( held.SpawnGun( GunPairs.FindPairPrefab( PrefabPath ), inventory, held.SkinChoice ) is not { } pair ) return false;

		// The player picks the pair up like any other weapon, and gets the notice and the sound for it.
		inventory.PickupWorldItem( pair );
		if ( pair.Inventory != inventory )
		{
			pair.GameObject.Destroy();
			return false;
		}

		Setup.ConfigureAmmo( this );
		// A gun that nobody has carried yet still has its spare rounds in the magazine too. They go to the reserve.
		var rounds = Clip1 < 0 ? ClipMaxSize : Clip1;
		var chambered = WasDropped ? WeaponCardSystem.FindScript( this )?.ChamberedRounds ?? 0 : 0;
		var loaded = Math.Min( rounds, ClipMaxSize + chambered );
		pair.Clip1 = Math.Max( held.Clip1, 0 ) + loaded;
		pair._originalSkins = (held.SkinChoice, SkinChoice);
		GunPairs.MoveReserve( inventory, held.PrimaryAmmoType, pair.PrimaryAmmoType );
		inventory.GiveAmmo( pair.PrimaryAmmoType, rounds - loaded );
		GunPairs.ReplaceGun( inventory, held, pair );
		JoinedPair = pair;
		GameObject.Destroy();
		return true;
	}

	/// <summary>Drops the left gun and keeps the right one, each with its rounds. A third gun like them is dropped instead.</summary>
	[Rpc.Host( NetFlags.OwnerOnly )]
	internal void DropOneOfPair()
	{
		if ( !IsPair || !CanBeDropped || Inventory is not { } inventory || !inventory.IsValid() || inventory.ActiveItem != this ) return;
		if ( GunPairs.FindSinglePrefab( PrefabPath ) is not { } single ) return;
		if ( GunPairs.FindCarried( inventory, single ) is { } third )
		{
			GunPairs.KeepInHand( inventory, this, () => inventory.Drop( third ) );
			return;
		}

		var rounds = Math.Max( Clip1, 0 );
		// The guns get their old skins back, unless the player has changed the pair's skin since.
		var skins = _originalSkins is { } own && own.Right == SkinChoice ? own : (Right: SkinChoice, Left: SkinChoice);
		if ( SpawnGun( single, inventory, skins.Left ) is not { } left ) return;
		if ( inventory.Add( left ) )
		{
			left.Clip1 = RoundsInGun( rounds, true );
			GunPairs.KeepInHand( inventory, this, () => inventory.Drop( left ) );
		}
		// If the left gun couldn't be dropped, the pair stays as it was.
		if ( left.Inventory is not null || left.IsHeld || !left.WasDropped )
		{
			left.GameObject.Destroy();
			return;
		}

		if ( SpawnGun( single, inventory, skins.Right, isFromSplitPair: true ) is not { } right ) return;
		if ( !inventory.Add( right ) )
		{
			right.GameObject.Destroy();
			return;
		}
		right.Clip1 = RoundsInGun( rounds, false );
		GunPairs.MoveReserve( inventory, PrimaryAmmoType, right.PrimaryAmmoType );
		GunPairs.ReplaceGun( inventory, this, right );
	}

	/// <summary>On the host: makes an empty gun with this one's settings, not in an inventory yet. Null if there is no such gun.</summary>
	Firearm SpawnGun( string path, BaseInventoryComponent inventory, int skin, bool isFromSplitPair = false )
	{
		if ( GameObject.GetPrefab( path ) is not { } prefab ) return null;
		var clone = prefab.Clone( new CloneConfig { Transform = inventory.WorldTransform.WithScale( 1 ), StartEnabled = false } );
		if ( clone.GetComponent<Firearm>( true ) is not { } gun )
		{
			clone.Destroy();
			return null;
		}
		(gun.Clip1, gun.SkinChoice, gun.IsFromSplitPair) = (0, skin, isFromSplitPair);
		gun.ModeIndex = Math.Max( WeaponCardSystem.FindScript( gun )?.Modes.IndexOf( FireMode ) ?? 0, 0 );
		if ( GetComponent<WeaponOptions>( true ) is { } options && gun.GetComponent<WeaponOptions>( true ) is { } copied )
			(copied.GameIcon, copied.StatsCard, copied.Spins) = (options.GameIcon, options.StatsCard, options.Spins);
		if ( GetComponent<WeaponWeight>( true ) is { } weight && gun.GetComponent<WeaponWeight>( true ) is { } newWeight )
			newWeight.UsesModelWeight = weight.UsesModelWeight;
		clone.NetworkSpawn( false, inventory.Network.Owner );
		return gun;
	}
}
