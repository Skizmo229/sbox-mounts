using System;

namespace Source1.Mcv;

/// <summary>Loads the game's textures for a <see cref="LiveSky"/>. Paths have no extension.</summary>
internal static class SkyTextures
{
	/// <param name="contentRoot">The content root whose files come first.</param>
	/// <param name="linear">Whether the texture holds numbers instead of colors, so that it is read without sRGB conversion.</param>
	internal static Texture Load( SourceGameMount host, string path, string contentRoot, bool linear )
	{
		var source = host.GetSourceTexture( VmtFile.NormalizePath( path, ".vtf" ), contentRoot );
		return linear ? source.GetLinearSprite() : source.GetFrame( 0 );
	}

	/// <summary>Loads a 3D noise texture with all its mips. The mount's shared texture loader leaves such textures out.</summary>
	internal static Texture LoadVolume( SourceGameMount host, string path, string contentRoot )
	{
		var vtf = host.GetSourceTexture( VmtFile.NormalizePath( path, ".vtf" ), contentRoot ).ReadTexture( 0 );
		var (width, height, depth) = (vtf.Header.Width, vtf.Header.Height, vtf.ZSliceCount);
		var mips = vtf.MipmapCount;
		var size = 0;
		for ( var mip = 0; mip < mips; mip++ )
			size += GetMipSize( width, mip ) * GetMipSize( height, mip ) * GetMipSize( depth, mip ) * 4;
		var data = new byte[size];
		var offset = 0;
		// The texture builders take the smallest mip first.
		for ( var mip = mips - 1; mip >= 0; mip-- )
			for ( var z = 0; z < GetMipSize( depth, mip ); z++ )
			{
				var count = GetMipSize( width, mip ) * GetMipSize( height, mip ) * 4;
				CopyAsRgba( vtf.GetHiResPixelData( mip, 0, 0, z ), data.AsSpan( offset, count ), vtf.Header.HiResFormat );
				offset += count;
			}
		return Texture.CreateVolume( width, height, depth, ImageFormat.RGBA8888_LINEAR ).WithName( $"{path}.volume" )
			.WithMips( mips ).WithData( data ).WithStaticUsage().Finish()
			?? throw new InvalidDataException( $"{path}: could not create the volume texture." );
	}

	static int GetMipSize( int size, int mip ) => Math.Max( 1, size >> mip );

	/// <summary>Copies pixels as red, green, blue and alpha bytes, whatever order or compression they are stored in.</summary>
	static void CopyAsRgba( ReadOnlySpan<byte> pixels, Span<byte> target, VtfFormat format )
	{
		switch ( format )
		{
			case VtfFormat.RGBA8888:
				pixels.CopyTo( target );
				break;
			case VtfFormat.BGRA8888:
				for ( var i = 0; i < target.Length; i += 4 )
				{
					target[i] = pixels[i + 2];
					target[i + 1] = pixels[i + 1];
					target[i + 2] = pixels[i];
					target[i + 3] = pixels[i + 3];
				}
				break;
			default:
				VtfFile.ConvertPixels( pixels, target, format );
				break;
		}
	}
}
