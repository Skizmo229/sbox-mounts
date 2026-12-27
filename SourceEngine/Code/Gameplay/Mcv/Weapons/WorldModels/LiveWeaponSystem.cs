namespace Source1.Mcv;

/// <summary>
/// Adds <see cref="LiveWeapon"/> to weapon models that players spawn. Each game mode announces its spawns in its own way, so this looks for
/// props with the "removable" tag, which marks what players may remove and which props of maps don't have.
/// </summary>
public sealed class LiveWeaponSystem : GameObjectSystem<LiveWeaponSystem>
{
	TimeUntil _nextScan;

	public LiveWeaponSystem( Scene scene ) : base( scene ) => Listen( Stage.StartFixedUpdate, 0, AddToProps, nameof( LiveWeaponSystem ) );

	void AddToProps()
	{
		if ( !_nextScan || !Networking.IsHost || MilitaryConflictVietnam.Mounted is null ) return;
		_nextScan = 0.25f;
		foreach ( var prop in Scene.GetAll<Prop>().ToArray() )
		{
			if ( !prop.Tags.Has( "removable" ) || MountContent.Of( prop.Model ) != McvMount.Ident ) continue;
			if ( prop.GetComponent<LiveWeapon>( true ).IsValid() ) continue;
			if ( prop.GetComponent<ModelRenderer>() is not { } look || WeaponModelLookup.FindPrefab( look ) is null ) continue;
			var setting = prop.AddComponent<LiveWeapon>();
			if ( prop.Network.Active ) prop.Network.Refresh( setting );
		}
	}
}
