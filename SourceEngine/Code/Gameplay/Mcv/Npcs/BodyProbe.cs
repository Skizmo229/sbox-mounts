using System;

namespace Source1.Mcv;

/// <summary>
/// Finds out whether the engine can draw a model yet, which the engine doesn't tell. It takes tiny pictures of the model, in a scene world
/// of its own, until the model shows up in one. All who wait for the same model share one probe.
/// </summary>
internal sealed class BodyProbe
{
	/// <summary>The width and height of the pictures, in pixels.</summary>
	const int Size = 16;
	/// <summary>
	/// In seconds: the time between two pictures, how long to go on trying, and when to give up after nobody has asked anymore.
	/// </summary>
	const float Interval = 0.05f, Limit = 15, Unasked = 1;
	/// <summary>The background of the pictures. Pixels of another color are the model.</summary>
	static readonly Color Empty = Color.Green;
	static readonly Dictionary<Model, BodyProbe> _running = [];

	readonly SceneWorld _world = new();
	readonly SceneModel _body;
	readonly SceneCamera _camera;
	readonly Texture _picture = Texture.CreateRenderTarget().WithSize( Size, Size ).WithFormat( ImageFormat.RGBA8888 ).Create();
	readonly RealTimeSince _started = 0;
	RealTimeSince _asked = 0;
	RealTimeUntil _next = 0;

	BodyProbe( Model model )
	{
		_body = new( _world, model, Transform.Zero );
		_body.UpdateToBindPose();
		// Only the upper part of the model is in the picture. Hair reaches down to a bone at the feet, with nothing in between.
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
			BackgroundColor = Empty
		};
	}

	/// <summary>
	/// Whether the engine can draw a model. Has to be asked again and again until it is true, as each time takes at most one picture.
	/// </summary>
	internal static bool IsDrawn( Model model )
	{
		foreach ( var (left, old) in _running.Where( entry => entry.Value._asked > Unasked ).ToArray() ) old.End( left );
		if ( !_running.TryGetValue( model, out var probe ) ) _running[model] = probe = new( model );
		probe._asked = 0;
		if ( !probe._next ) return false;
		probe._next = Interval;
		// After a while the answer is yes even if the picture stays empty for some reason, so that nobody stays without their gun for good.
		if ( !probe.Look() && probe._started < Limit ) return false;
		probe.End( model );
		return true;
	}

	/// <summary>Takes a picture. True if enough of it isn't the background.</summary>
	bool Look()
	{
		Graphics.RenderToTexture( _camera, _picture );
		var empty = (Color32)Empty;
		return _picture.GetPixels().Count( pixel =>
			Math.Abs( pixel.r - empty.r ) + Math.Abs( pixel.g - empty.g ) + Math.Abs( pixel.b - empty.b ) > 100 ) >= Size / 2;
	}

	void End( Model model )
	{
		_running.Remove( model );
		_body.Delete();
		_camera.Dispose();
		_world.Delete();
		_picture.Dispose();
	}
}
