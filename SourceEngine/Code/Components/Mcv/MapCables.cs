using System;

namespace Source1;

/// <summary>
/// Draws all of a map's hanging cables at once, as strips that the graphics card turns to the viewer and swings in the wind. When each
/// cable draws itself, the engine spends more time on them than on anything else in a map. A cable that something moves or breaks goes back
/// to drawing itself (<see cref="SourceMapCable.DrawAlone"/>).
/// </summary>
[Title( "Source Map Cables" ), Category( "Source Engine" )]
public sealed class MapCables : Component
{
	/// <summary>What cables.shader takes for each corner of a strip.</summary>
	struct CableVertex
	{
		/// <summary>The point on the middle of the cable, hanging still.</summary>
		[VertexLayout.Position]
		public Vector3 Position;
		/// <summary>The direction of the cable at this point.</summary>
		[VertexLayout.Normal]
		public Vector3 Along;
		/// <summary>
		/// The direction from the cable's start to its end. W holds two numbers: the whole part is how deep the cable hangs in inches, and
		/// the fraction is random, so that cables don't all swing in step.
		/// </summary>
		[VertexLayout.Tangent]
		public Vector4 Chord;
		[VertexLayout.TexCoord]
		public Vector2 Uv;
		/// <summary>
		/// How far this corner is to the side of the cable's middle, and how far below the line between the cable's ends, in inches.
		/// </summary>
		[VertexLayout.TexCoord( 1 )]
		public Vector2 Side;
		/// <summary>The light on the cable at this point.</summary>
		[VertexLayout.Color]
		public Color32 Light;
	}

	/// <summary>Cables that look alike, and the renderer that draws them.</summary>
	sealed class Batch
	{
		internal readonly List<SourceMapCable> Cables = [];
		internal ModelRenderer Renderer;
	}

	/// <summary>How far the wind can move a cable, in inches, which the renderers' bounds grow by.</summary>
	const float Swing = 64;
	/// <summary>
	/// The share of the difference to the map's wind that the cables' wind makes up in a second. The map's wind changes from one tenth of a
	/// second to the next, too fast for a cable.
	/// </summary>
	const float WindFollow = 1.5f;

	readonly List<Batch> _batches = [];
	/// <summary>The wind that pushes the cables, which follows the map's slowly.</summary>
	Vector3 _wind;
	bool _gathered;

	/// <summary>Takes over the drawing of every cable that only the wind moves.</summary>
	void Gather()
	{
		_gathered = true;
		foreach ( var alike in GetComponentsInChildren<SourceMapCable>().Where( cable => cable.CanBeStill ).GroupBy( cable => cable.Look ) )
		{
			var batch = new Batch();
			batch.Cables.AddRange( alike );
			_batches.Add( batch );
			Build( batch );
		}
	}

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer ) return;
		if ( !_gathered ) Gather();
		SourceMapWind wind = null;
		foreach ( var batch in _batches )
		{
			// Cables that broke or moved draw themselves again
			if ( batch.Cables.RemoveAll( cable => !cable.IsValid() || !cable.IsDrawnTogether ) > 0 ) Build( batch );
			if ( batch.Cables.Count > 0 ) wind ??= batch.Cables[0].MapWind;
		}
		if ( !wind.IsValid() ) return;
		_wind = _wind.LerpTo( wind.Velocity * SourceMapCable.WindPush, Math.Min( Time.Delta * WindFollow, 1 ) );
		foreach ( var batch in _batches )
			if ( batch.Renderer.IsValid() ) batch.Renderer.Attributes.Set( "CableWind", new Vector4( _wind, 1 ) );
	}

	protected override void OnDisabled()
	{
		foreach ( var batch in _batches )
		{
			if ( batch.Renderer.IsValid() ) batch.Renderer.GameObject.Destroy();
			foreach ( var cable in batch.Cables )
				if ( cable.IsValid() ) cable.DrawAlone();
		}
		_batches.Clear();
		_gathered = false;
	}

	/// <summary>Makes a batch's mesh and renderer anew, from the cables that are left in the batch.</summary>
	void Build( Batch batch )
	{
		if ( batch.Renderer.IsValid() ) batch.Renderer.GameObject.Destroy();
		batch.Renderer = null;
		if ( batch.Cables.Count == 0 ) return;

		var vertices = new List<CableVertex>();
		var indices = new List<int>();
		var bounds = new BBox( batch.Cables[0].WorldPosition, batch.Cables[0].WorldPosition );
		foreach ( var cable in batch.Cables ) AddStrip( cable, vertices, indices, ref bounds );
		bounds = bounds.Grow( Swing );

		var look = batch.Cables[0].Look;
		var mesh = new Mesh( CreateMaterial( look ) ) { Bounds = bounds };
		mesh.CreateVertexBuffer( vertices.Count, vertices );
		mesh.CreateIndexBuffer( indices.Count, indices );
		var go = new GameObject( GameObject, false, "cables" ) { NetworkMode = NetworkMode.Never, WorldTransform = global::Transform.Zero };
		go.Flags |= GameObjectFlags.NotSaved;
		batch.Renderer = go.AddComponent<ModelRenderer>();
		batch.Renderer.Model = new ModelBuilder().AddMesh( mesh ).WithViewBounds( bounds ).Create();
		batch.Renderer.RenderType = look.CastsShadows ? ModelRenderer.ShadowRenderType.On : ModelRenderer.ShadowRenderType.Off;
		go.Enabled = true;
	}

	/// <summary>Adds one cable to a batch's mesh, as a strip with two corners at each of the points the cable hangs by.</summary>
	static void AddStrip( SourceMapCable cable, List<CableVertex> vertices, List<int> indices, ref BBox bounds )
	{
		var points = cable.DrawTogether();
		var ends = points[^1] - points[0];
		var dips = Dips( cable, points, ends );
		var chord = new Vector4( ends.Normal, (int)Math.Clamp( dips.Max(), 0, 4095 ) + Game.Random.Float( 0, 0.99f ) );
		var width = cable.Width;
		var length = 0f;
		var whole = 0f;
		for ( var i = 1; i < points.Count; i++ ) whole += points[i].Distance( points[i - 1] );
		for ( var i = 0; i < points.Count; i++ )
		{
			var point = points[i];
			if ( i > 0 ) length += point.Distance( points[i - 1] );
			var along = (points[Math.Min( i + 1, points.Count - 1 )] - points[Math.Max( i - 1, 0 )]).Normal;
			if ( i > 0 )
			{
				var at = vertices.Count;
				indices.AddRange( [at - 2, at - 1, at, at, at - 1, at + 1] );
			}
			var light = cable.LightAt( whole > 0 ? length / whole : 0 ).ToColor32();
			foreach ( var side in (int[])[-1, 1] )
				vertices.Add( new()
				{
					Position = point,
					Along = along,
					Chord = chord,
					Uv = new( side < 0 ? 0 : 1, length / cable.TextureLength ),
					Side = new( side * width, dips[i] ),
					Light = light
				} );
			bounds = bounds.AddPoint( point );
		}
	}

	/// <summary>
	/// How far below the straight line between the cable's ends each of its points hangs, in inches. All 0 for a cable that the wind
	/// doesn't sway or that hangs straight down.
	/// </summary>
	static float[] Dips( SourceMapCable cable, List<Vector3> points, Vector3 ends )
	{
		var level = ends.WithZ( 0 );
		return points.Select( point => cable.Sways && level.LengthSquared > 1
			? points[0].z + ends.z * (point - points[0]).Dot( level ) / level.LengthSquared - point.z
			: 0 ).ToArray();
	}

	static Material CreateMaterial( SourceMapCable.Appearance look )
	{
		var material = Material.FromShader( "shaders/source1/mcv/cables.shader" ).CreateCopy();
		material.Set( "g_tColor", look.Texture );
		if ( look.Cutout.IsValid() )
		{
			material.SetFeature( "F_CUTOUT", 1 );
			material.Set( "AlphaReference", look.AlphaReference );
		}
		return material;
	}
}
