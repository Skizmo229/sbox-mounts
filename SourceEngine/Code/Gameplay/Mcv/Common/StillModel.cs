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

	/// <summary>
	/// The first frame of one of the model's animations, with each bone in the space of its parent. Null if there is no such animation.
	/// </summary>
	private static Transform[] FirstFrame( SourceModel source, string animation )
	{
		var clip = source.Animations?.Clips.FirstOrDefault( clip => clip.Name.Equals( animation, StringComparison.OrdinalIgnoreCase ) );
		// A frame has the model's own bones first, and behind those some that the animation places the feet with, which aren't needed here.
		return clip?.ReadFrames().Frames is [var frame, ..] ? frame[..source.Source.Mdl.Bones.Length] : null;
	}

	/// <summary>
	/// The middle of a body in the spawn menu's picture, by where most of its outline is. The menu by itself only goes by how far a
	/// body reaches to each side, and a rifle would push the soldier behind it out of the middle.
	/// </summary>
	/// <param name="points">The places of the vertices.</param>
	/// <param name="yaw">Which way the picture's camera looks, in degrees.</param>
	private static Vector3 Middle( List<Vector3> points, float yaw )
	{
		var space = BBox.FromPoints( points );
		var right = Rotation.FromYaw( yaw ).Right;
		// The outline, cut into flat rows. Each reaches from its leftmost vertex to its rightmost one.
		const int count = 32;
		var rows = Enumerable.Repeat( (From: float.MaxValue, To: float.MinValue), count ).ToArray();
		foreach ( var point in points )
		{
			ref var row = ref rows[Math.Clamp( (int)((point.z - space.Mins.z) / space.Size.z * count), 0, count - 1 )];
			var side = point.Dot( right );
			row = (Math.Min( row.From, side ), Math.Max( row.To, side ));
		}
		float width = 0, moment = 0;
		foreach ( var (from, to) in rows )
		{
			if ( to <= from ) continue;
			width += to - from;
			moment += (to - from) * (from + to) / 2;
		}
		var center = space.Center;
		return width > 0 ? center + right * (moment / width - center.Dot( right )) : center;
	}

	/// <summary>
	/// The box around a person or an animal who faces ahead. The spawn menu has the middle of the box in the middle of its picture.
	/// </summary>
	/// <param name="space">What has to be in the box.</param>
	/// <param name="middle">What is to be in the middle from left to right. The height doesn't matter.</param>
	private static BBox StandingSpace( BBox space, Vector3 middle )
	{
		// They stand on their own feet, even if the soles reach a little below them. A fish is as far below its origin as above it.
		if ( space.Mins.z > space.Size.z * -0.1f ) space.Mins.z = 0;
		// The menu also counts the box that they move in, which is wider than a person with their arms down. It mustn't stick out here.
		var least = space.Size.z * 0.3f;
		var length = Math.Max( Math.Max( space.Maxs.x - middle.x, middle.x - space.Mins.x ), least );
		// The menu turns a model that is longer than it is wide, and they would face sideways.
		var width = Math.Max( Math.Max( space.Maxs.y - middle.y, middle.y - space.Mins.y ), length + 1 );
		return new( new Vector3( middle.x - length, middle.y - width, space.Mins.z ),
			new Vector3( middle.x + length, middle.y + width, space.Maxs.z ) );
	}

	/// <summary>Makes one model of meshes that don't move.</summary>
	/// <param name="space">
	/// The box around the model, which thin things such as a rifle may stick out of. The engine also counts the model's origin.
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
