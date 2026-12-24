using System;

namespace Source1;

partial class MapLoader
{
	private sealed partial class EntityBuilder
	{
		/// <summary>Lets a conquest flag be captured from the box of the area that names it.</summary>
		partial void AddControlPoint( MapEntity point, GameObject instance )
		{
			var zone = bsp.Entities.FirstOrDefault( entity => entity.Get( "classname" ) == "vietnam_conquest_area"
				&& string.Equals( entity.Get( "area_cap_name" ), point.Get( "targetname" ), StringComparison.OrdinalIgnoreCase ) );
			if ( zone?.Get( "model" ) is not { } path || !path.StartsWith( '*' ) || !int.TryParse( path.AsSpan( 1 ), out var index ) || index <= 0 || index >= bsp.Models.Length ) return;
			var toFlag = zone.Vector( "origin" ) - point.Vector( "origin" );
			Mcv.CaptureFlag.AddTo( World, instance, owner.Host.Ident, point, zone,
				new BBox( bsp.Models[index].Mins + toFlag, bsp.Models[index].Maxs + toFlag ) );
		}
	}
}
