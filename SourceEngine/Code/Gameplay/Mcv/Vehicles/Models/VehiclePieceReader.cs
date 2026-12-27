using System;
using Source1.Mcv;

namespace Source1;

/// <summary>Reads the game's models that a vehicle is made of, each at its place on the vehicle.</summary>
internal sealed partial class SourceModelBuilder
{
	/// <summary>Reads one of the vehicle's pieces, without what the piece excludes.</summary>
	/// <returns>The game's model, its place on the vehicle, and its meshes at that place.</returns>
	private static (SourceModel Source, Transform Place, List<VehicleMesh> Meshes) ReadPiece(
		SourceGameMount mount, VehicleShape shape, VehicleShape.Piece piece )
	{
		var source = mount.ReadSourceModel( piece.Path );
		var place = GetPieceTransform( source, shape, piece );
		var meshes = new SourceModelBuilder( mount, piece.Path ).ReadVehicleMeshes( source, place, piece );
		var omitted = piece == shape.Pieces[0] ? [.. shape.ExcludedBoxes, .. piece.ExcludedBoxes ?? []] : piece.ExcludedBoxes ?? [];
		if ( omitted.Length > 0 || piece.IncludedBoxes is not null )
		{
			bool IsLeftOut( BBox part ) =>
				omitted.Any( box => box.Contains( part ) ) || piece.IncludedBoxes?.Any( box => box.Contains( part ) ) == false;
			SkinIslands( meshes, part => IsLeftOut( part ) ? (byte)1 : (byte)0 );
			meshes = KeepBody( meshes );
		}
		return (source, place, meshes);
	}

	/// <summary>Where a piece goes on the vehicle, from the space of its file.</summary>
	private static Transform GetPieceTransform( SourceModel source, VehicleShape shape, VehicleShape.Piece piece )
	{
		// Positions in the tables were measured in the model's file, without the turn that the loader gives a model that is used as it is.
		if ( piece.Position is { } at )
			return new Transform( at, piece.Orientation?.ToRotation() ?? Rotation.FromYaw( piece.Yaw ), piece.Scale ?? Vector3.One );
		return new Transform( shape.Offset, Rotation.FromYaw( shape.Yaw + piece.Yaw ) ).ToWorld( GetRootBoneTransform( source ) );
	}

	/// <summary>
	/// How the model's first bone places it. Glass needs this: it is a physics prop, with a bone that can turn and move all of it.
	/// </summary>
	private static Transform GetRootBoneTransform( SourceModel source )
	{
		if ( source.ReferencePose is not [var bone, ..] ) return new( Vector3.Zero, source.BindHeading ?? Rotation.Identity );
		var bindPose = source.Source.Mdl.Bones[0].PoseToBone;
		return bone.ToWorld( new Transform(
			new Vector3( bindPose.M14, bindPose.M24, bindPose.M34 ),
			Rotation.LookAt(
				new Vector3( bindPose.M11, bindPose.M21, bindPose.M31 ),
				new Vector3( bindPose.M13, bindPose.M23, bindPose.M33 ) ) ) );
	}

	/// <summary>
	/// Reads the closest level of detail of a model, with every bodygroup at its first choice. In the result, the second bone index of a
	/// vertex is the number of the belt's round that it is part of, counted from 1, or 0 for none.
	/// </summary>
	private List<VehicleMesh> ReadVehicleMeshes( SourceModel source, Transform place, VehicleShape.Piece piece )
	{
		var (mdl, vtx, _) = source.Source;
		var only = piece.IncludedBones?.Select( bone => FindSourceBone( mdl, bone, piece.Path ) ).ToHashSet();
		var belt = piece.BeltBones?.Select( bone => FindSourceBone( mdl, bone, piece.Path ) ).ToList();
		Color32 GetMarks( int bone ) => new(
			(byte)(only is null || only.Contains( bone ) ? 0 : 1),
			(byte)((belt?.IndexOf( bone ) ?? -1) + 1),
			0,
			0 );
		bool IsLeftOut( int material ) => piece.ExcludedMaterial is not null
			&& System.IO.Path.GetFileNameWithoutExtension( mdl.GetMaterialName( mdl.GetSkinMaterial( material, 0 ) ) )
				.Equals( piece.ExcludedMaterial, StringComparison.OrdinalIgnoreCase );

		var materials = new MaterialSlots( this, mdl, vtx );
		var meshes = new List<VehicleMesh>();
		for ( var part = 0; part < mdl.BodyPartCount; part++ )
		{
			if ( mdl.GetBodyPart( part ).NumModels == 0 ) continue;
			for ( var i = 0; i < mdl.GetModel( part, 0 ).NumMeshes; i++ )
			{
				var mesh = mdl.GetMesh( part, 0, i );
				if ( mesh.NumVertices == 0 || IsLeftOut( mesh.Material ) ) continue;
				if ( ReadIndices( vtx, part, i ) is not { } indices ) continue;
				var vertices = ReadVertices( vtx, part, i, place, GetMarks );
				var read = new VehicleMesh( materials.Get( mesh.Material, 0 ), vertices, indices );
				if ( only is not null ) read = read.Filter( vertex => vertex.blendIndices.r == 0 );
				if ( read.Indices.Length > 0 ) meshes.Add( read );
			}
		}
		return meshes;
	}

	/// <summary>Index of a model's bone by its name.</summary>
	private static int FindSourceBone( MdlFile mdl, string bone, string path )
	{
		for ( var i = 0; i < mdl.BoneCount; i++ )
			if ( string.Equals( mdl.GetBoneName( i ), bone, StringComparison.OrdinalIgnoreCase ) ) return i;
		throw new InvalidDataException( $"{path} has no bone {bone}." );
	}

	/// <summary>The corners of a mesh's triangles, in the opposite winding order to the game's. Null if it has none.</summary>
	private static int[] ReadIndices( VtxFile vtx, int bodyPart, int mesh )
	{
		var indices = new int[vtx.GetIndexCount( bodyPart, 0, 0, mesh )];
		if ( indices.Length < 3 ) return null;
		vtx.GetIndices( bodyPart, 0, 0, mesh, indices );
		for ( var corner = 0; corner < indices.Length; corner += 3 )
			(indices[corner + 1], indices[corner + 2]) = (indices[corner + 2], indices[corner + 1]);
		return indices;
	}

	/// <summary>The vertices of a mesh at their place on the vehicle.</summary>
	/// <param name="getMarks">Says which bone indices a vertex gets, by its bone in the game's model.</param>
	private static SkinnedVertex[] ReadVertices( VtxFile vtx, int bodyPart, int mesh, Transform place, Func<int, Color32> getMarks )
	{
		var from = vtx.GetVertices( bodyPart, 0, 0, mesh );
		var tangents = vtx.GetTangents( bodyPart, 0, 0, mesh );
		var vertices = new SkinnedVertex[from.Length];
		for ( var v = 0; v < vertices.Length; v++ )
		{
			var tangent = tangents.IsEmpty ? default : tangents[v];
			vertices[v] = new SkinnedVertex(
				place.PointToWorld( from[v].Position ),
				place.Rotation * from[v].Normal,
				RotateTangent( place.Rotation, tangent ),
				new Vector2( from[v].TexCoordX, from[v].TexCoordY ),
				getMarks( from[v].BoneWeights.Bone0 ),
				new Color32( 255, 0, 0, 0 ) );
		}
		return vertices;
	}

	/// <summary>Reads models that go with one bone, such as added guns. The rounds on their belts have bones of their own.</summary>
	/// <param name="bone">Index of the bone that they go with.</param>
	/// <param name="bones">All bones, to find those of the belts in. Without them, the rounds go with the rest.</param>
	private static IEnumerable<VehicleMesh> ReadAddedPieces(
		SourceGameMount mount, VehicleShape shape, VehicleShape.Piece[] pieces, byte bone, VehicleShape.Bone[] bones = null )
	{
		for ( var i = 0; i < pieces.Length; i++ )
		{
			var firstRound = pieces[i].BeltBones is null || bones is null ? 0
				: Array.FindIndex( bones, other => other.Name == VehicleShape.GetBeltBoneName( i, 0 ) );
			// Reads the clip that moves the belt ahead of time.
			if ( firstRound > 0 ) FiringClip.Load( mount, pieces[i].Path, pieces[i].BeltBones );
			SkinnedVertex Skinned( SkinnedVertex vertex )
			{
				var isRound = firstRound > 0 && vertex.blendIndices.g > 0;
				vertex.blendIndices = new Color32( isRound ? (byte)(firstRound + vertex.blendIndices.g - 1) : bone, 0, 0, 0 );
				return vertex;
			}
			foreach ( var mesh in ReadPiece( mount, shape, pieces[i] ).Meshes )
				yield return mesh with { Vertices = [.. mesh.Vertices.Select( Skinned )] };
		}
	}
}
