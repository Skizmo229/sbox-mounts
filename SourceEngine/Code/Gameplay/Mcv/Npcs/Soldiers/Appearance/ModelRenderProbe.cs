using System;

namespace Source1.Mcv;

/// <summary>
/// Finds out whether the engine can draw a model yet, for which there is no API. It renders the model into a tiny texture, in a scene
/// world of its own, until something shows up. Everything that waits for the same model shares one probe.
/// </summary>
internal sealed class ModelRenderProbe
{
	/// <summary>Width and height in pixels.</summary>
	const int TextureSize = 16;
	/// <summary>Seconds between two renders.</summary>
	const float ProbeInterval = 0.05f;
	/// <summary>Seconds until the model counts as drawable even if nothing showed up, so that no gun stays hidden for good.</summary>
	const float Timeout = 15;
	/// <summary>Seconds without a question after which a probe is removed.</summary>
	const float AbandonTimeout = 1;
	static readonly Color BackgroundColor = Color.Green;
	static readonly Dictionary<Model, ModelRenderProbe> _probes = [];

	readonly SceneWorld _world = new();
	readonly SceneModel _sceneModel;
	readonly SceneCamera _camera;
	readonly Texture _texture =
		Texture.CreateRenderTarget().WithSize( TextureSize, TextureSize ).WithFormat( ImageFormat.RGBA8888 ).Create();
	readonly RealTimeSince _sinceStart = 0;
	RealTimeSince _sinceQuery = 0;
	RealTimeUntil _nextProbe = 0;

	ModelRenderProbe( Model model )
	{
		_sceneModel = new( _world, model, Transform.Zero );
		_sceneModel.UpdateToBindPose();
		// Only looks at the upper part. The bounds of hair reach down to a bone at the feet, with nothing in between.
		var space = model.Bounds;
		space.Mins.z = MathF.Max( space.Mins.z, space.Maxs.z - 2 * MathF.Max( space.Size.x, space.Size.y ) );
		var distance = space.Size.Length;
		_camera = new()
		{
			World = _world,
			Position = space.Center + Vector3.Forward * distance,
			Rotation = Rotation.FromYaw( 180 ),
			FieldOfView = 40,
			ZNear = 1,
			ZFar = distance * 2,
			BackgroundColor = BackgroundColor
		};
	}

	/// <summary>Whether the engine can draw a model. Ask every frame until it is true: each call renders at most once.</summary>
	internal static bool CanDraw( Model model )
	{
		foreach ( var (abandonedModel, abandonedProbe) in _probes.Where( entry => entry.Value._sinceQuery > AbandonTimeout ).ToArray() )
			abandonedProbe.Dispose( abandonedModel );
		if ( !_probes.TryGetValue( model, out var probe ) ) _probes[model] = probe = new( model );
		probe._sinceQuery = 0;
		if ( !probe._nextProbe ) return false;
		probe._nextProbe = ProbeInterval;
		if ( !probe.IsVisibleInTestRender() && probe._sinceStart < Timeout ) return false;
		probe.Dispose( model );
		return true;
	}

	bool IsVisibleInTestRender()
	{
		Graphics.RenderToTexture( _camera, _texture );
		var background = (Color32)BackgroundColor;
		return _texture.GetPixels().Count( pixel =>
			Math.Abs( pixel.r - background.r ) + Math.Abs( pixel.g - background.g ) + Math.Abs( pixel.b - background.b ) > 100 )
			>= TextureSize / 2;
	}

	void Dispose( Model model )
	{
		_probes.Remove( model );
		_sceneModel.Delete();
		_camera.Dispose();
		_world.Delete();
		_texture.Dispose();
	}
}
