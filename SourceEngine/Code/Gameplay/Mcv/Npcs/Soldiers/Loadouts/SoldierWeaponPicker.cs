namespace Source1.Mcv;

/// <summary>
/// Picks the main weapon of a soldier who spawns while the server's settings ask for other loadouts than the default ones. Otherwise
/// <see cref="SpawnChoice"/> picks from the prefab's weapons, which are those of the default loadout. This component comes before that one
/// on the prefab, and leaves it the picked weapon as the only choice.
/// </summary>
[Title( "MCV Soldier Weapon Picker" )]
[Category( "Military Conflict: Vietnam" )]
public sealed partial class SoldierWeaponPicker : Component, Component.INetworkSpawn
{
	bool _hasPicked;

	void INetworkSpawn.OnNetworkSpawn( Connection owner )
	{
		if ( Networking.IsHost ) PickPrimary();
	}

	protected override void OnStart()
	{
		if ( Networking.IsHost && !_hasPicked ) PickPrimary();
	}

	void PickPrimary()
	{
		_hasPicked = true;
		if ( GetComponent<Soldier>() is not { } soldier || Army.Find( soldier.Side ) is not { } army
			|| soldier.Renderer?.GetComponent<MountedModel>( true )?.SourceMount is not MilitaryConflictVietnam mount
			|| mount.GetLoadouts( army ) is not { } loadouts || loadouts == mount.GetDefaultLoadouts( army ) ) return;
		if ( loadouts.PickPrimary( army.LoadoutSection, soldier.Role, mount.SoldierPrimaries ) is { } gun
			&& GameObject.GetPrefab( Loadouts.GetPrefabPath( mount.Ident, gun ) ) is { } prefab )
			soldier.WeaponChoices = [prefab];
	}
}
