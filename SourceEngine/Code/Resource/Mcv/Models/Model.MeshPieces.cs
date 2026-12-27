using System;

namespace Source1;

internal sealed partial class SourceModelBuilder
{
	/// <summary>A connected piece of a model, such as a gun without its loose round.</summary>
	private sealed class MeshPiece
	{
		/// <summary>Size of the cells of <see cref="SurfacePoints"/>, in inches.</summary>
		const float GridSpacing = 0.5f;
		/// <summary>How near two pieces have to be to touch, in inches.</summary>
		const float TouchDistance = 0.7f;

		public readonly HashSet<int> Bones = [];
		public readonly List<Vector3> Vertices = [];
		/// <summary>Points all over the surface, at most one in each cell of a grid.</summary>
		public readonly Dictionary<Vector3Int, Vector3> SurfacePoints = [];
		/// <summary>In square inches.</summary>
		public float Area;

		/// <summary>Adds a triangle.</summary>
		public void Add( Vector3 a, Vector3 b, Vector3 c )
		{
			Vertices.AddRange( [a, b, c] );
			Area += Vector3.Cross( b - a, c - a ).Length / 2;
			var rows = Steps( MathF.Max( a.Distance( b ), a.Distance( c ) ) );
			for ( var row = 0; row <= rows; row++ )
			{
				var (from, to) = (Vector3.Lerp( a, b, (float)row / rows ), Vector3.Lerp( a, c, (float)row / rows ));
				var columns = Steps( from.Distance( to ) );
				for ( var column = 0; column <= columns; column++ )
				{
					var point = Vector3.Lerp( from, to, (float)column / columns );
					var cell = new Vector3Int(
						(point.x / GridSpacing).FloorToInt(), (point.y / GridSpacing).FloorToInt(), (point.z / GridSpacing).FloorToInt() );
					SurfacePoints.TryAdd( cell, point );
				}
			}
			static int Steps( float length ) => Math.Clamp( (length / GridSpacing).CeilToInt(), 1, 200 );
		}

		public void Add( MeshPiece other )
		{
			Bones.UnionWith( other.Bones );
			Vertices.AddRange( other.Vertices );
			foreach ( var (cell, point) in other.SurfacePoints ) SurfacePoints.TryAdd( cell, point );
			Area += other.Area;
		}

		public bool Touches( MeshPiece other ) =>
			BBox.FromPoints( Vertices ).Grow( TouchDistance ).Overlaps( BBox.FromPoints( other.Vertices ) )
				&& SurfacePoints.Values.Any( point =>
					other.SurfacePoints.Values.Any( x => x.DistanceSquared( point ) < TouchDistance * TouchDistance ) );
	}

	/// <summary>At the highest detail, with every bodygroup at its first choice.</summary>
	private static List<MeshPiece> FindPieces( MdlFile mdl, VtxFile vtx, VertexTransform[] skin )
	{
		var pieces = FindBonePieces( mdl, vtx, skin ).Where( piece => piece is not null ).Distinct().ToList();
		for ( var i = 0; i < pieces.Count; i++ )
			for ( var other = i + 1; other < pieces.Count; other++ )
				if ( pieces[i].Touches( pieces[other] ) )
				{
					pieces[i].Add( pieces[other] );
					pieces.RemoveAt( other );
					// The larger piece may touch others now, so start over
					other = i;
				}
		return pieces;
	}

	/// <summary>The piece that each bone moves, or null. Bones with a triangle between them have the same piece.</summary>
	private static MeshPiece[] FindBonePieces( MdlFile mdl, VtxFile vtx, VertexTransform[] skin )
	{
		var pieces = new MeshPiece[skin.Length];
		for ( var part = 0; part < mdl.BodyPartCount; part++ )
		{
			if ( mdl.GetBodyPart( part ).NumModels == 0 ) continue;
			for ( var mesh = 0; mesh < mdl.GetModel( part, 0 ).NumMeshes; mesh++ )
			{
				if ( mdl.GetMesh( part, 0, mesh ).NumVertices == 0 ) continue;
				var indices = new int[vtx.GetIndexCount( part, 0, 0, mesh )];
				if ( indices.Length < 3 ) continue;
				vtx.GetIndices( part, 0, 0, mesh, indices );
				var vertices = vtx.GetVertices( part, 0, 0, mesh );
				for ( var i = 0; i < indices.Length; i += 3 )
				{
					var (a, b, c) = (vertices[indices[i]], vertices[indices[i + 1]], vertices[indices[i + 2]]);
					if ( !IsFinite( a.Position ) || !IsFinite( b.Position ) || !IsFinite( c.Position ) ) continue;
					JoinPieces( a.BoneWeights, b.BoneWeights, c.BoneWeights ).Add( PosePoint( a ), PosePoint( b ), PosePoint( c ) );
				}
			}
		}

		return pieces;

		Vector3 PosePoint( StudioVertex vertex ) => GetVertexTransform( vertex.BoneWeights, skin ).Point( vertex.Position );

		// The piece of the bones that move a triangle's corners. Different pieces become one.
		MeshPiece JoinPieces( params ReadOnlySpan<StudioBoneWeight> corners )
		{
			MeshPiece piece = null;
			foreach ( var corner in corners )
				for ( var i = 0; i < Math.Max( 1, (int)corner.NumBones ); i++ )
				{
					var bone = corner.NumBones == 0 ? 0 : i switch { 0 => corner.Bone0, 1 => corner.Bone1, _ => corner.Bone2 };
					var own = pieces[bone];
					if ( own is not null && own == piece ) continue;
					if ( own is null ) (own = piece ?? new()).Bones.Add( bone );
					else if ( piece is not null ) own.Add( piece );
					foreach ( var joined in own.Bones ) pieces[joined] = own;
					piece = own;
				}
			return piece;
		}
	}
}
