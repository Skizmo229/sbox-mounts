using System;
using Source1.Mcv;

namespace Source1;

/// <summary>Changes the meshes of a vehicle, and puts them and their bones into a finished model.</summary>
internal sealed partial class SourceModelBuilder
{
	/// <summary>
	/// The triangles of a vehicle that have the same material. The first bone index of a vertex is the bone that it goes with.
	/// </summary>
	private sealed record VehicleMesh( Material Material, SkinnedVertex[] Vertices, int[] Indices )
	{
		/// <summary>
		/// The triangles whose first corner is wanted. As a whole island goes with one bone, that is all of an island or nothing of it.
		/// </summary>
		public VehicleMesh Filter( Func<SkinnedVertex, bool> isKept )
		{
			var newIndices = new Dictionary<int, int>();
			var kept = new List<int>();
			for ( var corner = 0; corner < Indices.Length; corner += 3 )
			{
				if ( !isKept( Vertices[Indices[corner]] ) ) continue;
				for ( var i = corner; i < corner + 3; i++ )
				{
					if ( !newIndices.TryGetValue( Indices[i], out var newIndex ) )
						newIndices.Add( Indices[i], newIndex = newIndices.Count );
					kept.Add( newIndex );
				}
			}
			var vertices = new SkinnedVertex[newIndices.Count];
			foreach ( var (from, to) in newIndices ) vertices[to] = Vertices[from];
			return this with { Vertices = vertices, Indices = kept.ToArray() };
		}
	}

	/// <summary>What goes with the body's bone, which is the first one.</summary>
	private static List<VehicleMesh> KeepBody( List<VehicleMesh> meshes ) =>
		[.. meshes.Select( mesh => mesh.Filter( vertex => vertex.blendIndices.r == 0 ) )
			.Where( mesh => mesh.Indices.Length > 0 )
			.Select( ResetToBodyBone )];

	/// <summary>What goes with any other bone than the body's.</summary>
	private static List<VehicleMesh> RemoveBody( List<VehicleMesh> meshes ) =>
		[.. meshes.Select( mesh => mesh.Filter( vertex => vertex.blendIndices.r != 0 ) ).Where( mesh => mesh.Indices.Length > 0 )];

	/// <summary>
	/// Gives all corners to the body's bone. Triangles are filtered by their first corner, so one at the edge of a wheel can keep corners
	/// that were given to the wheel. Those would follow whichever of the body's own bones has that index, and sweep through the vehicle.
	/// </summary>
	private static VehicleMesh ResetToBodyBone( VehicleMesh mesh ) =>
		mesh with { Vertices = [.. mesh.Vertices.Select( vertex => vertex with { blendIndices = default } )] };

	/// <summary>Adds a second side to what goes with a bone, so that it can be seen from behind too.</summary>
	private static VehicleMesh AddBackFaces( VehicleMesh mesh, byte bone )
	{
		var back = mesh.Filter( vertex => vertex.blendIndices.r == bone );
		if ( back.Indices.Length == 0 ) return mesh;
		var vertices = back.Vertices.Select( vertex => vertex with
		{
			normal = -vertex.normal,
			tangent = new Vector4( vertex.tangent.x, vertex.tangent.y, vertex.tangent.z, -vertex.tangent.w )
		} );
		// Reversed winding, with indices that start after the mesh's own vertices.
		var indices = back.Indices.Reverse().Select( index => index + mesh.Vertices.Length );
		return mesh with { Vertices = [.. mesh.Vertices, .. vertices], Indices = [.. mesh.Indices, .. indices] };
	}

	/// <summary>The box around all vertices.</summary>
	private static BBox ComputeBounds( List<VehicleMesh> meshes ) =>
		BBox.FromPoints( meshes.SelectMany( mesh => mesh.Vertices ).Select( vertex => vertex.position ) );

	/// <summary>Rotates a tangent. Its w says which way the texture is mirrored, and stays.</summary>
	private static Vector4 RotateTangent( Rotation turn, Vector4 tangent ) =>
		new( turn * new Vector3( tangent.x, tangent.y, tangent.z ), tangent.w );

	/// <summary>Rotates a vertex about a point.</summary>
	private static void RotateVertex( ref SkinnedVertex vertex, Vector3 center, Rotation turn )
	{
		vertex.position = center + turn * (vertex.position - center);
		vertex.normal = turn * vertex.normal;
		vertex.tangent = RotateTangent( turn, vertex.tangent );
	}

	/// <summary>Rotates what goes with some bones about a point.</summary>
	/// <param name="isRotatedBone">Says whether what goes with a bone is rotated, by the bone's index.</param>
	private static void RotateParts( List<VehicleMesh> meshes, Vector3 center, Rotation turn, Func<byte, bool> isRotatedBone )
	{
		foreach ( var (_, vertices, _) in meshes )
			for ( var v = 0; v < vertices.Length; v++ )
				if ( isRotatedBone( vertices[v].blendIndices.r ) ) RotateVertex( ref vertices[v], center, turn );
	}

	/// <summary>Weights of a vertex between its two bones.</summary>
	/// <param name="share">Weight of the first bone, from 0 to 1. The second one gets the rest.</param>
	private static Color32 CreateBlendWeights( float share )
	{
		var first = (byte)(share.Clamp( 0, 1 ) * 255);
		return new( first, (byte)(255 - first), 0, 0 );
	}

	private static byte IndexOfBone( VehicleShape.Bone[] bones, string name ) => (byte)Array.FindIndex( bones, bone => bone.Name == name );

	/// <summary>
	/// Adds the bones to a model. The engine takes a model to be no bigger than the space between its bones, and leaves all of it out when
	/// that space isn't in view. So the large parts get one more bone at each corner of the box around them.
	/// </summary>
	/// <param name="large">Names of the bones with large parts.</param>
	private static void AddBones( ModelBuilder builder, VehicleShape.Bone[] bones, List<VehicleMesh> meshes, params string[] large )
	{
		var all = bones
			.Select( bone => new ModelBuilder.Bone( bone.Name, bone.Parent, bone.Rest.Position, bone.Rest.Rotation ) )
			.ToList();
		foreach ( var part in large )
		{
			var index = Array.FindIndex( bones, bone => bone.Name == part );
			var points = meshes.SelectMany( mesh => mesh.Vertices )
				.Where( vertex => vertex.blendIndices.r == index )
				.Select( vertex => vertex.position )
				.ToArray();
			if ( points.Length == 0 ) continue;
			all.AddRange( BBox.FromPoints( points ).Corners.Select( ( corner, i ) =>
				new ModelBuilder.Bone( $"{part}_corner_{i + 1}", part, corner, Rotation.Identity ) ) );
		}
		builder.AddBones( all.ToArray() );
	}

	/// <summary>
	/// Bottom of the view bounds of something that dips. It doesn't go below the ground, because whatever puts the thing down raises it by
	/// as much as its bounds reach below that.
	/// </summary>
	/// <param name="lowest">The lowest point at rest.</param>
	/// <param name="dip">How far the thing can dip from there.</param>
	private static float GetLowestBound( float lowest, float dip ) => MathF.Max( lowest - dip, MathF.Min( lowest, 0 ) );

	/// <summary>The box that something reaches as it turns about an upright axis.</summary>
	private static BBox ComputeTurningBounds( Vector3 axis, float reach, float bottom, float top ) =>
		new( new Vector3( axis.x - reach, axis.y - reach, bottom ), new Vector3( axis.x + reach, axis.y + reach, top ) );

	/// <summary>Adds the meshes to a model.</summary>
	/// <param name="bounds">Where the model can be while it moves. The engine draws it when any of this is in view.</param>
	private static void AddDrawnMeshes( ModelBuilder builder, List<VehicleMesh> meshes, BBox bounds )
	{
		foreach ( var (material, vertices, indices) in meshes )
		{
			var mesh = new Mesh( material ) { Bounds = bounds };
			mesh.CreateVertexBuffer<SkinnedVertex>( vertices.Length, vertices );
			mesh.CreateIndexBuffer( indices.Length, indices );
			builder.AddMesh( mesh );
		}
		builder.WithViewBounds( bounds );
	}

	/// <summary>Adds the triangles that a click in the editor hits.</summary>
	private static void AddTraceMeshes( ModelBuilder builder, List<VehicleMesh> meshes )
	{
		foreach ( var (_, vertices, indices) in meshes )
			builder.AddTraceMesh( vertices.Select( vertex => vertex.position ).ToArray(), indices );
	}
}
