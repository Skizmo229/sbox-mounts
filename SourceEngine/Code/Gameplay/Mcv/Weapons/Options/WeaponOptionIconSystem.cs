namespace Source1.Mcv;

/// <summary>
/// Keeps the icons of carried weapons in line with their <see cref="WeaponOptions"/>. Weapons that are put away don't update by themselves.
/// </summary>
public sealed class WeaponOptionIconSystem : GameObjectSystem<WeaponOptionIconSystem>
{
	TimeUntil _nextUpdate;

	public WeaponOptionIconSystem( Scene scene ) : base( scene ) =>
		Listen( Stage.FinishUpdate, 0, UpdateIcons, nameof( WeaponOptionIconSystem ) );

	void UpdateIcons()
	{
		if ( Application.IsDedicatedServer || MilitaryConflictVietnam.Mounted is null ) return;
		if ( !_nextUpdate )
		{
			UpdateNewWeapons();
			return;
		}
		_nextUpdate = 0.25f;
		foreach ( var inventory in Scene.GetAll<BaseInventoryComponent>() )
			foreach ( var item in inventory.Items )
				item.GetComponent<WeaponOptions>( true )?.UpdateIcon();
	}

	/// <summary>
	/// Gives weapons that were just picked up an icon before the weapon bar draws them. This looks at the children of the inventory's
	/// object on every frame, which is cheap. <see cref="BaseInventoryComponent.Items"/> searches everything below it.
	/// </summary>
	void UpdateNewWeapons()
	{
		foreach ( var inventory in Scene.GetAll<BaseInventoryComponent>() )
			foreach ( var item in inventory.GameObject.Children )
				if ( item.GetComponent<Weapon>( true ) is { DisplayIcon: null } ) item.GetComponent<WeaponOptions>( true )?.UpdateIcon();
	}
}
