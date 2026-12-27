namespace Source1.Mcv;

/// <summary>
/// The launcher under a rifle's barrel, which a player carries as an item of its own. As in the game, the rifle is in one slot of the
/// weapon bar and its launcher in the slot for grenades. In the world the two are one weapon: the launcher comes and goes with the rifle,
/// and dropping either of them drops the rifle with the launcher on it.
/// </summary>
[Hide]
public sealed class LinkedLauncher : Component
{
	/// <summary>The rifle that the launcher is under.</summary>
	[Sync( SyncFlags.FromHost )] public Firearm Rifle { get; set; }

	/// <summary>Whether a weapon is the launcher under a rifle that is carried with it.</summary>
	internal static bool IsLinked( Weapon weapon ) => weapon.GetComponent<LinkedLauncher>( true ) is not null;

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || GetComponent<Weapon>( true ) is not { } launcher ) return;
		var inventory = Rifle.IsValid() ? Rifle.Inventory : null;
		if ( launcher.Inventory is not null && launcher.Inventory == inventory ) return;

		// The player has dropped only the launcher, so the rifle is dropped too, with the launcher on it.
		if ( launcher.Inventory is null && inventory.IsValid() )
		{
			Rifle.LauncherRounds = launcher.Clip1;
			launcher.GameObject.Destroy();
			inventory.Drop( Rifle );
			return;
		}
		// The rifle has left the inventory that the launcher is in, so the launcher goes too.
		if ( Rifle is not null ) Rifle.UnlinkLauncher( launcher );
		else if ( launcher.Inventory is { } held ) held.Remove( launcher );
		else launcher.GameObject.Destroy();
	}
}
