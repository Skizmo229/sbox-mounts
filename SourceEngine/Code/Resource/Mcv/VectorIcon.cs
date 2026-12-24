namespace Source1;

/// <summary>Makes a texture from a picture that a game ships as an SVG file, such as the weapon icons of CS:GO's branch.</summary>
internal sealed class VectorIconLoader( string file ) : ResourceLoader<SourceGameMount>
{
	/// <summary>Height of the texture in pixels, and its width if it is square.</summary>
	const int Size = 256;

	protected override object Load() => Draw( Host, file, Path );

	/// <summary>Draws an SVG file into a texture.</summary>
	/// <param name="mount">The mount that has the file.</param>
	/// <param name="file">The file's path in the game's content.</param>
	/// <param name="name">The texture's name.</param>
	/// <param name="square">Whether the texture is square. Otherwise it gets the picture's own proportions.</param>
	/// <param name="mirrored">Whether to swap the picture's left and right.</param>
	internal static Texture Draw( SourceGameMount mount, string file, string name, bool square = true, bool mirrored = false )
	{
		var svg = System.Text.Encoding.UTF8.GetString( mount.GetFileBytes( file ) );
		// Some files still have tags of the program they were drawn with, but don't declare them, so nothing can read those files as they
		// are.
		var undeclared = new[] { "sodipodi", "inkscape" }
			.Where( prefix => svg.Contains( $"{prefix}:" ) && !svg.Contains( $"xmlns:{prefix}=" ) ).ToArray();
		foreach ( var prefix in undeclared )
			svg = svg.Replace( "<svg ", $"<svg xmlns:{prefix}=\"urn:{prefix}\" " );
		var width = square ? Size : WidthOf( svg );
		using var bitmap = Bitmap.CreateFromSvgString( svg, width, Size )
			?? throw new InvalidDataException( $"{file} isn't a picture that can be drawn." );
		var pixels = bitmap.GetPixels32();
		if ( mirrored )
			for ( var row = 0; row < bitmap.Height; row++ ) System.Array.Reverse( pixels, row * bitmap.Width, bitmap.Width );
		var rgba = pixels.SelectMany( pixel => new[] { pixel.r, pixel.g, pixel.b, pixel.a } ).ToArray();
		return Texture.Create( bitmap.Width, bitmap.Height ).WithName( name ).WithData( rgba ).WithMips().Finish();
	}

	/// <summary>The width in pixels that a picture has at the height of <see cref="Size"/>, by the proportions in its viewBox.</summary>
	static int WidthOf( string svg )
	{
		var box = System.Text.RegularExpressions.Regex.Match( svg, @"viewBox=""\s*\S+\s+\S+\s+([\d.]+)\s+([\d.]+)" );
		if ( !box.Success || box.Groups[2].Value.ToFloat() is not (> 0 and var height) ) return Size;
		return System.Math.Clamp( (Size * box.Groups[1].Value.ToFloat() / height).CeilToInt(), 1, Size * 8 );
	}
}

/// <summary>
/// Makes a model of a flat card with an SVG picture on it, which faces the camera of the spawn menu's thumbnails. It stands in for a weapon
/// whose own model shows nothing there.
/// </summary>
internal sealed class IconCardLoader( string file ) : ResourceLoader<SourceGameMount>
{
	/// <summary>Half the width and height of the card, in inches.</summary>
	const float Half = 6;

	protected override object Load()
	{
		var material = Material.Create( $"{Path}.vmat", "shaders/source1/unlitgeneric.shader", anonymous: false );
		material.SetFeature( "F_ALPHA_TEST", 1 );
		material.SetFeature( "F_RENDER_BACKFACES", 1 );
		material.Set( "g_tColor", VectorIconLoader.Draw( Host, file, $"{Path}.vtex" ) );

		// The way that the engine's camera looks at a prefab that has no camera of its own
		var view = Rotation.From( 20, 225, 0 );
		SimpleVertex Corner( float right, float up ) => new(
			view.Right * (right * Half) + view.Up * (up * Half),
			view.Backward,
			view.Right,
			new Vector2( (1 + right) / 2, (1 - up) / 2 ) );
		SimpleVertex[] vertices = [Corner( -1, 1 ), Corner( -1, -1 ), Corner( 1, -1 ), Corner( 1, 1 )];
		int[] indices = [0, 1, 2, 2, 3, 0];
		var bounds = BBox.FromPoints( vertices.Select( vertex => vertex.position ) );
		var mesh = new Mesh( material ) { Bounds = bounds };
		mesh.CreateVertexBuffer<SimpleVertex>( vertices.Length, vertices );
		mesh.CreateIndexBuffer( indices.Length, indices );
		return Model.Builder.WithName( Path ).AddMesh( mesh ).WithViewBounds( bounds ).Create();
	}
}
