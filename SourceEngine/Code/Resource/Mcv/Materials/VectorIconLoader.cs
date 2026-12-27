using Source1.Mcv;

namespace Source1;

/// <summary>Makes a texture from an SVG file, such as the weapon icons of CS:GO's branch.</summary>
internal sealed class VectorIconLoader( string file ) : ResourceLoader<SourceGameMount>
{
	/// <summary>Height of the textures in pixels, and the width of square ones.</summary>
	const int TextureSize = 256;

	protected override object Load() => Rasterize( Host, file, Path );

	/// <param name="file">Path in the game's content.</param>
	/// <param name="square">Otherwise the texture gets the picture's own proportions.</param>
	internal static Texture Rasterize( SourceGameMount mount, string file, string name, bool square = true, bool mirrored = false )
	{
		var svg = System.Text.Encoding.UTF8.GetString( mount.GetFileBytes( file ) );
		// Some files don't declare the prefixes of the program they were drawn with, so nothing can read them as they are
		var undeclared = new[] { "sodipodi", "inkscape" }
			.Where( prefix => svg.Contains( $"{prefix}:" ) && !svg.Contains( $"xmlns:{prefix}=" ) ).ToArray();
		foreach ( var prefix in undeclared )
			svg = svg.Replace( "<svg ", $"<svg xmlns:{prefix}=\"urn:{prefix}\" " );
		var width = square ? TextureSize : ComputeWidth( svg );
		using var bitmap = Bitmap.CreateFromSvgString( svg, width, TextureSize )
			?? throw new InvalidDataException( $"{file} isn't a picture that can be drawn." );
		var pixels = bitmap.GetPixels32();
		if ( mirrored )
			for ( var row = 0; row < bitmap.Height; row++ ) System.Array.Reverse( pixels, row * bitmap.Width, bitmap.Width );
		var rgba = pixels.SelectMany( pixel => new[] { pixel.r, pixel.g, pixel.b, pixel.a } ).ToArray();
		return Texture.Create( bitmap.Width, bitmap.Height ).WithName( name ).WithData( rgba ).WithMips().Finish();
	}

	/// <summary>By the proportions in the picture's viewBox.</summary>
	static int ComputeWidth( string svg )
	{
		var box = System.Text.RegularExpressions.Regex.Match( svg, @"viewBox=""\s*\S+\s+\S+\s+([\d.]+)\s+([\d.]+)" );
		if ( !box.Success || box.Groups[2].Value.ToFloat() is not (> 0 and var height) ) return TextureSize;
		return System.Math.Clamp( (TextureSize * box.Groups[1].Value.ToFloat() / height).CeilToInt(), 1, TextureSize * 8 );
	}
}
