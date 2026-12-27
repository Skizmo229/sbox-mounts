using System;
using Source1.Mcv;

namespace Source1;

/// <summary>
/// Tells the parts of a vehicle apart. The game's vehicles are only scenery, so their models have no bones for what moves. But a wheel or a
/// gun touches nothing else, so each of its parts is an island of triangles, and where the island is says which bone it goes with.
/// </summary>
internal sealed partial class SourceModelBuilder
{
	/// <summary>The islands of some meshes: groups of triangles that share corners. A union-find over the vertices' positions.</summary>
	private sealed class MeshIslands
	{
		/// <summary>The number of every position that has a vertex.</summary>
		readonly Dictionary<Vector3, int> _pointIds = [];
		/// <summary>For every position, another one of the same island. The one that has itself here stands for the island.</summary>
		readonly List<int> _parents = [];
		/// <summary>The number of every vertex's position, by mesh.</summary>
		readonly int[][] _pointOfVertex;

		public MeshIslands( List<VehicleMesh> meshes )
		{
			_pointOfVertex = meshes.Select( mesh => mesh.Vertices.Select( vertex =>
			{
				if ( _pointIds.TryGetValue( vertex.position, out var id ) ) return id;
				_pointIds.Add( vertex.position, id = _parents.Count );
				_parents.Add( id );
				return id;
			} ).ToArray() ).ToArray();
			for ( var i = 0; i < meshes.Count; i++ )
				for ( var corner = 0; corner < meshes[i].Indices.Length; corner += 3 )
				{
					var first = GetIsland( i, meshes[i].Indices[corner] );
					_parents[GetIsland( i, meshes[i].Indices[corner + 1] )] = first;
					_parents[GetIsland( i, meshes[i].Indices[corner + 2] )] = first;
				}
		}

		int FindRoot( int point )
		{
			while ( _parents[point] != point ) point = _parents[point] = _parents[_parents[point]];
			return point;
		}

		/// <summary>The island that a vertex of a mesh is in.</summary>
		public int GetIsland( int mesh, int vertex ) => FindRoot( _pointOfVertex[mesh][vertex] );

		public Dictionary<int, int> CountTriangles( List<VehicleMesh> meshes )
		{
			var count = new Dictionary<int, int>();
			for ( var i = 0; i < meshes.Count; i++ )
				for ( var corner = 0; corner < meshes[i].Indices.Length; corner += 3 )
				{
					var island = GetIsland( i, meshes[i].Indices[corner] );
					count[island] = count.GetValueOrDefault( island ) + 1;
				}
			return count;
		}

		/// <summary>The islands that reach out of a disc.</summary>
		public HashSet<int> FindIslandsOutside( VehicleShape.Disc disc ) =>
			[.. _pointIds.Where( point => !disc.Contains( point.Key ) ).Select( point => FindRoot( point.Value ) )];

		/// <summary>
		/// The box around every island. Vertices that are in no triangle don't count: only a coarser level of detail has those.
		/// </summary>
		/// <param name="wanted">Says which vertices count.</param>
		public Dictionary<int, BBox> ComputeBounds( List<VehicleMesh> meshes, Func<SkinnedVertex, bool> wanted )
		{
			var bounds = new Dictionary<int, BBox>();
			for ( var i = 0; i < meshes.Count; i++ )
				foreach ( var v in meshes[i].Indices )
					if ( wanted( meshes[i].Vertices[v] ) )
					{
						var position = meshes[i].Vertices[v].position;
						var island = GetIsland( i, v );
						bounds[island] = bounds.TryGetValue( island, out var box ) ? box.AddPoint( position ) : new( position, position );
					}
			return bounds;
		}
	}

	/// <summary>Gives each island to a bone.</summary>
	/// <param name="boneOf">Returns the bone's index for the box around an island. The body's is 0.</param>
	private static void SkinIslands( List<VehicleMesh> meshes, Func<BBox, byte> boneOf )
	{
		var islands = new MeshIslands( meshes );
		var bones = islands.ComputeBounds( meshes, _ => true ).ToDictionary( part => part.Key, part => boneOf( part.Value ) );
		for ( var i = 0; i < meshes.Count; i++ )
			for ( var v = 0; v < meshes[i].Vertices.Length; v++ )
				// Vertices that are in no triangle have no island in there.
				meshes[i].Vertices[v].blendIndices = new Color32( bones.GetValueOrDefault( islands.GetIsland( i, v ) ), 0, 0, 0 );
	}

	/// <summary>Gives each island to the disc that it lies wholly in, if any.</summary>
	/// <param name="discs">The discs, with the indices of their bones.</param>
	/// <param name="splitBones">
	/// Bones of round parts that are one island with something that doesn't turn. Of an island whose center is in such a disc, what is in
	/// the disc goes with it.
	/// </param>
	private static void SkinDiscs(
		List<VehicleMesh> meshes, MeshIslands islands, (VehicleShape.Disc Round, byte Bone)[] discs, ISet<string> splitBones = null )
	{
		var bounds = splitBones is null ? null : islands.ComputeBounds( meshes, _ => true );
		foreach ( var (disc, bone) in discs )
		{
			var outside = islands.FindIslandsOutside( disc );
			var isSplit = splitBones?.Contains( disc.Bone ) == true;
			bool GoesWith( int island, Vector3 position )
			{
				if ( !outside.Contains( island ) ) return true;
				return isSplit && disc.Contains( position )
					&& bounds.TryGetValue( island, out var box ) && disc.Contains( box.Center );
			}
			for ( var i = 0; i < meshes.Count; i++ )
				for ( var v = 0; v < meshes[i].Vertices.Length; v++ )
					if ( GoesWith( islands.GetIsland( i, v ), meshes[i].Vertices[v].position ) )
						meshes[i].Vertices[v].blendIndices = new Color32( bone, 0, 0, 0 );
		}
	}

	/// <summary>Cuts parts that move by themselves out of the vehicle's body.</summary>
	/// <param name="boneOf">Returns the bone's index for the box around an island. Those of the body, 0, aren't cut out.</param>
	/// <param name="missing">The error if there are no such parts.</param>
	private static List<VehicleMesh> ExtractMovingParts(
		SourceGameMount mount, VehicleShape shape, Func<BBox, byte> boneOf, string missing )
	{
		var meshes = ReadPiece( mount, shape, shape.Pieces[0] ).Meshes;
		SkinIslands( meshes, boneOf );
		meshes = RemoveBody( meshes );
		if ( meshes.Count == 0 ) throw new InvalidDataException( missing );
		return meshes;
	}
}
