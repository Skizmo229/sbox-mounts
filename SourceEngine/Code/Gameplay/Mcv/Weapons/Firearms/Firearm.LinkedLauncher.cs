namespace Source1.Mcv;

/// <summary>
/// A rifle with a launcher under its barrel. As in the game, a player carries that launcher as a second item
/// (<see cref="LinkedLauncher"/>): the weapon that is only the launcher, with its own rounds and its own clips of the same view model.
/// </summary>
public partial class Firearm
{
	/// <summary>Prefab name of the weapon that is the launcher under this rifle's barrel, such as m203, or null.</summary>
	[Property] public string LauncherWeapon { get; set; }
	/// <summary>Rounds in the launcher when the rifle last left a player's inventory. -1 for the game's own number, until then.</summary>
	[Sync( SyncFlags.FromHost )] public int LauncherRounds { get; set; } = -1;
	/// <summary>On the host: the launcher in the holder's inventory.</summary>
	Weapon _linkedLauncher;

	/// <summary>The slot in the weapon bar of the launcher under this rifle's barrel, or null.</summary>
	int? LinkedLauncherSlot
	{
		get
		{
			if ( LauncherWeapon is null ) return null;
			var launcher = Inventory?.Items.FirstOrDefault( item => item.GetComponent<LinkedLauncher>( true )?.Rifle == this );
			return launcher is { Slot: >= 0 } ? launcher.Slot : null;
		}
	}

	protected override void OnRemoved( BaseInventoryComponent inventory )
	{
		base.OnRemoved( inventory );
		if ( _linkedLauncher.IsValid() ) UnlinkLauncher( _linkedLauncher );
	}

	/// <summary>On the host: gives a player who takes the rifle its launcher. Soldiers carry theirs as a weapon of its own.</summary>
	void LinkLauncher( BaseInventoryComponent inventory )
	{
		if ( !Networking.IsHost || LauncherWeapon is null || !inventory.IsValid() ) return;
		if ( !inventory.GameObject.Root.GetComponent<PlayerController>().IsValid() ) return;
		if ( _linkedLauncher.IsValid() && _linkedLauncher.Inventory == inventory ) return;
		if ( ContentMount is not { } mount ) return;
		if ( GameObject.GetPrefab( $"mount://{mount.Ident}/entities/weapons/{LauncherWeapon}.prefab" ) is not { } prefab ) return;

		var clone = prefab.Clone( new CloneConfig { Transform = WorldTransform.WithScale( 1 ), StartEnabled = false } );
		if ( clone.GetComponent<Weapon>( true ) is not { } launcher )
		{
			clone.Destroy();
			return;
		}
		clone.AddComponent<LinkedLauncher>().Rifle = this;
		// A new launcher has the game's rounds, and what doesn't fit in it goes to the reserve.
		if ( LauncherRounds >= 0 ) launcher.Clip1 = LauncherRounds;
		clone.NetworkSpawn( false, inventory.Network.Owner );
		inventory.Add( launcher );
		if ( launcher.Inventory != inventory )
		{
			if ( !clone.IsDestroyed ) clone.Destroy();
			return;
		}
		_linkedLauncher = launcher;
	}

	/// <summary>On the host: removes the launcher with its rifle, and keeps its rounds for whoever takes the rifle next.</summary>
	internal void UnlinkLauncher( Weapon launcher )
	{
		if ( !Networking.IsHost || !launcher.IsValid() ) return;
		if ( this.IsValid() && !GameObject.IsDestroyed ) LauncherRounds = launcher.Clip1;
		if ( launcher.Inventory is { } inventory && inventory.IsValid() ) inventory.Remove( launcher );
		else launcher.GameObject.Destroy();
		if ( _linkedLauncher == launcher ) _linkedLauncher = null;
	}
}
