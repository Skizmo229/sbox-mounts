using System;

namespace Source1;

// Copies of a texture with changed pixels.
internal sealed partial class SourceTexture
{
	/// <summary>Makes a texture with mips from the first frame of this one, pixel by pixel.</summary>
	internal Texture CreateConverted( string name, Func<Vector4, Color32> convert )
	{
		var vtf = ReadFrame( 0 );
		var pixels = vtf.ReadRgbaPixels( 0, (0, 0, vtf.Header.Width, vtf.Header.Height) );
		var rgba = new byte[pixels.Length * 4];
		for ( var i = 0; i < pixels.Length; i++ )
		{
			var pixel = convert( pixels[i] );
			rgba[i * 4] = pixel.r;
			rgba[i * 4 + 1] = pixel.g;
			rgba[i * 4 + 2] = pixel.b;
			rgba[i * 4 + 3] = pixel.a;
		}
		return Texture.Create( vtf.Header.Width, vtf.Header.Height ).WithName( name ).WithData( rgba ).WithMips().Finish();
	}
}
