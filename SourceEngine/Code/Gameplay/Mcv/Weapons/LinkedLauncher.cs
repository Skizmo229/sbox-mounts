namespace Source1.Mcv;

/// <summary>
/// The launcher under a rifle's barrel, carried as an item of its own beside the rifle, as the game shows it: the rifle in one slot of the
/// weapon bar, its launcher in the grenades' slot. Both are the one weapon in the world, so the launcher comes and goes with the rifle,
/// and dropping either drops the rifle with the launcher on it.
/// </summary>
[Hide]
public sealed class LinkedLauncher : Component
{
	/// <summary>The rifle it's under.</summary>
	[Sync( SyncFlags.FromHost )] public Firearm Rifle { get; set; }

	internal static bool IsLinked( Weapon weapon ) => weapon.GetComponent<LinkedLauncher>( true ) is not null;

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || GetComponent<Weapon>( true ) is not { } launcher ) return;
		var inventory = Rifle.IsValid() ? Rifle.Inventory : null;
		if ( launcher.Inventory is not null && launcher.Inventory == inventory ) return;

		// Dropped by itself: the rifle goes, with it on.
		if ( launcher.Inventory is null && inventory.IsValid() )
		{
			Rifle.LauncherRounds = launcher.Clip1;
			launcher.GameObject.Destroy();
			inventory.Drop( Rifle );
			return;
		}
		if ( Rifle is not null ) Rifle.Unlink( launcher );
		else if ( launcher.Inventory is { } held ) held.Remove( launcher );
		else launcher.GameObject.Destroy();
	}
}
