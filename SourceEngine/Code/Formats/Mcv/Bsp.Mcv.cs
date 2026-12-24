using System;
using System.Buffers.Binary;

namespace Source1;

internal partial class BspFormat
{
	/// <summary>Reads and draws the map's detail sprites, such as grass.</summary>
	internal virtual bool HasDetailSprites => false;
	/// <summary>Whether a brush side's bevel mark is one byte, followed by one for thin sides.</summary>
	internal virtual bool HasThinBrushSides => false;
	/// <summary>Baked light comes with how much of it is the sun's: in the lightmaps' extra plane, and in the static props'
	/// vertices, whose colors leave the sun out. A live sun shadow then takes only that part away.</summary>
	internal virtual bool HasBakedSunAmount => false;
	/// <summary>Bump-mapped static props have light baked into their vertices too.</summary>
	internal virtual bool BakesBumpMappedProps => false;
	/// <summary>Whether a surface that is flagged as a trigger is one, and so isn't drawn.</summary>
	internal virtual bool IsTriggerSurface( string material ) => true;
}

internal partial class BspFile
{
	internal BspFormat Format { get; private set; } = BspFormat.Default;
	/// <summary>Whether the lightmaps' extra plane is read: how much of each sample is the sun's.</summary>
	internal bool HasLightmapSunAmount => Format.HasBakedSunAmount && LightstylesWithCsm && Hdr;

	void ReadExtras( Stream stream, long fileStart, (int offset, int length, int version, int uncompressedSize)[] lumps, BspFormat format )
	{
		Format = format ?? BspFormat.Default;
		// Shipped maps can have a stray NaN texture blend on otherwise valid terrain.
		foreach ( ref var vertex in DispVerts.AsSpan() )
			if ( !float.IsFinite( vertex.Alpha ) ) vertex.Alpha = 0;
		if ( Format.HasDetailSprites )
			DetailSprites = ReadDetailSprites( stream, fileStart, lumps[35] );
	}

	static bool IsGrenadeClip( int contents )
	{
		const int grate = 0x8, grenadeClip = 0x80000;
		return (contents & (grenadeClip | grate)) == grenadeClip;
	}

	void SplitThinSides()
	{
		if ( !Format.HasThinBrushSides ) return;
		foreach ( ref var side in collisionBrushSides.AsSpan() )
			side.Bevel &= 0xFF;
	}

	/// <summary>Whether a surface is only there to trigger something, and so isn't drawn.</summary>
	internal bool IsTriggerSurface( in BspTexInfo info )
	{
		const int trigger = 0x40;
		return (info.Flags & trigger) != 0 && Format.IsTriggerSurface( GetTexDataString( info.TexData ) );
	}
}
