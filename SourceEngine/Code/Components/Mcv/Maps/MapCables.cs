using System;

namespace Source1;

/// <summary>
/// Draws all of a map's resting cables in a few batches, because drawing each by itself takes more time than anything else in a map. The
/// shader turns the strips to the viewer and swings them in the wind. A cable that is moved or breaks leaves its batch and draws itself.
/// </summary>
[Title( "Source Map Cables" ), Category( "Source Engine" )]
public sealed class MapCables : Component
{
	/// <summary>How far the wind can move a cable, in inches.</summary>
	const float MaxSway = 64;
	/// <summary>Rate per second at which the cables follow the map's wind, which changes every tenth of a second.</summary>
	const float WindResponseRate = 1.5f;

	/// <summary>A vertex of cables.shader. A strip has two at each point of its cable.</summary>
	struct CableVertex
	{
		[VertexLayout.Position]
		public Vector3 Position;
		[VertexLayout.Normal]
		public Vector3 Direction;
		/// <summary>XYZ: direction from start to end. W: largest sag in whole inches, plus a random fraction as swing phase.</summary>
		[VertexLayout.Tangent]
		public Vector4 ChordAndSag;
		[VertexLayout.TexCoord]
		public Vector2 Uv;
		/// <summary>X: offset from the center line. Y: sag below the straight line between the ends. In inches.</summary>
		[VertexLayout.TexCoord( 1 )]
		public Vector2 OffsetAndSag;
		[VertexLayout.Color]
		public Color32 Light;
	}

	sealed class Batch
	{
		internal readonly List<SourceMapCable> Cables = [];
		internal ModelRenderer Renderer;
	}

	readonly List<Batch> _batches = [];
	Vector3 _smoothedWind;
	bool _hasBatches;

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer ) return;
		if ( !_hasBatches ) CreateBatches();
		SourceMapWind wind = null;
		foreach ( var batch in _batches )
		{
			if ( batch.Cables.RemoveAll( cable => !cable.IsValid() || !cable.IsBatched ) > 0 ) RebuildBatch( batch );
			if ( batch.Cables.Count > 0 ) wind ??= batch.Cables[0].MapWind;
		}
		// Without an env_wind, the shader has gusts of its own for each cable
		if ( !wind.IsValid() ) return;
		_smoothedWind = _smoothedWind.LerpTo( wind.Velocity * SourceMapCable.WindForceScale, Math.Min( Time.Delta * WindResponseRate, 1 ) );
		foreach ( var batch in _batches )
			if ( batch.Renderer.IsValid() ) batch.Renderer.Attributes.Set( "CableWind", new Vector4( _smoothedWind, 1 ) );
	}

	protected override void OnDisabled()
	{
		foreach ( var batch in _batches )
		{
			if ( batch.Renderer.IsValid() ) batch.Renderer.GameObject.Destroy();
			foreach ( var cable in batch.Cables )
				if ( cable.IsValid() ) cable.LeaveBatch();
		}
		_batches.Clear();
		_hasBatches = false;
	}

	void CreateBatches()
	{
		_hasBatches = true;
		var cables = GetComponentsInChildren<SourceMapCable>().Where( cable => cable.CanBatch );
		foreach ( var alike in cables.GroupBy( cable => cable.BatchKey ) )
		{
			var batch = new Batch();
			batch.Cables.AddRange( alike );
			_batches.Add( batch );
			RebuildBatch( batch );
		}
	}

	void RebuildBatch( Batch batch )
	{
		if ( batch.Renderer.IsValid() ) batch.Renderer.GameObject.Destroy();
		batch.Renderer = null;
		if ( batch.Cables.Count == 0 ) return;

		var vertices = new List<CableVertex>();
		var indices = new List<int>();
		var bounds = new BBox( batch.Cables[0].WorldPosition, batch.Cables[0].WorldPosition );
		foreach ( var cable in batch.Cables ) AddStrip( cable, vertices, indices, ref bounds );
		bounds = bounds.Grow( MaxSway );

		var key = batch.Cables[0].BatchKey;
		var mesh = new Mesh( CreateMaterial( key ) ) { Bounds = bounds };
		mesh.CreateVertexBuffer( vertices.Count, vertices );
		mesh.CreateIndexBuffer( indices.Count, indices );
		var go = new GameObject( GameObject, false, "cables" ) { NetworkMode = NetworkMode.Never, WorldTransform = global::Transform.Zero };
		go.Flags |= GameObjectFlags.NotSaved;
		batch.Renderer = go.AddComponent<ModelRenderer>();
		batch.Renderer.Model = new ModelBuilder().AddMesh( mesh ).WithViewBounds( bounds ).Create();
		batch.Renderer.RenderType = key.CastsShadows ? ModelRenderer.ShadowRenderType.On : ModelRenderer.ShadowRenderType.Off;
		go.Enabled = true;
	}

	static void AddStrip( SourceMapCable cable, List<CableVertex> vertices, List<int> indices, ref BBox bounds )
	{
		var points = cable.JoinBatch();
		var span = points[^1] - points[0];
		var sags = ComputeSags( cable, points, span );
		var chordAndSag = new Vector4( span.Normal, (int)Math.Clamp( sags.Max(), 0, 4095 ) + Game.Random.Float( 0, 0.99f ) );
		var width = cable.HalfWidth;
		var length = 0f;
		var totalLength = 0f;
		for ( var i = 1; i < points.Count; i++ ) totalLength += points[i].Distance( points[i - 1] );
		for ( var i = 0; i < points.Count; i++ )
		{
			var point = points[i];
			if ( i > 0 ) length += point.Distance( points[i - 1] );
			var direction = (points[Math.Min( i + 1, points.Count - 1 )] - points[Math.Max( i - 1, 0 )]).Normal;
			if ( i > 0 )
			{
				var firstIndex = vertices.Count;
				indices.AddRange( [firstIndex - 2, firstIndex - 1, firstIndex, firstIndex, firstIndex - 1, firstIndex + 1] );
			}
			var light = cable.SampleLight( totalLength > 0 ? length / totalLength : 0 ).ToColor32();
			foreach ( var side in (int[])[-1, 1] )
				vertices.Add( new()
				{
					Position = point,
					Direction = direction,
					ChordAndSag = chordAndSag,
					Uv = new( side < 0 ? 0 : 1, length / cable.TextureLength ),
					OffsetAndSag = new( side * width, sags[i] ),
					Light = light
				} );
			bounds = bounds.AddPoint( point );
		}
	}

	/// <summary>How far each point hangs below the straight line between the ends, or 0 for a cable that can't sway.</summary>
	static float[] ComputeSags( SourceMapCable cable, List<Vector3> points, Vector3 span )
	{
		var levelSpan = span.WithZ( 0 );
		return points.Select( point => cable.CanSway && levelSpan.LengthSquared > 1
			? points[0].z + span.z * (point - points[0]).Dot( levelSpan ) / levelSpan.LengthSquared - point.z
			: 0 ).ToArray();
	}

	static Material CreateMaterial( SourceMapCable.CableBatchKey key )
	{
		var material = Material.FromShader( "shaders/source1/mcv/cables.shader" ).CreateCopy();
		material.Set( "g_tColor", key.Texture );
		if ( key.CutoutMaterial.IsValid() )
		{
			material.SetFeature( "F_CUTOUT", 1 );
			material.Set( "AlphaReference", key.AlphaReference );
		}
		return material;
	}
}
