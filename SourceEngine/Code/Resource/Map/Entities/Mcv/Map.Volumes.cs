using System;

namespace Source1;

// Entities whose brush model only marks a volume.
partial class MapLoader
{
	private sealed partial class EntityBuilder
	{
		/// <summary>A disabled object at the middle of an entity's brush model, and the size of the box around it.</summary>
		(GameObject Object, Vector3 Size)? CreateVolume( MapEntity entity, string defaultName )
		{
			if ( GetBrushBounds( entity ) is not { } bounds ) return null;
			var go = new GameObject( World, false, entity.Get( "targetname", defaultName ) );
			go.LocalPosition = bounds.Center;
			return (go, bounds.Size);
		}

		BBox? GetBrushBounds( MapEntity entity )
		{
			var path = entity.Get( "model" );
			if ( path?.StartsWith( '*' ) != true || !int.TryParse( path.AsSpan( 1 ), out var index )
				|| index <= 0 || index >= bsp.Models.Length ) return null;
			var origin = entity.Vector( "origin" );
			return new BBox( bsp.Models[index].Mins + origin, bsp.Models[index].Maxs + origin );
		}
	}
}
