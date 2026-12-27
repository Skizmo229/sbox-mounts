namespace Source1.Mcv;

// A map and its 3D skybox each have a live sky. Players see the skybox's, but only the map's knows where they look. So the map's draws the
// clouds in their view, and the skybox's shows its material. If both drew clouds, they would cost several times as much.
partial class LiveSky
{
	/// <summary>On everything in a map's 3D skybox.</summary>
	const string SkyboxTag = "source1_skybox3d";

	static readonly List<LiveSky> _activeSkies = [];
	float _lastUpdateTime;

	protected override void OnEnabled() => _activeSkies.Add( this );
	protected override void OnDisabled() => _activeSkies.Remove( this );

	/// <summary>The map's own sky if this one is in its 3D skybox, or else null.</summary>
	LiveSky FindMapSky()
	{
		if ( !Tags.Has( SkyboxTag ) ) return null;
		LiveSky found = null;
		foreach ( var sky in _activeSkies )
		{
			if ( sky._hasFailed || sky.Tags.Has( SkyboxTag ) || sky.Settings != Settings ) continue;
			if ( sky.MountIdent != MountIdent || sky.ContentRoot != ContentRoot ) continue;
			// The editor also has the map as it was before it is played, which stands still meanwhile.
			if ( found is null || sky._lastUpdateTime > found._lastUpdateTime ) found = sky;
		}
		return found;
	}
}
