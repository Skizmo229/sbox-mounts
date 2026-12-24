using System;
using Source1.Mcv;

namespace Source1;

/// <summary>
/// Tells the parts of a vehicle apart. The game's vehicles only ever stand there, so their models have no bones for what moves. But a wheel
/// or a gun touches nothing else, so each of its parts is a patch of triangles by itself, and where the patch is says which bone it goes
/// with. A vertex has the number of that bone in its first bone index.
/// </summary>
internal sealed partial class SourceModelBuilder
{
	/// <summary>The patches of some meshes: groups of triangles that touch each other.</summary>
	private sealed class Patches
	{
		/// <summary>The number of every point that has a vertex.</summary>
		readonly Dictionary<Vector3, int> _ids = [];
		/// <summary>For every point, one of the same patch. The point that has itself here stands for the patch.</summary>
		readonly List<int> _patch = [];
		/// <summary>The number of the point of every vertex, by mesh.</summary>
		readonly int[][] _pointOf;

		public Patches( List<VehicleMesh> meshes )
		{
			_pointOf = meshes.Select( mesh => mesh.Vertices.Select( vertex =>
			{
				if ( _ids.TryGetValue( vertex.position, out var id ) ) return id;
				_ids.Add( vertex.position, id = _patch.Count );
				_patch.Add( id );
				return id;
			} ).ToArray() ).ToArray();
			for ( var i = 0; i < meshes.Count; i++ )
				for ( var corner = 0; corner < meshes[i].Indices.Length; corner += 3 )
				{
					var first = Of( i, meshes[i].Indices[corner] );
					_patch[Of( i, meshes[i].Indices[corner + 1] )] = first;
					_patch[Of( i, meshes[i].Indices[corner + 2] )] = first;
				}
		}

		int PatchOf( int point )
		{
			while ( _patch[point] != point ) point = _patch[point] = _patch[_patch[point]];
			return point;
		}

		/// <summary>The number of the patch that a vertex of a mesh is in.</summary>
		public int Of( int mesh, int vertex ) => PatchOf( _pointOf[mesh][vertex] );

		/// <summary>How many triangles every patch has.</summary>
		public Dictionary<int, int> Triangles( List<VehicleMesh> meshes )
		{
			var count = new Dictionary<int, int>();
			for ( var i = 0; i < meshes.Count; i++ )
				for ( var corner = 0; corner < meshes[i].Indices.Length; corner += 3 )
				{
					var patch = Of( i, meshes[i].Indices[corner] );
					count[patch] = count.GetValueOrDefault( patch ) + 1;
				}
			return count;
		}

		/// <summary>The patches that reach out of the space of a round part.</summary>
		public HashSet<int> Outside( VehicleShape.Round round ) =>
			[.. _ids.Where( point => !round.Contains( point.Key ) ).Select( point => PatchOf( point.Value ) )];

		/// <summary>
		/// The box around every patch, by its wanted vertices. Some vertices are in no triangle at all, because only a coarser version of
		/// the model has them. Those count for nothing.
		/// </summary>
		public Dictionary<int, BBox> Bounds( List<VehicleMesh> meshes, Func<SkinnedVertex, bool> wanted )
		{
			var bounds = new Dictionary<int, BBox>();
			for ( var i = 0; i < meshes.Count; i++ )
				foreach ( var v in meshes[i].Indices )
					if ( wanted( meshes[i].Vertices[v] ) )
					{
						var position = meshes[i].Vertices[v].position;
						var patch = Of( i, v );
						bounds[patch] = bounds.TryGetValue( patch, out var box ) ? box.AddPoint( position ) : new( position, position );
					}
			return bounds;
		}
	}

	/// <summary>Gives each patch to the bone that goes with the space it takes up.</summary>
	/// <param name="meshes">The meshes to change.</param>
	/// <param name="boneOf">Says the number of the bone for the box around a patch. The body's is 0.</param>
	private static void SkinPatches( List<VehicleMesh> meshes, Func<BBox, byte> boneOf )
	{
		var patches = new Patches( meshes );
		var bones = patches.Bounds( meshes, _ => true ).ToDictionary( part => part.Key, part => boneOf( part.Value ) );
		for ( var i = 0; i < meshes.Count; i++ )
			for ( var v = 0; v < meshes[i].Vertices.Length; v++ )
				// Some vertices are in no triangle at all.
				meshes[i].Vertices[v].blendIndices = new Color32( bones.GetValueOrDefault( patches.Of( i, v ) ), 0, 0, 0 );
	}

	/// <summary>Gives each patch to the round part whose space it is wholly in, if any.</summary>
	/// <param name="meshes">The meshes to change.</param>
	/// <param name="patches">The patches of those meshes.</param>
	/// <param name="rounds">The round parts, and the numbers of their bones.</param>
	/// <param name="split">
	/// Names of the bones of round parts that are one piece with something that doesn't turn. Of a patch whose middle is in the space of
	/// such a part, only what is in that space goes with the part.
	/// </param>
	private static void SkinRounds(
		List<VehicleMesh> meshes, Patches patches, (VehicleShape.Round Round, byte Bone)[] rounds, ISet<string> split = null )
	{
		var bounds = split is null ? null : patches.Bounds( meshes, _ => true );
		foreach ( var (round, bone) in rounds )
		{
			var outside = patches.Outside( round );
			var isSplit = split?.Contains( round.Bone ) == true;
			bool GoesWith( int patch, Vector3 position )
			{
				if ( !outside.Contains( patch ) ) return true;
				return isSplit && round.Contains( position )
					&& bounds.TryGetValue( patch, out var box ) && round.Contains( box.Center );
			}
			for ( var i = 0; i < meshes.Count; i++ )
				for ( var v = 0; v < meshes[i].Vertices.Length; v++ )
					if ( GoesWith( patches.Of( i, v ), meshes[i].Vertices[v].position ) )
						meshes[i].Vertices[v].blendIndices = new Color32( bone, 0, 0, 0 );
		}
	}

	/// <summary>What goes with the first bone, which is the body's.</summary>
	private static List<VehicleMesh> BodyOf( List<VehicleMesh> meshes ) =>
		[.. meshes.Select( mesh => mesh.Only( vertex => vertex.blendIndices.r == 0 ) )
			.Where( mesh => mesh.Indices.Length > 0 )
			.Select( AllOfBody )];

	/// <summary>What goes with any other bone than the body's.</summary>
	private static List<VehicleMesh> WithoutBody( List<VehicleMesh> meshes ) =>
		[.. meshes.Select( mesh => mesh.Only( vertex => vertex.blendIndices.r != 0 ) ).Where( mesh => mesh.Indices.Length > 0 )];

	/// <summary>
	/// Gives all corners of a body's mesh to the body's bone. A triangle goes by its first corner, so one that is cut through at the edge
	/// of a wheel can keep corners that were given to the wheel. Those would follow whichever of the body's own bones has the wheel's
	/// number, and sweep through the vehicle.
	/// </summary>
	private static VehicleMesh AllOfBody( VehicleMesh mesh ) =>
		mesh with { Vertices = [.. mesh.Vertices.Select( vertex => vertex with { blendIndices = default } )] };

	/// <summary>Cuts parts that move by themselves out of the vehicle's first piece.</summary>
	/// <param name="mount">The game's mount.</param>
	/// <param name="shape">The vehicle.</param>
	/// <param name="boneOf">Says the number of the bone for the box around a patch. Those of the body, 0, aren't cut out.</param>
	/// <param name="missing">What the error says if there are no such parts.</param>
	private static List<VehicleMesh> CutOut( SourceGameMount mount, VehicleShape shape, Func<BBox, byte> boneOf, string missing )
	{
		var meshes = ReadPiece( mount, shape, shape.Pieces[0] ).Meshes;
		SkinPatches( meshes, boneOf );
		meshes = WithoutBody( meshes );
		if ( meshes.Count == 0 ) throw new InvalidDataException( missing );
		return meshes;
	}
}
