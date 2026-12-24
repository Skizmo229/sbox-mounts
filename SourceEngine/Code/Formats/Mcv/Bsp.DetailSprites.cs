using System;

namespace Source1;

/// <summary>A detail sprite of a map, such as a tuft of grass: a flat picture that stands on the ground.</summary>
/// <param name="Origin">Where the sprite stands.</param>
/// <param name="Angles">How the sprite is turned.</param>
/// <param name="UpperLeft">The upper left corner in the sprite's own plane, in inches right of and above the origin.</param>
/// <param name="LowerRight">The lower right corner, in the same way.</param>
/// <param name="UpperLeftUv">Texture coordinates of the upper left corner.</param>
/// <param name="LowerRightUv">Texture coordinates of the lower right corner.</param>
/// <param name="Light">The baked light on the sprite.</param>
/// <param name="Leaf">The BSP leaf that the sprite is in.</param>
/// <param name="FacesCamera">Whether the sprite turns to the camera.</param>
internal readonly record struct BspDetailSprite( Vector3 Origin, Angles Angles,
	Vector2 UpperLeft, Vector2 LowerRight, Vector2 UpperLeftUv, Vector2 LowerRightUv,
	Color Light, int Leaf, bool FacesCamera );

// Reads the detail sprites from the map's game lump.
internal partial class BspFile
{
	/// <summary>The map's detail sprites, or none for a format without <see cref="BspFormat.HasDetailSprites"/>.</summary>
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

	/// <summary>
	/// Reads the detail props game lump: names of models (128 bytes each), shapes of sprites (32 bytes each), then the detail props.
	/// </summary>
	static BspDetailSprite[] ParseDetailSprites( byte[] data )
	{
		// A detail prop: origin (at byte 0), angles (12), number of its shape (24), leaf (26), light in three bytes and an exponent (28),
		// how it is turned (40), type (44), scale (48). It is turned by its angles (0) or to the camera (1, or 2 to stay upright).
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
			// Type 1 is a sprite; detail models and the crossed shapes aren't drawn
			if ( data[position + 44] != 1 )
				continue;
			var index = BitConverter.ToUInt16( data, position + 24 );
			ValidateRange( index, 1, shapeCount, "Detail sprite index" );
			var shape = shapes + index * 32;
			var scale = BitConverter.ToSingle( data, position + 48 );
			var angles = ReadStaticPropVector( data, position + 12 );
			var exponent = MathF.Pow( 2, (sbyte)data[position + 31] ) / 255;
			sprites.Add( new(
				ReadStaticPropVector( data, position ),
				new Angles( angles.x, angles.y, angles.z ),
				Pair( 0 ) * scale,
				Pair( 8 ) * scale,
				Pair( 16 ),
				Pair( 24 ),
				new Color( data[position + 28] * exponent, data[position + 29] * exponent, data[position + 30] * exponent ),
				BitConverter.ToUInt16( data, position + 26 ),
				data[position + 40] != 0 ) );

			// One of the shape's four pairs of numbers: its two corners, then their texture coordinates
			Vector2 Pair( int offset ) =>
				new( BitConverter.ToSingle( data, shape + offset ), BitConverter.ToSingle( data, shape + offset + 4 ) );
		}

		return sprites.ToArray();
	}

	/// <summary>
	/// Whether a detail sprite belongs to the part of the map that is being built: the 3D skybox when <paramref name="active"/> is true, or
	/// else the world.
	/// </summary>
	public bool IsSkyboxSprite( BspDetailSprite sprite, bool active )
	{
		if ( (uint)sprite.Leaf >= leaves.Length )
			return active ? IsActiveSkyboxPosition( sprite.Origin ) : !IsSkyboxPosition( sprite.Origin );
		var leaf = leaves[sprite.Leaf];
		return active ? leaf.Area == activeSkyboxArea : !skyboxAreas.Contains( leaf.Area );
	}
}
