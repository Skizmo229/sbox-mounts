using System;

namespace Source1;

// What Military Conflict: Vietnam's map format has beyond that of the other games. By default, nothing of it applies.
internal partial class BspFormat
{
	/// <summary>Whether detail sprites, such as grass, are drawn.</summary>
	internal virtual bool HasDetailSprites => false;
	/// <summary>Whether a brush side's bevel flag is only one byte, and the next one a flag for thin sides.</summary>
	internal virtual bool HasThinBrushSides => false;
	/// <summary>
	/// Whether the baked light comes with how much of it is the sun's, so that a live shadow only takes that part away. Lightmaps have it
	/// in an extra plane. Static props have it in their vertices, whose colors leave the sun out.
	/// </summary>
	internal virtual bool HasBakedSunAmount => false;
	/// <summary>Whether bump-mapped static props have light baked into their vertices too.</summary>
	internal virtual bool BakesBumpMappedProps => false;
	/// <summary>Whether a surface with the trigger flag and this material really is a trigger.</summary>
	internal virtual bool IsTriggerSurface( string material ) => true;
}

internal partial class BspFile
{
	internal BspFormat Format { get; private set; } = BspFormat.Default;
	internal bool HasLightmapSunAmount => Format.HasBakedSunAmount && LightstylesWithCsm && Hdr;

	void ReadFormatExtras( Stream stream, long fileStart, (int offset, int length, int version, int uncompressedSize)[] lumps,
		BspFormat format )
	{
		const int gameLump = 35;
		Format = format ?? BspFormat.Default;
		// Shipped maps can have a stray NaN texture blend on otherwise valid terrain. This repair is for every game.
		foreach ( ref var vertex in DispVerts.AsSpan() )
			if ( !float.IsFinite( vertex.Alpha ) ) vertex.Alpha = 0;
		if ( Format.HasDetailSprites )
			DetailSprites = ReadDetailSprites( stream, fileStart, lumps[gameLump] );
	}

	static bool IsGrenadeClip( int contents )
	{
		const int grate = 0x8;
		const int grenadeClip = 0x80000;
		return (contents & (grenadeClip | grate)) == grenadeClip;
	}

	void ClearThinSideMarks()
	{
		if ( !Format.HasThinBrushSides ) return;
		foreach ( ref var side in collisionBrushSides.AsSpan() )
			side.Bevel &= 0xFF;
	}

	/// <summary>Triggers aren't drawn.</summary>
	internal bool IsTriggerSurface( in BspTexInfo info )
	{
		const int trigger = 0x40;
		return (info.Flags & trigger) != 0 && Format.IsTriggerSurface( GetTexDataString( info.TexData ) );
	}
}
