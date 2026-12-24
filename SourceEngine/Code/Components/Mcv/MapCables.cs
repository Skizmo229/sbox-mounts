using System;

namespace Source1;

/// <summary>
/// Draws all of a map's hanging cables at once, as strips that the graphics card turns to the viewer and swings in the wind. When each drew
/// itself, the engine spent more time on them than on anything else in a map. One that something moves or breaks draws itself again.
/// </summary>
[Title( "Source Map Cables" ), Category( "Source Engine" )]
public sealed class MapCables : Component
{
	/// <summary>What the shader takes for each corner of a strip.</summary>
	struct CableVertex
	{
		[VertexLayout.Position]
		public Vector3 Position;
		[VertexLayout.Normal]
		public Vector3 Along;
		/// <summary>The way from the cable's one end to the other, and how deep it hangs in whole units plus a fraction of its own.</summary>
		[VertexLayout.Tangent]
		public Vector4 Chord;
		[VertexLayout.TexCoord]
		public Vector2 Uv;
		/// <summary>How far to the side of the middle, and how far below the line between the ends.</summary>
		[VertexLayout.TexCoord( 1 )]
		public Vector2 Side;
		[VertexLayout.Color]
		public Color32 Light;
	}

	/// <summary>Cables that look alike, and what draws them.</summary>
	sealed class Batch
	{
		internal readonly List<SourceMapCable> Cables = [];
		internal ModelRenderer Renderer;
	}

	/// <summary>How far the wind can take a cable, for the size of what is drawn.</summary>
	const float Swing = 64;
	/// <summary>The wind changes from one tenth of a second to the next, and a cable follows it this much slower.</summary>
	const float WindFollow = 1.5f;

	readonly List<Batch> _batches = [];
	Vector3 _wind;
	bool _gathered;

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

	void Build( Batch batch )
	{
		if ( batch.Renderer.IsValid() ) batch.Renderer.GameObject.Destroy();
		batch.Renderer = null;
		if ( batch.Cables.Count == 0 ) return;

		var vertices = new List<CableVertex>();
		var indices = new List<int>();
		var bounds = new BBox( batch.Cables[0].WorldPosition, batch.Cables[0].WorldPosition );
		foreach ( var cable in batch.Cables )
		{
			var points = cable.DrawTogether();
			var chord = points[^1] - points[0];
			var level = chord.WithZ( 0 );
			var dips = points.Select( point => cable.Sways && level.LengthSquared > 1 ? points[0].z + chord.z * (point - points[0]).Dot( level ) / level.LengthSquared - point.z : 0 ).ToArray();
			var way = new Vector4( chord.Normal, (int)Math.Clamp( dips.Max(), 0, 4095 ) + Game.Random.Float( 0, 0.99f ) );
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
					vertices.Add( new() { Position = point, Along = along, Chord = way, Uv = new( side < 0 ? 0 : 1, length / cable.TextureLength ), Side = new( side * width, dips[i] ), Light = light } );
				bounds = bounds.AddPoint( point );
			}
		}

		bounds = bounds.Grow( Swing );
		var look = batch.Cables[0].Look;
		var material = Material.FromShader( "shaders/source1/mcv/cables.shader" ).CreateCopy();
		material.Set( "g_tColor", look.Texture );
		if ( look.Cutout.IsValid() )
		{
			material.SetFeature( "F_CUTOUT", 1 );
			material.Set( "AlphaReference", look.AlphaReference );
		}
		var mesh = new Mesh( material ) { Bounds = bounds };
		mesh.CreateVertexBuffer( vertices.Count, vertices );
		mesh.CreateIndexBuffer( indices.Count, indices );
		var go = new GameObject( GameObject, false, "cables" ) { NetworkMode = NetworkMode.Never, WorldTransform = global::Transform.Zero };
		go.Flags |= GameObjectFlags.NotSaved;
		batch.Renderer = go.AddComponent<ModelRenderer>();
		batch.Renderer.Model = new ModelBuilder().AddMesh( mesh ).WithViewBounds( bounds ).Create();
		batch.Renderer.RenderType = look.CastsShadows ? ModelRenderer.ShadowRenderType.On : ModelRenderer.ShadowRenderType.Off;
		go.Enabled = true;
	}
}
