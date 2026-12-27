namespace Source1.Mcv;

/// <summary>
/// Makes boxes of the props with a box's model that players spawn. It finds them by the "removable" tag, which marks what a player may
/// remove.
/// </summary>
public sealed class SupplyPropSystem : GameObjectSystem<SupplyPropSystem>
{
	TimeUntil _nextScan;

	// Runs just before LiveWeaponSystem, so that the box comes first among the prop's components. See SupplyBox.ActiveLiveWeapon.
	public SupplyPropSystem( Scene scene ) : base( scene ) =>
		Listen( Stage.StartFixedUpdate, -1, ConvertProps, nameof( SupplyPropSystem ) );

	void ConvertProps()
	{
		if ( !_nextScan || !Networking.IsHost || MilitaryConflictVietnam.Mounted is null ) return;
		_nextScan = 0.25f;
		foreach ( var prop in Scene.GetAll<Prop>().ToArray() )
		{
			if ( !prop.Tags.Has( "removable" ) || SupplyBox.IdentifyModel( prop.Model ) is not { } heals ) continue;
			if ( prop.GetComponent<SupplyBox>( true ).IsValid() ) continue;
			var box = SupplyBox.AddTo( prop.GameObject, heals, SupplyBox.Sources.Prop );
			if ( prop.Network.Active ) prop.Network.Refresh( box );
		}
	}
}
