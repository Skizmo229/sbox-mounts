using System;

namespace Source1.Mcv;

/// <summary>
/// Keeps what a soldier wears and holds out of sight until their body can be seen as well. A body's model holds every choice of clothes and
/// gear, some 600,000 vertices, and the engine draws nothing of it before all of it is ready: one to four seconds for the first with a face,
/// and again once nobody has had that face for a while. A hat and a gun are there at once, and would hang in the air.
/// </summary>
internal sealed class SoldierEntrance
{
	readonly List<ModelRenderer> _hidden = [];
	readonly SoldierReadiness _readiness = new();
	Model _model;
	bool _drawn, _done;

	/// <param name="root">The soldier, with all that hangs on them.</param>
	internal void Update( GameObject root, SkinnedModelRenderer body )
	{
		if ( Application.IsDedicatedServer || body?.Model is not { IsError: false } model ) return;
		if ( _model != model )
		{
			(_model, _drawn, _done) = (model, false, false);
			_readiness.Reset();
		}
		if ( _done ) return;
		if ( !_drawn ) _drawn = _readiness.Check( body, root.GetComponentsInChildren<SkinnedModelRenderer>().Where( worn => worn.BoneMergeTarget == body && IsClothing( worn.Model ) ) );
		// It's out of sight as well while its animations load.
		if ( _drawn && body.SceneObject is { RenderingEnabled: true } )
		{
			_done = true;
			Reveal();
			return;
		}
		foreach ( var renderer in root.GetComponentsInChildren<ModelRenderer>() )
			if ( renderer != body && renderer.SceneObject is { } item && item.IsValid() && item.RenderingEnabled )
			{
				item.RenderingEnabled = false;
				_hidden.Add( renderer );
			}
	}

	static bool IsClothing( Model model ) => model?.ResourcePath?.Contains( "/models/player/", StringComparison.OrdinalIgnoreCase ) == true;

	/// <summary>Shows all of it, wherever it has gone since: a gun that was dropped, or a hat on a corpse.</summary>
	internal void Reveal()
	{
		foreach ( var renderer in _hidden )
			if ( renderer.IsValid() && renderer.SceneObject is { } item && item.IsValid() ) item.RenderingEnabled = true;
		_hidden.Clear();
	}
}

/// <summary>
/// Tells when a soldier can be seen with all that they wear. The engine only gets a model ready once it's to be drawn, so that a hat which
/// waits, hidden, for the body would come to a bare head up to a second later.
/// </summary>
internal sealed class SoldierReadiness
{
	readonly HashSet<Model> _drawn = [];

	internal bool Check( SkinnedModelRenderer body, IEnumerable<SkinnedModelRenderer> worn )
	{
		var isReady = true;
		foreach ( var part in worn.Prepend( body ) )
		{
			if ( !part.IsValid() || part.Model is not { IsError: false } model || _drawn.Contains( model ) ) continue;
			if ( BodyProbe.IsDrawn( model ) ) _drawn.Add( model );
			else isReady = false;
		}
		return isReady;
	}

	internal void Reset() => _drawn.Clear();
}

/// <summary>
/// Finds out whether the engine draws a model yet, which it doesn't tell: takes tiny pictures of it, in a world of its own, until it's in one.
/// All who wait for the same model share these.
/// </summary>
internal sealed class BodyProbe
{
	const int Size = 16;
	/// <summary>How often it looks, how long it goes on, and how long after anyone last asked.</summary>
	const float Interval = 0.05f, Limit = 15, Unasked = 1;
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
		// Hair reaches down to a bone at the feet, with nothing in between.
		var space = model.Bounds;
		space.Mins.z = MathF.Max( space.Mins.z, space.Maxs.z - 2 * MathF.Max( space.Size.x, space.Size.y ) );
		var distance = space.Size.Length;
		_camera = new() { World = _world, Position = space.Center + Vector3.Forward * distance, Rotation = Rotation.FromYaw( 180 ), FieldOfView = 40, ZNear = 1, ZFar = distance * 2, BackgroundColor = Empty };
	}

	internal static bool IsDrawn( Model model )
	{
		foreach ( var (left, old) in _running.Where( entry => entry.Value._asked > Unasked ).ToArray() ) old.End( left );
		if ( !_running.TryGetValue( model, out var probe ) ) _running[model] = probe = new( model );
		probe._asked = 0;
		if ( !probe._next ) return false;
		probe._next = Interval;
		// Nobody stays without their gun for good, whatever keeps the picture empty.
		if ( !probe.Look() && probe._started < Limit ) return false;
		probe.End( model );
		return true;
	}

	bool Look()
	{
		Graphics.RenderToTexture( _camera, _picture );
		var empty = (Color32)Empty;
		return _picture.GetPixels().Count( pixel => Math.Abs( pixel.r - empty.r ) + Math.Abs( pixel.g - empty.g ) + Math.Abs( pixel.b - empty.b ) > 100 ) >= Size / 2;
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
