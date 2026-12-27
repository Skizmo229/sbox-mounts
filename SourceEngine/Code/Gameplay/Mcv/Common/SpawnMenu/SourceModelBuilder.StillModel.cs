using System;

namespace Source1;

// Models that don't move, made of one or more of the game's models in a pose, for the spawn menu's pictures and the crates of weapons.
internal sealed partial class SourceModelBuilder
{
	/// <summary>
	/// The bones of a model that stands as imported. Some files have the model turned, and only their first animation sets it right.
	/// </summary>
	/// <param name="origin">Where the model's origin goes.</param>
	private static Transform[] GetRestPose( SourceModel source, Transform origin )
	{
		if ( source.ReferencePose is null && source.Heading is { } heading )
			origin = origin.ToWorld( new Transform( Vector3.Zero, heading ) );
		return [.. GetBoneTransforms( source.Source.Mdl, source.ReferencePose ).Select( bone => origin.ToWorld( bone ) )];
	}

	/// <summary>With each bone relative to its parent. Null if the model has no such animation.</summary>
	private static Transform[] ReadFirstFrame( SourceModel source, string animation )
	{
		var clip = source.Animations?.Clips.FirstOrDefault( clip => clip.Name.Equals( animation, StringComparison.OrdinalIgnoreCase ) );
		// Behind the model's own bones, a frame has those that the animation places the feet with.
		return clip?.ReadFrames().Frames is [var frame, ..] ? frame[..source.Source.Mdl.Bones.Length] : null;
	}

	/// <param name="space">The model's bounds, which thin things such as a rifle may stick out of.</param>
	internal static Model CreateStillModel( ModelBuilder builder, List<Mesh> meshes, BBox space )
	{
		// The engine culls a model by the space between its bones, whatever its meshes' bounds. So the corners of the bounds get bones too.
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
	/// <param name="file">The picture's path in the game's content.</param>
	/// <param name="name">The model that the card is for. The card's texture and material are named after it.</param>
	/// <param name="corners">The upper left, lower left, lower right and upper right corner.</param>
	/// <param name="view">The way that the picture's camera looks.</param>
	internal static Mesh CreateCard( SourceGameMount mount, string file, string name, Vector3[] corners, Rotation view )
	{
		var material = Material.Create( $"{name}.vmat", "shaders/source1/unlitgeneric.shader", anonymous: false );
		material.SetFeature( "F_ALPHA_TEST", 1 );
		material.SetFeature( "F_RENDER_BACKFACES", 1 );
		material.Set( "g_tColor", VectorIconLoader.Rasterize( mount, file, $"{name}.vtex" ) );

		Vector2[] uvs = [new( 0, 0 ), new( 0, 1 ), new( 1, 1 ), new( 1, 0 )];
		// All weight is on bone 0.
		SkinnedVertex[] vertices = [.. corners.Select( ( corner, i ) =>
			new SkinnedVertex( corner, view.Backward, new Vector4( view.Right, 1 ), uvs[i], default, new Color32( 255, 0, 0, 0 ) ) )];
		int[] indices = [0, 1, 2, 2, 3, 0];
		var mesh = new Mesh( material ) { Bounds = BBox.FromPoints( corners ) };
		mesh.CreateVertexBuffer<SkinnedVertex>( vertices.Length, vertices );
		mesh.CreateIndexBuffer( indices.Length, indices );
		return mesh;
	}
}

internal sealed partial class SourceModel
{
	/// <summary>How far the finished model is turned from how its file has it, or null.</summary>
	internal Rotation? Heading => bindHeading;
}
