namespace Source1;

/// <summary>
/// Hides an effect while the camera is farther away than the effect's "maximum draw distance", as Source does. Its particles go on
/// meanwhile, so that it doesn't start over when somebody comes near.
/// </summary>
[Title( "Source Particle Draw Distance" )]
[Category( "Source 1" )]
public sealed class SourceParticleDrawDistance : Component, Component.DontExecuteOnServer
{
	/// <summary>In inches, from the camera to the box around all of the effect's particles.</summary>
	[Property] public float Distance { get; set; }

	/// <summary>Whether the camera is too far away.</summary>
	internal bool IsHidden { get; private set; }

	/// <summary>What this has hidden, and has to show again.</summary>
	readonly List<RenderOptions> _hidden = [];
	/// <summary>
	/// Renderers of model particles that this has turned off. Hiding wouldn't be enough: s&amp;box still searches for the light of a model
	/// that is only hidden. When they are on again, only particles that are made from then on get a model.
	/// </summary>
	readonly List<ParticleModelRenderer> _turnedOff = [];

	protected override void OnPreRender()
	{
		if ( Scene.Camera is not { IsValid: true } camera ) return;
		var eye = camera.View.Position;
		var isHidden = GetBounds().ClosestPoint( eye ).DistanceSquared( eye ) > Distance * Distance;
		if ( isHidden == IsHidden ) return;
		IsHidden = isHidden;
		if ( isHidden ) Hide();
		else Show();
	}

	protected override void OnDisabled()
	{
		IsHidden = false;
		Show();
	}

	/// <summary>Around the particles themselves. The effect's own ParticleBounds leave hundreds of inches of room.</summary>
	BBox GetBounds()
	{
		var bounds = BBox.FromPositionAndSize( WorldPosition );
		foreach ( var effect in GetComponentsInChildren<ParticleEffect>() )
			foreach ( var particle in effect.Particles ) bounds = bounds.AddPoint( particle.Position );
		return bounds;
	}

	void Hide()
	{
		foreach ( var renderer in GetComponentsInChildren<Renderer>( true ).Where( renderer => renderer.RenderOptions.Game ) )
		{
			renderer.RenderOptions.Game = false;
			_hidden.Add( renderer.RenderOptions );
		}
		foreach ( var renderer in GetComponentsInChildren<ParticleModelRenderer>() )
		{
			renderer.Enabled = false;
			_turnedOff.Add( renderer );
		}
	}

	void Show()
	{
		foreach ( var options in _hidden ) options.Game = true;
		foreach ( var renderer in _turnedOff.Where( renderer => renderer.IsValid() ) ) renderer.Enabled = true;
		_hidden.Clear();
		_turnedOff.Clear();
	}
}
