using System;
using System.Buffers.Binary;

namespace Source1;

partial class MapLoader
{
	/// <summary>The sky of <see cref="SourceGameMount.SkyPanorama"/>, or null for a map without one.</summary>
	private Material CreatePanoramaSky( BspFile bsp )
	{
		if ( Host.SkyPanorama( bsp, ContentRoot ) is not { } path ) return null;
		var panorama = ReadSkyFace( path, LoadSkyFace( path ) );
		var size = panorama.Header.Width / 4;
		var pixels = new byte[checked(size * size * 6 * 8)];
		var picture = Host.GetSourceTexture( panorama.Path, ContentRoot ).ReadFrame( panorama.Frame );
		WritePanoramaFaces( pixels, size, ReadSkyPixels( picture, panorama.Frame, panorama.CompressedHdr, panorama.Tint ), panorama );

		var name = $"source1/{Host.Ident}/{System.IO.Path.ChangeExtension( FullPath, ".sky" )}";
		var texture = Texture.CreateCube( size, size, ImageFormat.RGBA16161616F ).WithName( name ).WithData( pixels ).Finish();
		if ( texture is null || !texture.IsValid || texture.IsError )
			throw new InvalidOperationException( $"{FullPath}: could not create sky texture." );
		var material = Material.Create( $"{name}.vmat", "shaders/sky.shader", false ) ?? throw new InvalidOperationException( $"{FullPath}: could not create sky material." );
		material.Set( "g_tSkyTexture", texture );
		material.Set( "SkyTexture", texture );
		return material;
	}

	// The picture is four times as wide as high if it stops at the horizon, and twice if it goes on to straight down. The
	// compass runs backwards across it, with +Y at the left edge. A sky that stops at the horizon goes on down in its last row.
	private static void WritePanoramaFaces( Span<byte> output, int size, Vector3[] pixels, SkyFace panorama )
	{
		var width = panorama.Header.Width;
		var height = panorama.Header.Height;
		for ( var i = 0; i < size * size * 6; i++ )
		{
			var s = (i % size + 0.5f) / size * 2 - 1;
			var t = (i / size % size + 0.5f) / size * 2 - 1;
			var view = (i / (size * size)) switch
			{
				0 => new Vector3( 1, -t, -s ),
				1 => new Vector3( -1, -t, s ),
				2 => new Vector3( s, 1, t ),
				3 => new Vector3( s, -1, -t ),
				4 => new Vector3( s, -t, 1 ),
				_ => new Vector3( -s, -t, -1 )
			};
			var across = 0.25f - MathF.Atan2( view.y, view.x ) / MathF.Tau;
			var down = 0.25f - MathF.Atan2( view.z, MathF.Sqrt( view.x * view.x + view.y * view.y ) ) / MathF.Tau;
			WriteSkyTexel( output.Slice( i * 8, 8 ), SampleSky( pixels, width, height, across * width - 0.5f, down * width - 0.5f, clampS: false, clampT: true ) );
		}
	}

	private static Vector3 SampleSky( Vector3[] pixels, int width, int height, float x, float y, bool clampS, bool clampT )
	{
		var ix = (int)MathF.Floor( x );
		var iy = (int)MathF.Floor( y );
		var x0 = SkyPixelIndex( ix, width, clampS );
		var x1 = SkyPixelIndex( ix + 1, width, clampS );
		var y0 = SkyPixelIndex( iy, height, clampT ) * width;
		var y1 = SkyPixelIndex( iy + 1, height, clampT ) * width;
		return Vector3.Lerp( Vector3.Lerp( pixels[y0 + x0], pixels[y0 + x1], x - ix ), Vector3.Lerp( pixels[y1 + x0], pixels[y1 + x1], x - ix ), y - iy );
	}

	private static void WriteSkyTexel( Span<byte> texel, Vector3 color )
	{
		BinaryPrimitives.WriteHalfLittleEndian( texel, (Half)color.x );
		BinaryPrimitives.WriteHalfLittleEndian( texel[2..], (Half)color.y );
		BinaryPrimitives.WriteHalfLittleEndian( texel[4..], (Half)color.z );
		BinaryPrimitives.WriteHalfLittleEndian( texel[6..], (Half)1 );
	}
}
