using System;
using System.Runtime.InteropServices;

namespace Source1;

// Draws the map's detail sprites, such as grass.
partial class MapLoader
{
	/// <summary>Side of the square cells of the map whose sprites are drawn together, in inches.</summary>
	const float DetailCellSize = 1024;

	/// <summary>What detail_sprite.shader takes for each corner of a sprite's card.</summary>
	[StructLayout( LayoutKind.Sequential )]
	struct DetailSpriteVertex
	{
		[VertexLayout.Position]
		public Vector3 Position;
		/// <summary>The way up from the foot of the card to this corner. The shader sways it, and shrinks it close to the camera.</summary>
		[VertexLayout.Normal]
		public Vector3 Rise;
		/// <summary>
		/// The direction of the card's right, along which the shader bends the card. W is how far along it this corner is from the card's
		/// origin, in inches.
		/// </summary>
		[VertexLayout.Tangent]
		public Vector4 Right;
		/// <summary>The baked light on the sprite.</summary>
		[VertexLayout.Color]
		public Color32 Light;
		[VertexLayout.TexCoord]
		public Vector2 Uv;
	}

	/// <summary>Builds the detail sprites of the world or of its 3D skybox, as one mesh for each cell of the map.</summary>
	void BuildDetailSprites( BspFile bsp, GameObject parent, bool skybox = false )
	{
		if ( bsp.DetailSprites.Length == 0 || LoadDetailMaterial( bsp ) is not { } material )
			return;
		var eye = bsp.SkyCamera?.Vector( "origin" ) ?? default;
		var cells = new Dictionary<(int X, int Y), List<DetailSpriteVertex>>();
		foreach ( var sprite in bsp.DetailSprites )
		{
			if ( !bsp.IsSkyboxSprite( sprite, skybox ) )
				continue;
			// Sprites of the skybox face its camera, which hardly moves
			var angles = skybox && sprite.FacesCamera
				? new Angles( 0, MathF.Atan2( sprite.Origin.y - eye.y, sprite.Origin.x - eye.x ).RadianToDegree(), 0 )
				: sprite.Angles;
			var key = ((int)MathF.Floor( sprite.Origin.x / DetailCellSize ), (int)MathF.Floor( sprite.Origin.y / DetailCellSize ));
			if ( !cells.TryGetValue( key, out var vertices ) )
				cells.Add( key, vertices = [] );
			AddDetailCard( vertices, sprite, Rotation.From( angles ) );
		}

		foreach ( var (key, vertices) in cells )
			BuildDetailCell( vertices, material, $"{(skybox ? "skybox_" : "")}detail_{key.X}_{key.Y}.vmdl", parent, skybox );
	}

	/// <summary>Adds the four corners of a sprite's card, counterclockwise from the upper left one.</summary>
	static void AddDetailCard( List<DetailSpriteVertex> vertices, BspDetailSprite sprite, Rotation rotation )
	{
		var light = sprite.Light.ToColor32( srgb: true );
		Add( sprite.UpperLeft.x, sprite.UpperLeft.y, sprite.UpperLeftUv.x, sprite.UpperLeftUv.y );
		Add( sprite.UpperLeft.x, sprite.LowerRight.y, sprite.UpperLeftUv.x, sprite.LowerRightUv.y );
		Add( sprite.LowerRight.x, sprite.LowerRight.y, sprite.LowerRightUv.x, sprite.LowerRightUv.y );
		Add( sprite.LowerRight.x, sprite.UpperLeft.y, sprite.LowerRightUv.x, sprite.UpperLeftUv.y );

		void Add( float right, float up, float u, float v )
		{
			var rise = rotation.Up * up;
			vertices.Add( new()
			{
				Position = sprite.Origin + rotation.Right * right + rise,
				Rise = rise,
				Right = new Vector4( rotation.Right, right ),
				Light = light,
				Uv = new( u, v )
			} );
		}
	}

	/// <summary>Makes the mesh, model and object that draw the cards of one cell.</summary>
	void BuildDetailCell( List<DetailSpriteVertex> vertices, Material material, string name, GameObject parent, bool skybox )
	{
		var indices = new int[vertices.Count / 4 * 6];
		for ( int i = 0, v = 0; i < indices.Length; i += 6, v += 4 )
			(indices[i], indices[i + 1], indices[i + 2], indices[i + 3], indices[i + 4], indices[i + 5])
				= (v, v + 1, v + 2, v, v + 2, v + 3);
		var bounds = new BBox( vertices[0].Position, vertices[0].Position );
		foreach ( var vertex in vertices )
			bounds = bounds.AddPoint( vertex.Position );
		// Room to sway
		bounds = new BBox( bounds.Mins - 4, bounds.Maxs + 4 );
		var mesh = new Mesh( material ) { Bounds = bounds };
		mesh.CreateVertexBuffer( vertices.Count, vertices.ToArray() );
		mesh.CreateIndexBuffer( indices.Length, indices );
		var model = CreateWorldModel( new ModelBuilder().AddMesh( mesh ).WithViewBounds( bounds ), name );
		var go = new GameObject( true, "detail sprites" )
		{
			Parent = parent,
			IsStatic = true
		};
		if ( !skybox ) go.Tags.Add( "world" );
		var renderer = go.AddComponent<ModelRenderer>( false );
		renderer.Model = model;
		renderer.RenderType = ModelRenderer.ShadowRenderType.Off;
		renderer.Enabled = true;
	}

	/// <summary>
	/// The one material that the map's detail sprites share, which its worldspawn names. Null if the map or the game doesn't have it.
	/// </summary>
	Material LoadDetailMaterial( BspFile bsp )
	{
		var name = bsp.Entities.FirstOrDefault( entity => entity.Get( "classname" ) == "worldspawn" )?.Get( "detailmaterial" );
		if ( string.IsNullOrWhiteSpace( name ) )
			return null;
		var path = VmtFile.NormalizePath( name, ".vmt" );
		if ( Host.GetContentPath( path, ContentRoot ) is null )
			return null;
		var source = VmtFile.Load( path, file => Host.OpenContentFile( file, ContentRoot ) );
		var parameters = new VmtParameters( VmtFile.SelectParameters( source ), path );
		var texture = parameters.String( "$basetexture" ) is { Length: > 0 } map
			&& Host.GetContentPath( VmtFile.NormalizePath( map, ".vtf" ), ContentRoot ) is { } resource
			? Texture.Load( $"{resource}.vtex", false )
			: null;
		if ( !texture.IsValid() )
			return null;
		var material = Material.Create( $"{ResourcePrefix}/{path}_detail.vmat",
			"shaders/source1/mcv/detail_sprite.shader", anonymous: false );
		material.Set( "g_tColor", texture );
		material.Set( "AlphaReference", parameters.Float( "$alphatestreference", 0.5f ) );
		return material;
	}
}
