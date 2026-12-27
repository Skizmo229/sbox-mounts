using System;

namespace Source1;

// Reads the meshes of a model in a pose, for a model that doesn't move. The result has a single bone, so all vertices are moved to where
// the model's own bones would put them.
internal sealed partial class SourceModelBuilder
{
	/// <param name="Skinning">How each of the model's own bones moves its vertices.</param>
	/// <param name="Points">Gets the positions of all vertices.</param>
	private readonly record struct PosedModel( MdlFile Mdl, VtxFile Vtx, VertexTransform[] Skinning, MaterialSlots Materials, int Skin,
		List<Vector3> Points );

	/// <summary>Reads all meshes of a model's most detailed LOD.</summary>
	/// <param name="bones">Where the model's own bones are in this pose.</param>
	/// <param name="chooseVariant">Returns which choice of a bodygroup to take, by its name.</param>
	/// <param name="points">Gets the positions of all vertices.</param>
	private List<Mesh> ReadPosedMeshes( SourceModel source, Transform[] bones, int skin, Func<string, int> chooseVariant,
		List<Vector3> points )
	{
		var (mdl, vtx, _) = source.Source;
		var result = new List<Mesh>();
		if ( vtx is null ) return result;
		var model = new PosedModel( mdl, vtx, GetPoseSkinning( mdl, bones ), new MaterialSlots( this, mdl, vtx ), skin, points );
		for ( var part = 0; part < mdl.BodyPartCount; part++ )
		{
			var choices = mdl.GetBodyPart( part ).NumModels;
			if ( choices == 0 ) continue;
			var chosen = Math.Clamp( chooseVariant( mdl.GetBodyPartName( part ) ), 0, choices - 1 );
			var meshCount = mdl.GetModel( part, chosen ).NumMeshes;
			for ( var i = 0; i < meshCount; i++ )
				if ( ReadPosedMesh( model, part, chosen, i ) is { } mesh ) result.Add( mesh );
		}
		return result;
	}

	/// <summary>How each bone moves its vertices from where the file has them to a pose.</summary>
	private static VertexTransform[] GetPoseSkinning( MdlFile mdl, Transform[] bones )
	{
		var skinning = new VertexTransform[bones.Length];
		for ( var i = 0; i < bones.Length; i++ )
		{
			var matrix = mdl.Bones[i].PoseToBone;
			var bone = bones[i];
			skinning[i] = new VertexTransform(
				bone.Rotation * new Vector3( matrix.M11, matrix.M21, matrix.M31 ),
				bone.Rotation * new Vector3( matrix.M12, matrix.M22, matrix.M32 ),
				bone.Rotation * new Vector3( matrix.M13, matrix.M23, matrix.M33 ),
				bone.PointToWorld( new Vector3( matrix.M14, matrix.M24, matrix.M34 ) ) );
		}
		return skinning;
	}

	/// <summary>Null for a mesh without triangles.</summary>
	private static Mesh ReadPosedMesh( in PosedModel model, int part, int choice, int index )
	{
		var (mdl, vtx, skinning, materials, skin, points) = model;
		var mesh = mdl.GetMesh( part, choice, index );
		if ( mesh.NumVertices == 0 ) return null;
		var indices = new int[vtx.GetIndexCount( part, choice, 0, index )];
		if ( indices.Length < 3 ) return null;
		vtx.GetIndices( part, choice, 0, index, indices );
		// The engine wants the corners of a triangle in the opposite order.
		for ( var corner = 0; corner < indices.Length; corner += 3 )
			(indices[corner + 1], indices[corner + 2]) = (indices[corner + 2], indices[corner + 1]);

		var sourceVertices = vtx.GetVertices( part, choice, 0, index );
		var tangents = vtx.GetTangents( part, choice, 0, index );
		var vertices = new SkinnedVertex[sourceVertices.Length];
		var vertexTransforms = new VertexTransform[sourceVertices.Length];
		for ( var v = 0; v < vertices.Length; v++ )
		{
			// All weight is on bone 0.
			vertices[v] = new SkinnedVertex( sourceVertices[v].Position, sourceVertices[v].Normal, tangents.IsEmpty ? default : tangents[v],
				new Vector2( sourceVertices[v].TexCoordX, sourceVertices[v].TexCoordY ), default, new Color32( 255, 0, 0, 0 ) );
			vertexTransforms[v] = GetVertexTransform( sourceVertices[v].BoneWeights, skinning );
			points.Add( vertexTransforms[v].Point( sourceVertices[v].Position ) );
		}

		var slot = FindSkinSlot( mdl, mesh.Material, skin );
		var posedMesh = new Mesh( materials.Get( slot, 0 ) );
		const int EyeMesh = 1;
		if ( mesh.MaterialType == EyeMesh )
		{
			var eye = mdl.GetEyeball( part, choice, mesh.MaterialParam );
			var eyeIndex = mdl.GetModel( part, choice ).EyeBallIndex + mesh.MaterialParam;
			var eyes = CreateEyeVertices( vertices, eye, mdl.Bones[eye.Bone].PoseToBone, eyeIndex, vertexTransforms );
			posedMesh.CreateVertexBuffer<EyeVertex>( eyes.Length, eyes );
		}
		else if ( materials.UsesShader( slot, 0, "shaders/source1/teeth.shader" ) )
		{
			var teeth = CreateTeethVertices( vertices, mdl, vertexTransforms, skinning );
			posedMesh.CreateVertexBuffer<TeethVertex>( teeth.Length, teeth );
		}
		else
		{
			for ( var v = 0; v < vertices.Length; v++ ) vertices[v] = TransformVertex( vertices[v], vertexTransforms[v] );
			posedMesh.CreateVertexBuffer<SkinnedVertex>( vertices.Length, vertices );
		}
		posedMesh.CreateIndexBuffer( indices.Length, indices );
		return posedMesh;
	}

	/// <summary>
	/// <see cref="MaterialSlots"/> goes by the model's first skin, so this finds the slot that has the same material there.
	/// </summary>
	private static int FindSkinSlot( MdlFile mdl, int slot, int skin )
	{
		if ( skin <= 0 || skin >= mdl.SkinFamilyCount ) return slot;
		var material = mdl.GetSkinMaterial( slot, skin );
		return Enumerable.Range( 0, mdl.SkinReferenceCount )
			.FirstOrDefault( other => mdl.GetSkinMaterial( other, 0 ) == material, slot );
	}
}
