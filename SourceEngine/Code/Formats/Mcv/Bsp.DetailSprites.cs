using System;

namespace Source1;

/// <summary>A detail sprite of a map, such as a tuft of grass: a flat picture that stands on the ground.</summary>
/// <param name="UpperLeft">A corner in the sprite's own plane, in inches right of and above the origin. The same for LowerRight.</param>
/// <param name="FacesCamera">Whether the game turns the sprite to the camera. Here, only sprites of the 3D skybox do so, once.</param>
internal readonly record struct BspDetailSprite( Vector3 Origin,
	Vector2 UpperLeft, Vector2 LowerRight, Vector2 UpperLeftUv, Vector2 LowerRightUv,
	Color Light, int Leaf, bool FacesCamera );

// The detail sprites in the map's game lump.
internal partial class BspFile
{
	public BspDetailSprite[] DetailSprites { get; private set; } = [];

	static BspDetailSprite[] ReadDetailSprites( Stream stream, long fileStart,
		(int offset, int length, int version, int uncompressedSize) lump )
	{
		// "dprp", which marks the detail props among the game lumps
		const int detailProps = 0x64707270;
		if ( lump.length == 0 || lump.uncompressedSize != 0 )
			return [];
		var directory = ReadRaw( stream, fileStart, lump );
		ValidateRange( 0, 4, directory.Length, "Game lump count" );
		var count = BitConverter.ToInt32( directory, 0 );
		ValidateRange( 4, (long)count * 16, directory.Length, "Game lump directory" );
		// An entry of the directory: name (at byte 0), flags (4), version (6), offset in the file (8), length (12)
		for ( var entry = 4; entry < 4 + count * 16; entry += 16 )
		{
			if ( BitConverter.ToInt32( directory, entry ) != detailProps )
				continue;
			var length = BitConverter.ToInt32( directory, entry + 12 );
			if ( length == 0 )
				return [];
			if ( BitConverter.ToUInt16( directory, entry + 4 ) != 0 || BitConverter.ToUInt16( directory, entry + 6 ) != 4 )
			{
				Log.Trace( "BSP detail props are compressed or of an unsupported version; they were omitted." );
				return [];
			}
			var start = (long)BitConverter.ToInt32( directory, entry + 8 ) - lump.offset;
			ValidateRange( start, length, directory.Length, "Detail-prop game lump" );
			return ParseDetailSprites( directory.AsSpan( (int)start, length ).ToArray() );
		}

		return [];
	}

	/// <summary>The lump has names of models (128 bytes each), shapes of sprites (32 bytes each), then the detail props.</summary>
	static BspDetailSprite[] ParseDetailSprites( byte[] data )
	{
		// A detail prop: origin (at byte 0), angles (12), index of its shape (24), leaf (26), light in three bytes and an exponent (28),
		// orientation (40), type (44), scale (48). The orientation is a fixed one (0), or faces the camera (1, or 2 to stay upright).
		const int stride = 52;
		var position = 0;
		var modelCount = ReadStaticPropCount( data, ref position, 128, "Detail-prop models" );
		position += modelCount * 128;
		var shapeCount = ReadStaticPropCount( data, ref position, 32, "Detail-prop sprites" );
		var shapes = position;
		position += shapeCount * 32;
		var objectCount = ReadStaticPropCount( data, ref position, stride, "Detail props" );
		var sprites = new List<BspDetailSprite>( objectCount );
		for ( var i = 0; i < objectCount; i++, position += stride )
		{
			// Type 1 is a sprite. Detail models and crossed sprites aren't drawn
			if ( data[position + 44] != 1 )
				continue;
			var index = BitConverter.ToUInt16( data, position + 24 );
			ValidateRange( index, 1, shapeCount, "Detail sprite index" );
			var shape = shapes + index * 32;
			var scale = BitConverter.ToSingle( data, position + 48 );
			var exponent = MathF.Pow( 2, (sbyte)data[position + 31] ) / 255;
			sprites.Add( new(
				ReadStaticPropVector( data, position ),
				ReadPair( 0 ) * scale,
				ReadPair( 8 ) * scale,
				ReadPair( 16 ),
				ReadPair( 24 ),
				new Color( data[position + 28] * exponent, data[position + 29] * exponent, data[position + 30] * exponent ),
				BitConverter.ToUInt16( data, position + 26 ),
				data[position + 40] != 0 ) );

			// One of the shape's four pairs: its two corners, then their texture coordinates
			Vector2 ReadPair( int offset ) =>
				new( BitConverter.ToSingle( data, shape + offset ), BitConverter.ToSingle( data, shape + offset + 4 ) );
		}

		return sprites.ToArray();
	}

	/// <summary>Whether a sprite belongs to the 3D skybox, or if that is false, to the world.</summary>
	public bool IsSpriteInScene( BspDetailSprite sprite, bool skybox )
	{
		if ( (uint)sprite.Leaf >= leaves.Length )
			return skybox ? IsActiveSkyboxPosition( sprite.Origin ) : !IsSkyboxPosition( sprite.Origin );
		var leaf = leaves[sprite.Leaf];
		return skybox ? leaf.Area == activeSkyboxArea : !skyboxAreas.Contains( leaf.Area );
	}
}
