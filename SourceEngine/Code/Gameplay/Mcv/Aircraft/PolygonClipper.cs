using System;

namespace Source1;

internal sealed partial class SourceModelBuilder
{
	/// <summary>Cuts convex polygons at the sides of a box. A polygon is the numbers of its corners in a list of vertices.</summary>
	/// <param name="vertices">Gets a new vertex wherever an edge is cut.</param>
	sealed class PolygonClipper( List<SkinnedVertex> vertices )
	{
		/// <summary>A corner that is this close to the cut, in inches, counts as on it.</summary>
		const float Tolerance = 0.05f;

		/// <summary>Cuts off what of a polygon is beyond each side of a box in turn.</summary>
		/// <returns>What is in the box, with fewer than three corners if nothing is, and the pieces that aren't.</returns>
		internal (int[] Inside, List<int[]> Outside) ClipToBox( int[] corners, BBox box )
		{
			var cutOff = new List<int[]>();
			for ( var side = 0; side < 6 && corners.Length > 2; side++ )
			{
				var (axis, isHigh) = (side / 2, side % 2 == 1);
				float DepthInside( int corner ) =>
					isHigh ? box.Maxs[axis] - vertices[corner].position[axis] : vertices[corner].position[axis] - box.Mins[axis];
				var (inside, outside) = Split( corners, DepthInside );
				if ( outside.Length > 2 ) cutOff.Add( outside );
				corners = inside;
			}
			return (corners, cutOff);
		}

		/// <summary>Cuts a polygon in two where the depth of its corners is zero.</summary>
		(int[] Inside, int[] Outside) Split( int[] corners, Func<int, float> getDepth )
		{
			var depths = corners.Select( getDepth ).ToArray();
			if ( depths.All( depth => depth > -Tolerance ) ) return (corners, []);
			if ( depths.All( depth => depth < Tolerance ) ) return ([], corners);
			var (inside, outside) = (new List<int>(), new List<int>());
			for ( var i = 0; i < corners.Length; i++ )
			{
				var next = (i + 1) % corners.Length;
				(depths[i] >= 0 ? inside : outside).Add( corners[i] );
				if ( depths[i] >= 0 == depths[next] >= 0 ) continue;
				var (start, end) = (vertices[corners[i]], vertices[corners[next]]);
				var fraction = depths[i] / (depths[i] - depths[next]);
				vertices.Add( start with
				{
					position = Vector3.Lerp( start.position, end.position, fraction ),
					normal = Vector3.Lerp( start.normal, end.normal, fraction ).Normal,
					texcoord = Vector2.Lerp( start.texcoord, end.texcoord, fraction )
				} );
				inside.Add( vertices.Count - 1 );
				outside.Add( vertices.Count - 1 );
			}
			return ([.. inside], [.. outside]);
		}
	}
}
