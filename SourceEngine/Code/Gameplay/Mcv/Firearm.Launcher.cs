namespace Source1.Mcv;

/// <summary>
/// A rifle with a launcher under its barrel. As in the game, a player carries the launcher as an item of its own beside the rifle
/// (<see cref="LinkedLauncher"/>): the weapon that is only that launcher, with its rounds and its own clips of the same model.
/// </summary>
public partial class Firearm
{
	/// <summary>The weapon that is the launcher under its barrel, such as m203. Null for a gun without one.</summary>
	[Property] public string LauncherWeapon { get; set; }
	/// <summary>What its launcher had loaded when it last left a player. Less than nothing until it's first carried, when it comes as the game gives it.</summary>
	[Sync( SyncFlags.FromHost )] public int LauncherRounds { get; set; } = -1;

	Weapon _launcher;

	/// <summary>On the host: a player who takes the rifle gets its launcher with it. Soldiers fire theirs as weapons of their own.</summary>
	void LinkLauncher( BaseInventoryComponent inventory )
	{
		if ( !Networking.IsHost || LauncherWeapon is null || !inventory.IsValid() || !inventory.GameObject.Root.GetComponent<PlayerController>().IsValid() ) return;
		if ( _launcher.IsValid() && _launcher.Inventory == inventory ) return;
		if ( ContentMount is not { } mount || GameObject.GetPrefab( $"mount://{mount.Ident}/entities/weapons/{LauncherWeapon}.prefab" ) is not { } prefab ) return;

		var clone = prefab.Clone( new CloneConfig { Transform = WorldTransform.WithScale( 1 ), StartEnabled = false } );
		if ( clone.GetComponent<Weapon>( true ) is not { } launcher )
		{
			clone.Destroy();
			return;
		}
		clone.AddComponent<LinkedLauncher>().Rifle = this;
		// One taken up again has what it had. A new one has the game's rounds, the spare ones going to the reserve.
		if ( LauncherRounds >= 0 ) launcher.Clip1 = LauncherRounds;
		clone.NetworkSpawn( false, inventory.Network.Owner );
		inventory.Add( launcher );
		if ( launcher.Inventory != inventory )
		{
			if ( !clone.IsDestroyed ) clone.Destroy();
			return;
		}
		_launcher = launcher;
	}

	/// <summary>On the host: the launcher goes when the rifle does, and keeps what it had loaded for whoever takes the rifle next.</summary>
	internal void Unlink( Weapon launcher )
	{
		if ( !Networking.IsHost || !launcher.IsValid() ) return;
		if ( this.IsValid() && !GameObject.IsDestroyed ) LauncherRounds = launcher.Clip1;
		if ( launcher.Inventory is { } inventory && inventory.IsValid() ) inventory.Remove( launcher );
		else launcher.GameObject.Destroy();
		if ( _launcher == launcher ) _launcher = null;
	}

	protected override void OnRemoved( BaseInventoryComponent inventory )
	{
		base.OnRemoved( inventory );
		if ( _launcher.IsValid() ) Unlink( _launcher );
	}
}
