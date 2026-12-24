namespace Source1;

/// <summary>A picture that a game ships as an SVG, such as Panorama's weapon icons, as a texture.</summary>
internal sealed class VectorIconLoader( string file ) : ResourceLoader<SourceGameMount>
{
	const int Size = 256;

	protected override object Load() => Draw( Host, file, Path );

	/// <summary>Draws it on a square, or else as wide as it is for its height. Mirrored, its left is on the right.</summary>
	internal static Texture Draw( SourceGameMount mount, string file, string name, bool square = true, bool mirrored = false )
	{
		var svg = System.Text.Encoding.UTF8.GetString( mount.GetFileBytes( file ) );
		// Some are saved with their drawing program's own tags left in but not declared, which nothing can read.
		foreach ( var prefix in new[] { "sodipodi", "inkscape" }.Where( prefix => svg.Contains( $"{prefix}:" ) && !svg.Contains( $"xmlns:{prefix}=" ) ).ToArray() )
			svg = svg.Replace( "<svg ", $"<svg xmlns:{prefix}=\"urn:{prefix}\" " );
		var width = Size;
		if ( !square && System.Text.RegularExpressions.Regex.Match( svg, @"viewBox=""\s*\S+\s+\S+\s+([\d.]+)\s+([\d.]+)" ) is { Success: true } box && box.Groups[2].Value.ToFloat() is > 0 and var height )
			width = System.Math.Clamp( (Size * box.Groups[1].Value.ToFloat() / height).CeilToInt(), 1, Size * 8 );
		using var bitmap = Bitmap.CreateFromSvgString( svg, width, Size ) ?? throw new InvalidDataException( $"{file} isn't a picture that can be drawn." );
		var pixels = bitmap.GetPixels32();
		if ( mirrored )
			for ( var row = 0; row < bitmap.Height; row++ ) System.Array.Reverse( pixels, row * bitmap.Width, bitmap.Width );
		var rgba = pixels.SelectMany( pixel => new[] { pixel.r, pixel.g, pixel.b, pixel.a } ).ToArray();
		return Texture.Create( bitmap.Width, bitmap.Height ).WithName( name ).WithData( rgba ).WithMips().Finish();
	}
}

/// <summary>
/// Such a picture on a flat card that faces the camera of the spawn menu's thumbnails, for a weapon whose own model shows nothing there.
/// </summary>
internal sealed class IconCardLoader( string file ) : ResourceLoader<SourceGameMount>
{
	const float Half = 6;

	protected override object Load()
	{
		var material = Material.Create( $"{Path}.vmat", "shaders/source1/unlitgeneric.shader", anonymous: false );
		material.SetFeature( "F_ALPHA_TEST", 1 );
		material.SetFeature( "F_RENDER_BACKFACES", 1 );
		material.Set( "g_tColor", VectorIconLoader.Draw( Host, file, $"{Path}.vtex" ) );

		// Where the engine looks at a prefab from when it has no camera of its own.
		var view = Rotation.From( 20, 225, 0 );
		SimpleVertex Corner( float right, float up ) => new( view.Right * (right * Half) + view.Up * (up * Half), view.Backward, view.Right, new Vector2( (1 + right) / 2, (1 - up) / 2 ) );
		SimpleVertex[] vertices = [Corner( -1, 1 ), Corner( -1, -1 ), Corner( 1, -1 ), Corner( 1, 1 )];
		int[] indices = [0, 1, 2, 2, 3, 0];
		var bounds = BBox.FromPoints( vertices.Select( vertex => vertex.position ) );
		var mesh = new Mesh( material ) { Bounds = bounds };
		mesh.CreateVertexBuffer<SimpleVertex>( vertices.Length, vertices );
		mesh.CreateIndexBuffer( indices.Length, indices );
		return Model.Builder.WithName( Path ).AddMesh( mesh ).WithViewBounds( bounds ).Create();
	}
}
