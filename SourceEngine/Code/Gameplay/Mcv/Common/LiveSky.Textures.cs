using System;

namespace Source1.Mcv;

// Loads the game's textures for the live sky.
partial class LiveSky
{
	/// <summary>Loads one of the game's flat textures.</summary>
	/// <param name="host">The game's mount.</param>
	/// <param name="path">The texture's path, without an extension.</param>
	/// <param name="linear">Whether the texture holds numbers instead of colors, so it is read without sRGB conversion.</param>
	Texture Load( SourceGameMount host, string path, bool linear )
	{
		var source = host.GetSourceTexture( VmtFile.NormalizePath( path, ".vtf" ), ContentRoot );
		return linear ? source.GetLinearSprite() : source.GetFrame( 0 );
	}

	/// <summary>
	/// Loads one of the game's 3D noise textures with all its mips. The mount's shared texture loader leaves such textures out.
	/// </summary>
	Texture LoadVolume( SourceGameMount host, string path )
	{
		var vtf = host.GetSourceTexture( VmtFile.NormalizePath( path, ".vtf" ), ContentRoot ).ReadTexture( 0 );
		var (width, height, depth) = (vtf.Header.Width, vtf.Header.Height, vtf.ZSliceCount);
		var mips = vtf.MipmapCount;
		var size = 0;
		for ( var mip = 0; mip < mips; mip++ )
			size += SizeInMip( width, mip ) * SizeInMip( height, mip ) * SizeInMip( depth, mip ) * 4;
		var data = new byte[size];
		var at = 0;
		// The texture builders take the smallest mip first
		for ( var mip = mips - 1; mip >= 0; mip-- )
			for ( var z = 0; z < SizeInMip( depth, mip ); z++ )
			{
				var count = SizeInMip( width, mip ) * SizeInMip( height, mip ) * 4;
				CopyAsRgba( vtf.GetHiResPixelData( mip, 0, 0, z ), data.AsSpan( at, count ), vtf.Header.HiResFormat );
				at += count;
			}
		return Texture.CreateVolume( width, height, depth, ImageFormat.RGBA8888_LINEAR ).WithName( $"{path}.volume" )
			.WithMips( mips ).WithData( data ).WithStaticUsage().Finish()
			?? throw new InvalidDataException( $"{path}: could not create the volume texture." );
	}

	/// <summary>A texture's width, height or depth in one of its mips.</summary>
	static int SizeInMip( int size, int mip ) => Math.Max( 1, size >> mip );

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
