using System;

namespace Source1.Mcv;

/// <summary>
/// Adds <see cref="ClothesDye"/> to the models of zombies and soldiers whose clothes can be dyed, once a player spawns them. It finds them by
/// the "removable" tag, which marks what a player may remove.
/// </summary>
public sealed class ClothesDyeSystem : GameObjectSystem<ClothesDyeSystem>
{
	static readonly string[] PeopleFolders = ["/models/zombies/", "/models/player/"];

	TimeUntil _nextScan;

	public ClothesDyeSystem( Scene scene ) : base( scene ) => Listen( Stage.StartFixedUpdate, 0, AddToProps, nameof( ClothesDyeSystem ) );

	void AddToProps()
	{
		if ( !_nextScan || !Networking.IsHost || MilitaryConflictVietnam.Mounted is null ) return;
		_nextScan = 0.25f;
		foreach ( var prop in Scene.GetAll<Prop>().ToArray() )
		{
			if ( !prop.Tags.Has( "removable" ) || prop.Model is not { } model || MountContent.Of( model ) != McvMount.Ident ) continue;
			if ( !PeopleFolders.Any( folder => model.Name.Contains( folder, StringComparison.OrdinalIgnoreCase ) ) ) continue;
			if ( prop.GetComponent<ClothesDye>( true ).IsValid() || !ClothDye.CanDye( model, McvMount.Ident ) ) continue;
			var dye = prop.AddComponent<ClothesDye>();
			if ( prop.Network.Active ) prop.Network.Refresh( dye );
		}
	}
}
