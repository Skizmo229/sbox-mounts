using System;
using Source1.Valve;

namespace Source1.Mcv;

/// <summary>How Military Conflict: Vietnam's map files differ from those of other later Source games.</summary>
internal sealed class MapFormat : LaterMapFormat
{
	/// <summary>Static prop version 12 is CS:GO's version 11 followed by the prop's LOD distance scale.</summary>
	internal override PropLayout StaticProps( int version ) => version == 12
		? new( 84, TintOffset: 64, ScaleOffset: 76 ) : base.StaticProps( version );
	internal override bool HasDetailSprites => true;
	internal override bool HasThinBrushSides => true;
	internal override bool HasBakedSunAmount => true;
	internal override bool BakesBumpMappedProps => true;
	internal override int? MultiblendLump => 63;

	/// <summary>
	/// Only surfaces with these two materials are triggers. The trigger flag is also on thousands of ordinary walls and floors, up to two
	/// in five of a map's surfaces.
	/// </summary>
	internal override bool IsTriggerSurface( string material ) =>
		material.StartsWith( "tools/toolstrigger", StringComparison.OrdinalIgnoreCase )
		|| material.Equals( "tools/toolsocclusion", StringComparison.OrdinalIgnoreCase );
}
