using System;
using System.Buffers.Binary;

namespace Source1;

// What Military Conflict: Vietnam's map format has beyond the other games'. By default, nothing here changes how a map is read.
internal partial class BspFormat
{
	/// <summary>Whether the map's detail sprites, such as grass, are read and drawn.</summary>
	internal virtual bool HasDetailSprites => false;
	/// <summary>
	/// Whether a brush side stores its bevel mark in one byte, and a mark for thin sides in the byte after it. Otherwise the bevel mark
	/// takes both bytes.
	/// </summary>
	internal virtual bool HasThinBrushSides => false;
	/// <summary>
	/// Whether the baked light comes with how much of it is the sun's, so that a live sun shadow takes only that part away. Lightmaps have
	/// the amount in an extra plane. Static props have it in their vertices, whose colors leave the sun out.
	/// </summary>
	internal virtual bool HasBakedSunAmount => false;
	/// <summary>Whether bump-mapped static props have light baked into their vertices too.</summary>
	internal virtual bool BakesBumpMappedProps => false;
	/// <summary>Whether a surface with the trigger flag and this material really is a trigger, and so isn't drawn.</summary>
	internal virtual bool IsTriggerSurface( string material ) => true;
}

// How the map file reads those extras.
internal partial class BspFile
{
	internal BspFormat Format { get; private set; } = BspFormat.Default;
	/// <summary>Whether the lightmaps have the extra plane that says how much of each sample is the sun's.</summary>
	internal bool HasLightmapSunAmount => Format.HasBakedSunAmount && LightstylesWithCsm && Hdr;

	/// <summary>Reads what the map's format adds, after the shared reader has read the rest.</summary>
	void ReadExtras( Stream stream, long fileStart, (int offset, int length, int version, int uncompressedSize)[] lumps, BspFormat format )
	{
		const int gameLump = 35;
		Format = format ?? BspFormat.Default;
		// Shipped maps can have a stray NaN texture blend on otherwise valid terrain.
		foreach ( ref var vertex in DispVerts.AsSpan() )
			if ( !float.IsFinite( vertex.Alpha ) ) vertex.Alpha = 0;
		if ( Format.HasDetailSprites )
			DetailSprites = ReadDetailSprites( stream, fileStart, lumps[gameLump] );
	}

	/// <summary>Whether a brush stops only grenades, by its contents flags.</summary>
	static bool IsGrenadeClip( int contents )
	{
		const int grate = 0x8, grenadeClip = 0x80000;
		return (contents & (grenadeClip | grate)) == grenadeClip;
	}

	/// <summary>
	/// Clears the mark for thin sides out of the bevel marks, for a format with <see cref="BspFormat.HasThinBrushSides"/>.
	/// </summary>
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
