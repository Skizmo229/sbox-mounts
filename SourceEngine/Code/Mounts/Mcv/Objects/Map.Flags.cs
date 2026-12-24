using System;

namespace Source1;

/// <summary>Makes the flags of a map's conquest mode ones that can be captured.</summary>
partial class MapLoader
{
	private sealed partial class EntityBuilder
	{
		/// <summary>Lets a conquest flag be captured. The map has an area for it, a box that has the flag's name.</summary>
		/// <param name="instance">The flag's object on the map.</param>
		partial void AddControlPoint( MapEntity point, GameObject instance )
		{
			var zone = bsp.Entities.FirstOrDefault( entity => entity.Get( "classname" ) == "vietnam_conquest_area"
				&& string.Equals( entity.Get( "area_cap_name" ), point.Get( "targetname" ), StringComparison.OrdinalIgnoreCase ) );
			if ( zone?.Get( "model" ) is not { } path
				|| !path.StartsWith( '*' ) || !int.TryParse( path.AsSpan( 1 ), out var index )
				|| index <= 0 || index >= bsp.Models.Length ) return;
			var toFlag = zone.Vector( "origin" ) - point.Vector( "origin" );
			Mcv.CaptureFlag.AddTo( World, instance, owner.Host.Ident, point, zone,
				new BBox( bsp.Models[index].Mins + toFlag, bsp.Models[index].Maxs + toFlag ) );
		}
	}
}
