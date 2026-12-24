using System;

namespace Source1;

// Models that don't move, made of one or more of the game's models in a pose. The spawn menu's pictures and the crates of weapons use them.
internal sealed partial class SourceModelBuilder
{
	/// <summary>
	/// Where the bones are in the finished model of a file. Some files have the model turned, and only their first animation sets it right.
	/// </summary>
	/// <param name="place">Where the model's origin goes.</param>
	private static Transform[] RestPose( SourceModel source, Transform place )
	{
		if ( source.ReferencePose is null && source.Heading is { } turn ) place = place.ToWorld( new Transform( Vector3.Zero, turn ) );
		return [.. GetBoneTransforms( source.Source.Mdl, source.ReferencePose ).Select( bone => place.ToWorld( bone ) )];
	}

	/// <summary>Makes one model of meshes that don't move.</summary>
	/// <param name="space">
	/// The box around everything in the meshes. The engine also counts the model's origin as a part of the model.
	/// </param>
	internal static Model Create( ModelBuilder builder, List<Mesh> meshes, BBox space )
	{
		// The engine takes a model to be no bigger than the space between its bones, and draws none of it when that space isn't in
		// view. So the box's corners get bones too.
		builder.AddBones( [new( "root", null, Vector3.Zero, Rotation.Identity ),
			.. space.Corners.Select( ( corner, i ) =>
				new ModelBuilder.Bone( $"corner_{i + 1}", "root", corner, Rotation.Identity ) )] );
		foreach ( var mesh in meshes )
		{
			mesh.Bounds = space;
			builder.AddMesh( mesh );
		}
		builder.WithViewBounds( space );
		return builder.Create();
	}

	/// <summary>Makes a flat card with an SVG picture on it.</summary>
	/// <param name="file">The path of the picture in the game's content.</param>
	/// <param name="name">The path of the model that the card is for. The card's texture and material are named after it.</param>
	/// <param name="corners">The upper left, lower left, lower right and upper right corner.</param>
	/// <param name="view">The way that the camera of the picture looks.</param>
	internal static Mesh CreateCard( SourceGameMount mount, string file, string name, Vector3[] corners, Rotation view )
	{
		var material = Material.Create( $"{name}.vmat", "shaders/source1/unlitgeneric.shader", anonymous: false );
		material.SetFeature( "F_ALPHA_TEST", 1 );
		material.SetFeature( "F_RENDER_BACKFACES", 1 );
		material.Set( "g_tColor", VectorIconLoader.Draw( mount, file, $"{name}.vtex" ) );

		Vector2[] places = [new( 0, 0 ), new( 0, 1 ), new( 1, 1 ), new( 1, 0 )];
		// All of the card hangs on the model's first bone.
		SkinnedVertex[] vertices = [.. corners.Select( ( corner, i ) =>
			new SkinnedVertex( corner, view.Backward, new Vector4( view.Right, 1 ), places[i], default, new Color32( 255, 0, 0, 0 ) ) )];
		int[] indices = [0, 1, 2, 2, 3, 0];
		var mesh = new Mesh( material ) { Bounds = BBox.FromPoints( corners ) };
		mesh.CreateVertexBuffer<SkinnedVertex>( vertices.Length, vertices );
		mesh.CreateIndexBuffer( indices.Length, indices );
		return mesh;
	}

	/// <summary>
	/// Reads the meshes of a model's most detailed form in a pose. They hang on the one bone that the finished model has, so their
	/// vertices are moved to where the model's own bones would put them.
	/// </summary>
	/// <param name="bones">Where the model's own bones are in this pose.</param>
	/// <param name="skin">The number of the model's skin.</param>
	/// <param name="choice">Says which choice of a part to take, by the part's name.</param>
	/// <param name="points">The places of all vertices are added to this.</param>
	private List<Mesh> ReadPosed( SourceModel source, Transform[] bones, int skin, Func<string, int> choice, List<Vector3> points )
	{
		var (mdl, vtx, _) = source.Source;
		var result = new List<Mesh>();
		if ( vtx is null ) return result;
		var skinning = GetPoseSkinning( mdl, bones );
		var materials = new MaterialSlots( this, mdl, vtx );
		for ( var part = 0; part < mdl.BodyPartCount; part++ )
		{
			var choices = mdl.GetBodyPart( part ).NumModels;
			if ( choices == 0 ) continue;
			var chosen = Math.Clamp( choice( mdl.GetBodyPartName( part ) ), 0, choices - 1 );
			var meshCount = mdl.GetModel( part, chosen ).NumMeshes;
			for ( var i = 0; i < meshCount; i++ )
				if ( ReadPosedMesh( mdl, vtx, (part, chosen, i), skinning, materials, skin, points ) is { } mesh ) result.Add( mesh );
		}
		return result;
	}

	/// <summary>How each bone moves the vertices that hang on it, from where the model file has them to a pose.</summary>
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

	/// <summary>Reads one mesh in a pose, or null if it has no triangles.</summary>
	private static Mesh ReadPosedMesh( MdlFile mdl, VtxFile vtx, (int Part, int Choice, int Mesh) place, VertexTransform[] skinning,
		MaterialSlots materials, int skin, List<Vector3> points )
	{
		var (part, choice, index) = place;
		var mesh = mdl.GetMesh( part, choice, index );
		if ( mesh.NumVertices == 0 ) return null;
		var indices = new int[vtx.GetIndexCount( part, choice, 0, index )];
		if ( indices.Length < 3 ) return null;
		vtx.GetIndices( part, choice, 0, index, indices );
		// The engine wants the corners of a triangle the other way around.
		for ( var corner = 0; corner < indices.Length; corner += 3 )
			(indices[corner + 1], indices[corner + 2]) = (indices[corner + 2], indices[corner + 1]);

		var from = vtx.GetVertices( part, choice, 0, index );
		var tangents = vtx.GetTangents( part, choice, 0, index );
		var vertices = new SkinnedVertex[from.Length];
		var moves = new VertexTransform[from.Length];
		for ( var v = 0; v < vertices.Length; v++ )
		{
			// Every vertex hangs on the finished model's one bone.
			vertices[v] = new SkinnedVertex( from[v].Position, from[v].Normal, tangents.IsEmpty ? default : tangents[v],
				new Vector2( from[v].TexCoordX, from[v].TexCoordY ), default, new Color32( 255, 0, 0, 0 ) );
			moves[v] = GetVertexTransform( from[v].BoneWeights, skinning );
			points.Add( moves[v].Point( from[v].Position ) );
		}

		var slot = InSkin( mdl, mesh.Material, skin );
		var made = new Mesh( materials.Get( slot, 0 ) );
		const int eyeMesh = 1;
		if ( mesh.MaterialType == eyeMesh )
		{
			var eye = mdl.GetEyeball( part, choice, mesh.MaterialParam );
			var eyeIndex = mdl.GetModel( part, choice ).EyeBallIndex + mesh.MaterialParam;
			var eyes = CreateEyeVertices( vertices, eye, mdl.Bones[eye.Bone].PoseToBone, eyeIndex, moves );
			made.CreateVertexBuffer<EyeVertex>( eyes.Length, eyes );
		}
		else if ( materials.UsesShader( slot, 0, "shaders/source1/teeth.shader" ) )
		{
			var teeth = CreateTeethVertices( vertices, mdl, moves, skinning );
			made.CreateVertexBuffer<TeethVertex>( teeth.Length, teeth );
		}
		else
		{
			for ( var v = 0; v < vertices.Length; v++ ) vertices[v] = TransformVertex( vertices[v], moves[v] );
			made.CreateVertexBuffer<SkinnedVertex>( vertices.Length, vertices );
		}
		made.CreateIndexBuffer( indices.Length, indices );
		return made;
	}

	/// <summary>
	/// Finds the slot that has the same material in the model's first skin as the given slot has in the given skin, because
	/// <see cref="MaterialSlots"/> goes by the first skin.
	/// </summary>
	private static int InSkin( MdlFile mdl, int slot, int skin )
	{
		if ( skin <= 0 || skin >= mdl.SkinFamilyCount ) return slot;
		var material = mdl.GetSkinMaterial( slot, skin );
		return Enumerable.Range( 0, mdl.SkinReferenceCount )
			.FirstOrDefault( other => mdl.GetSkinMaterial( other, 0 ) == material, slot );
	}
}

internal sealed partial class SourceModel
{
	/// <summary>How far the finished model is turned from how the file has it, or null for not at all.</summary>
	internal Rotation? Heading => bindHeading;
}
