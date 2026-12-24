using System;

namespace Source1.Mcv;

/// <summary>
/// The guns of a pair one at a time. Letting go of one leaves the other, which is a weapon of its own, and picking up a second one of a gun that
/// has a pair makes the two into it. The host does both.
/// </summary>
public partial class Firearm
{
	/// <summary>The gun that stayed in hand when the other of its pair was let go of.</summary>
	[Sync( SyncFlags.FromHost )] public bool IsLeftOver { get; private set; }

	/// <summary>On the host: the pair that this gun became half of when it was picked up.</summary>
	internal Firearm Joined { get; private set; }

	// On the host: the skins its guns had before. Both are shown in the first one's.
	(int Right, int Left)? _skins;

	/// <summary>The prefab of one gun of a pair, or null if the game doesn't have that by itself.</summary>
	internal static string SingleOf( string path ) => Sibling( path, name => name switch
	{
		// These two are the sawed-off ones, by their script's name for them.
		"dual_robust" => "robust_sog",
		_ when name.StartsWith( "dual_", StringComparison.Ordinal ) => name["dual_".Length..],
		_ => null
	} );

	/// <summary>The prefab of a pair of a gun, or null if the game has none.</summary>
	internal static string PairOf( string path ) => Sibling( path, name => name switch
	{
		"robust" => null,
		"robust_sog" => "dual_robust",
		_ => $"dual_{name}"
	} );

	static string Sibling( string path, Func<string, string> named )
	{
		if ( string.IsNullOrEmpty( path ) || named( System.IO.Path.GetFileNameWithoutExtension( path ) ) is not { } name ) return null;
		var sibling = $"{path[..(path.LastIndexOf( '/' ) + 1)]}{name}.prefab";
		return Sandbox.Mounting.Directory.Get( MountContent.Of( path ) )?.GetByPath( sibling ) is null ? null : sibling;
	}

	string PrefabPath => GameObject.PrefabInstanceSource;

	static Firearm Carried( BaseInventoryComponent inventory, string path ) => path is null ? null : inventory.Items.OfType<Firearm>().FirstOrDefault( gun => gun.PrefabPath == path );

	/// <summary>The gun in an inventory that another one from this prefab would make a pair with. Only players carry pairs that they put together.</summary>
	internal static Firearm PartnerFor( BaseInventoryComponent inventory, string path, Firearm other = null )
	{
		if ( !inventory.GameObject.Root.GetComponent<PlayerController>().IsValid() || PairOf( path ) is not { } pair || Carried( inventory, pair ) is not null ) return null;
		return inventory.Items.OfType<Firearm>().FirstOrDefault( gun => gun != other && gun.PrefabPath == path );
	}

	/// <summary>On the host: makes a pair of this gun and the one like it that its new holder has already. False if there is none, or no such pair.</summary>
	bool JoinPair( BaseInventoryComponent inventory )
	{
		if ( PartnerFor( inventory, PrefabPath, this ) is not { } held || held.Make( PairOf( PrefabPath ), inventory, held.SkinChoice ) is not { } pair ) return false;

		// As any other weapon that is picked up, with the player's notice and sound for it.
		inventory.PickupWorldItem( pair );
		if ( pair.Inventory != inventory )
		{
			pair.GameObject.Destroy();
			return false;
		}

		Setup.ConfigureAmmo( this );
		// One that nobody has carried yet has its spare rounds in the magazine too.
		var rounds = Clip1 < 0 ? ClipMaxSize : Clip1;
		var loaded = Math.Min( rounds, ClipMaxSize + (WasDropped ? WeaponCards.Script( this )?.ChamberedRounds ?? 0 : 0) );
		pair.Clip1 = Math.Max( held.Clip1, 0 ) + loaded;
		pair._skins = (held.SkinChoice, SkinChoice);
		MoveReserve( inventory, held.PrimaryAmmoType, pair.PrimaryAmmoType );
		inventory.GiveAmmo( pair.PrimaryAmmoType, rounds - loaded );
		Replace( inventory, held, pair );
		Joined = pair;
		GameObject.Destroy();
		return true;
	}

	/// <summary>Lets go of the left gun and keeps the right one, each with the rounds that are in it.</summary>
	[Rpc.Host( NetFlags.OwnerOnly )]
	internal void DropOne()
	{
		if ( !IsPair || !CanBeDropped || Inventory is not { } inventory || !inventory.IsValid() || inventory.ActiveItem != this || SingleOf( PrefabPath ) is not { } single ) return;
		// Someone with a third one lets go of that, and still has two.
		if ( Carried( inventory, single ) is { } third )
		{
			Keep( inventory, this, () => inventory.Drop( third ) );
			return;
		}

		var rounds = Math.Max( Clip1, 0 );
		// Their own skins, unless the pair's was changed since.
		var skins = _skins is { } own && own.Right == SkinChoice ? own : (Right: SkinChoice, Left: SkinChoice);
		if ( Make( single, inventory, skins.Left ) is not { } left ) return;
		if ( inventory.Add( left ) )
		{
			left.Clip1 = RoundsIn( rounds, true );
			Keep( inventory, this, () => inventory.Drop( left ) );
		}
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

	/// <summary>On the host: another weapon with this one's settings, empty and nobody's yet.</summary>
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
		if ( GetComponent<WeaponWeight>( true ) is { } weight && gun.GetComponent<WeaponWeight>( true ) is { } weighed ) weighed.IsOriginal = weight.IsOriginal;
		clone.NetworkSpawn( false, inventory.Network.Owner );
		return gun;
	}

	/// <summary>Each weapon has a reserve of its own. What doesn't fit in the other's stays where it is.</summary>
	static void MoveReserve( BaseInventoryComponent inventory, BaseAmmoResource from, BaseAmmoResource to )
	{
		if ( from is null || to is null || from == to || inventory.GetAmmo( from ) is var rounds && rounds is <= 0 or int.MaxValue ) return;
		inventory.SetAmmo( from, rounds - inventory.GiveAmmo( to, rounds ) );
	}

	/// <summary>Takes a gun away for another that is carried already, in hand too if the first one was.</summary>
	static void Replace( BaseInventoryComponent inventory, Firearm old, Firearm now ) =>
		Keep( inventory, inventory.ActiveItem == old ? now : inventory.ActiveItem, () => inventory.Remove( old ) );

	/// <summary>An inventory that loses something takes up the best thing it has left. This has it be the one that's wanted, so that no other comes to hand between.</summary>
	static void Keep( BaseInventoryComponent inventory, BaseInventoryItem item, Action change )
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

/// <summary>
/// Tells a tap of the drop key from holding it while a pair is in hand: one lets go of one gun, the other of both. The game drops at the press, so
/// this takes that from it, and only for a pair whose guns the game also has by themselves.
/// </summary>
public sealed class PairDrops : GameObjectSystem<PairDrops>
{
	internal const string Action = "drop";
	/// <summary>In seconds.</summary>
	const float HoldFor = 0.35f;

	Firearm _pair;
	RealTimeSince _pressed;

	// Before the player's own controls, which run as the components update.
	public PairDrops( Scene scene ) : base( scene ) => Listen( Stage.StartUpdate, 0, Look, nameof( PairDrops ) );

	void Look()
	{
		if ( Application.IsDedicatedServer || !Game.IsPlaying ) return;
		if ( _pair is not null )
		{
			var pair = _pair;
			if ( !pair.IsValid() || !pair.IsActive ) _pair = null;
			else if ( !Input.Down( Action ) )
			{
				_pair = null;
				pair.DropOne();
			}
			else if ( _pressed >= HoldFor )
			{
				_pair = null;
				pair.Inventory.Drop( pair );
			}
			return;
		}

		if ( !Input.Pressed( Action ) ) return;
		var player = Scene.GetAll<PlayerController>().FirstOrDefault( player => !player.IsProxy );
		if ( !player.IsValid() || !player.UseInputControls || player.GetComponentInChildren<BaseInventoryComponent>( true )?.ActiveItem is not Firearm { IsPair: true } held
			|| Firearm.SingleOf( held.GameObject.PrefabInstanceSource ) is null ) return;
		_pair = held;
		_pressed = 0;
		Input.Clear( Action );
	}
}
