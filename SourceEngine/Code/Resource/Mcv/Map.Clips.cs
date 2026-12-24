namespace Source1;

// Which of a map's player clips traces miss.
partial class MapLoader
{
	/// <summary>
	/// The kind of collision that a hull gets. For a mount with <see cref="SourceGameMount.SeesThroughClips"/>, traces miss a player clip
	/// that nobody walks on.
	/// </summary>
	private BspCollisionKind UnseenKind( BspPhysicsHull hull ) =>
		hull.Kind == BspCollisionKind.PlayerClip && Host.SeesThroughClips && !IsFloor( hull.Vertices )
			? BspCollisionKind.UnseenClip
			: hull.Kind;

	/// <summary>
	/// Whether people walk on a clip: its top is a slope that they can climb, or is level on a clip that is low enough to jump onto.
	/// </summary>
	private static bool IsFloor( List<Vector3> corners )
	{
		const float jumpHeight = 56;
		var isLow = corners.Max( corner => corner.z ) - corners.Min( corner => corner.z ) <= jumpHeight;
		for ( var a = 0; a < corners.Count; a++ )
			for ( var b = a + 1; b < corners.Count; b++ )
				for ( var c = b + 1; c < corners.Count; c++ )
					if ( IsWalkable( corners, a, b, c, isLow ) ) return true;
		return false;
	}

	/// <summary>Whether three corners of a clip lie on a face that people can walk on.</summary>
	private static bool IsWalkable( List<Vector3> corners, int a, int b, int c, bool isLow )
	{
		// The upright part of the normals of the steepest slope that people can climb, and of a level face
		const float steepest = 0.7f, level = 0.999f;
		var normal = Vector3.Cross( corners[b] - corners[a], corners[c] - corners[a] ).Normal;
		if ( normal.z < 0 ) normal = -normal;
		if ( normal.z < steepest || normal.z > level && !isLow ) return false;
		// A face on top of the clip has no corner above it
		var height = Vector3.Dot( normal, corners[a] ) + 0.1f;
		return corners.All( corner => Vector3.Dot( normal, corner ) <= height );
	}
}
