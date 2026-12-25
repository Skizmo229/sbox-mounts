namespace Source1.Mcv;

// The sky that a map shares with its 3D skybox.
partial class LiveSky
{
	/// <summary>The tag of everything in a map's 3D skybox.</summary>
	const string SkyboxTag = "source1_skybox3d";

	/// <summary>All live skies that are on.</summary>
	static readonly List<LiveSky> all = [];

	/// <summary>When this sky was last updated.</summary>
	float updated;

	protected override void OnEnabled() => all.Add( this );
	protected override void OnDisabled() => all.Remove( this );

	/// <summary>
	/// The map's own sky, if this one is in its 3D skybox, and null otherwise. Players see the skybox's, but only the map's knows where they
	/// look. So that one draws the clouds in their view, and this one shows them. If both drew clouds, they would cost several times as much.
	/// </summary>
	LiveSky FindMapSky()
	{
		if ( !Tags.Has( SkyboxTag ) ) return null;
		LiveSky found = null;
		foreach ( var sky in all )
		{
			if ( sky.failed || sky.Tags.Has( SkyboxTag ) || sky.Sky != Sky ) continue;
			if ( sky.MountIdent != MountIdent || sky.ContentRoot != ContentRoot ) continue;
			// The editor also has the map as it was before it is played, which stands still meanwhile
			if ( found is null || sky.updated > found.updated ) found = sky;
		}
		return found;
	}
}
