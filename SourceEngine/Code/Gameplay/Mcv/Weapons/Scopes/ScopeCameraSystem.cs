namespace Source1.Mcv;

/// <summary>
/// Gives the scopes' cameras the map's haze, but not its exposure and bloom, as the picture in the lens gets those with the rest of the
/// view. At the end of an update, the engine gathers exposure and bloom for cameras whose effects are on. When it draws, only such cameras
/// get haze. So the effects are turned on in between.
/// </summary>
sealed class ScopeCameraSystem : GameObjectSystem<ScopeCameraSystem>
{
	readonly HashSet<CameraComponent> _cameras = [];

	public ScopeCameraSystem( Scene scene ) : base( scene ) => Listen( Stage.PrepareRender, 0, EnableEffects, nameof( ScopeCameraSystem ) );

	internal void Add( CameraComponent camera ) => _cameras.Add( camera );

	void EnableEffects()
	{
		if ( _cameras.Count == 0 ) return;
		_cameras.RemoveWhere( camera => !camera.IsValid() );
		foreach ( var camera in _cameras ) camera.EnablePostProcessing = true;
	}
}
