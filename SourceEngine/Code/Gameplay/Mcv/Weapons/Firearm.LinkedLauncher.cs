namespace Source1.Mcv;

/// <summary>
/// The rifle's side of a launcher under its barrel. As in the game, a player carries the launcher as an item of its own beside the rifle
/// (<see cref="LinkedLauncher"/>). That item is the weapon that is only the launcher, with its own rounds and its own clips of the same
/// viewmodel.
/// </summary>
public partial class Firearm
{
	/// <summary>The name of the weapon that is the launcher under this rifle's barrel, such as m203. Null for a gun without one.</summary>
	[Property] public string LauncherWeapon { get; set; }
	/// <summary>
	/// The rounds that the launcher had loaded when the rifle last left a player's inventory. It is -1 until a player first carries the
	/// rifle; then the launcher comes with the rounds the game gives it.
	/// </summary>
	[Sync( SyncFlags.FromHost )] public int LauncherRounds { get; set; } = -1;

	/// <summary>On the host: the launcher that goes with this rifle in its holder's inventory.</summary>
	Weapon _launcher;

	/// <summary>
	/// On the host: gives a player who takes the rifle its launcher as well. Soldiers get none, as theirs are weapons that they carry
	/// besides.
	/// </summary>
	void LinkLauncher( BaseInventoryComponent inventory )
	{
		if ( !Networking.IsHost || LauncherWeapon is null || !inventory.IsValid() ) return;
		if ( !inventory.GameObject.Root.GetComponent<PlayerController>().IsValid() ) return;
		if ( _launcher.IsValid() && _launcher.Inventory == inventory ) return;
		if ( ContentMount is not { } mount ) return;
		if ( GameObject.GetPrefab( $"mount://{mount.Ident}/entities/weapons/{LauncherWeapon}.prefab" ) is not { } prefab ) return;

		var clone = prefab.Clone( new CloneConfig { Transform = WorldTransform.WithScale( 1 ), StartEnabled = false } );
		if ( clone.GetComponent<Weapon>( true ) is not { } launcher )
		{
			clone.Destroy();
			return;
		}
		clone.AddComponent<LinkedLauncher>().Rifle = this;
		// If the rifle was carried before, its launcher has the rounds it had then. A new launcher has the game's, and what doesn't fit in
		// it goes to the reserve.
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

	/// <summary>
	/// On the host: takes the launcher away when the rifle goes, and notes the rounds it has loaded for whoever takes the rifle next.
	/// </summary>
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
