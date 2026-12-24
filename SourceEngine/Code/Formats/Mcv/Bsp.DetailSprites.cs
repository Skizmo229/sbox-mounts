using System;

namespace Source1;

/// <summary>A detail sprite: a card standing on the ground, with its corners in its own plane and its baked light.</summary>
internal readonly record struct BspDetailSprite( Vector3 Origin, Angles Angles, Vector2 UpperLeft, Vector2 LowerRight, Vector2 UpperLeftUv, Vector2 LowerRightUv, Color Light, int Leaf, bool FacesCamera );

internal partial class BspFile
{
	public BspDetailSprite[] DetailSprites { get; private set; } = [];

	static BspDetailSprite[] ReadDetailSprites( Stream stream, long fileStart, (int offset, int length, int version, int uncompressedSize) lump )
	{
		if ( lump.length == 0 || lump.uncompressedSize != 0 )
			return [];
		var directory = ReadRaw( stream, fileStart, lump );
		ValidateRange( 0, 4, directory.Length, "Game lump count" );
		var count = BitConverter.ToInt32( directory, 0 );
		ValidateRange( 4, (long)count * 16, directory.Length, "Game lump directory" );
		for ( var entry = 4; entry < 4 + count * 16; entry += 16 )
		{
			if ( BitConverter.ToInt32( directory, entry ) != 0x64707270 )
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

	static BspDetailSprite[] ParseDetailSprites( byte[] data )
	{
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
			sprites.Add( new( ReadStaticPropVector( data, position ), new Angles( angles.x, angles.y, angles.z ), Corner( 0 ) * scale, Corner( 8 ) * scale, Corner( 16 ), Corner( 24 ),
				new Color( data[position + 28] * exponent, data[position + 29] * exponent, data[position + 30] * exponent ), BitConverter.ToUInt16( data, position + 26 ), data[position + 43] != 0 ) );

			Vector2 Corner( int offset ) => new( BitConverter.ToSingle( data, shape + offset ), BitConverter.ToSingle( data, shape + offset + 4 ) );
		}

		return sprites.ToArray();
	}

	/// <summary>Whether a detail sprite belongs to the 3D skybox (<paramref name="active"/>) or to the world.</summary>
	public bool IsSkyboxSprite( BspDetailSprite sprite, bool active )
	{
		if ( (uint)sprite.Leaf >= leaves.Length )
			return active ? IsActiveSkyboxPosition( sprite.Origin ) : !IsSkyboxPosition( sprite.Origin );
		var leaf = leaves[sprite.Leaf];
		return active ? leaf.Area == activeSkyboxArea : !skyboxAreas.Contains( leaf.Area );
	}
}
