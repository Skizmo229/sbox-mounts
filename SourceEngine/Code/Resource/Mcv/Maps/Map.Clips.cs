namespace Source1;

// Which of a map's player clips are hidden from traces.
partial class MapLoader
{
	/// <summary>If the mount wants it, traces miss a player clip that nobody walks on.</summary>
	private BspCollisionKind GetCollisionKind( BspPhysicsHull hull ) =>
		hull.Kind == BspCollisionKind.PlayerClip && Host.HidesPlayerClipsFromTraces && !IsWalkableClip( hull.Vertices )
			? BspCollisionKind.UnseenClip
			: hull.Kind;

	/// <summary>Whether a clip has a slope on top that people can climb, or a level top that they can jump onto.</summary>
	private static bool IsWalkableClip( List<Vector3> corners )
	{
		const float jumpHeight = 56;
		var isLow = corners.Max( corner => corner.z ) - corners.Min( corner => corner.z ) <= jumpHeight;
		for ( var a = 0; a < corners.Count; a++ )
			for ( var b = a + 1; b < corners.Count; b++ )
				for ( var c = b + 1; c < corners.Count; c++ )
					if ( IsWalkableFace( corners, a, b, c, isLow ) ) return true;
		return false;
	}

	/// <summary>Whether three corners lie on a face that people can walk on.</summary>
	private static bool IsWalkableFace( List<Vector3> corners, int a, int b, int c, bool isLow )
	{
		// Upright part of the normal of the steepest slope that people can climb
		const float minWalkableNormalZ = 0.7f;
		const float levelNormalZ = 0.999f;
		var normal = Vector3.Cross( corners[b] - corners[a], corners[c] - corners[a] ).Normal;
		if ( normal.z < 0 ) normal = -normal;
		if ( normal.z < minWalkableNormalZ || normal.z > levelNormalZ && !isLow ) return false;
		// A face on top of the clip has no corner above it
		var height = Vector3.Dot( normal, corners[a] ) + 0.1f;
		return corners.All( corner => Vector3.Dot( normal, corner ) <= height );
	}
}
