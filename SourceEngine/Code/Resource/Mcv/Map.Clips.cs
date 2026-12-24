namespace Source1;

partial class MapLoader
{
	/// <summary>The kind of collision a hull gets: a player clip that nobody walks on is one that traces miss, for a mount that <see cref="SourceGameMount.SeesThroughClips"/>.</summary>
	private BspCollisionKind UnseenKind( BspPhysicsHull hull ) =>
		hull.Kind == BspCollisionKind.PlayerClip && Host.SeesThroughClips && !IsFloor( hull.Vertices ) ? BspCollisionKind.UnseenClip : hull.Kind;

	// Whether people walk on it: one of its faces leans no more than they can climb, or is level and low enough to jump onto.
	private static bool IsFloor( List<Vector3> corners )
	{
		var low = corners.Max( corner => corner.z ) - corners.Min( corner => corner.z ) <= 56;
		for ( var a = 0; a < corners.Count; a++ )
			for ( var b = a + 1; b < corners.Count; b++ )
				for ( var c = b + 1; c < corners.Count; c++ )
				{
					var normal = Vector3.Cross( corners[b] - corners[a], corners[c] - corners[a] ).Normal;
					if ( normal.z < 0 ) normal = -normal;
					if ( normal.z < 0.7f || normal.z > 0.999f && !low ) continue;
					var height = Vector3.Dot( normal, corners[a] ) + 0.1f;
					if ( corners.All( corner => Vector3.Dot( normal, corner ) <= height ) ) return true;
				}
		return false;
	}
}
