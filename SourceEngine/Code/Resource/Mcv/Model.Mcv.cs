using System;

namespace Source1;

internal sealed partial class SourceModel
{
	internal Rotation? BindHeading => bindHeading;
	/// <summary>Its clips, when it was read with them.</summary>
	internal MdlFile.ImportedAnimations Animations => animations;
}

internal sealed partial class SourceModelBuilder
{
	private void PrepareFace( MdlFile mdl, VtxFile vtx, Transform[] boneTransforms )
	{
		BorrowFaceShapes( mdl, vtx );
		_eyeBones = vtx is null ? null : PlanEyeBones( mdl, boneTransforms );
	}

	/// <summary>The engine names a bodygroup choice after its meshes.</summary>
	private Mesh CreateMesh( Material material, MdlFile mdl, int part, int choice ) =>
		Host.BodyGroupChoiceTitle( FullPath, mdl.GetBodyPartName( part ), choice, mdl.GetBodyPart( part ).NumModels ) is { Length: > 0 } name
			? new Mesh( name, material ) : new Mesh( material );

	/// <summary>Bones added at the eyeballs' centres for <see cref="SourceGameMount.HasEyeBones"/>, by eyeball.</summary>
	private EyeBone[] _eyeBones;

	private readonly record struct EyeBone( string Name, int Index, string Parent, Transform Bind );

	/// <summary>
	/// For a mount that wants them, eye_L and eye_R for a model with two eyeballs, placed at their centres and turned as the bone
	/// they hang from, so that they change nothing until something turns them. Source characters face +x: the left eye is further along +y.
	/// </summary>
	private EyeBone[] PlanEyeBones( MdlFile mdl, Transform[] boneTransforms )
	{
		if ( !Host.HasEyeBones || mdl.TotalVertices == 0 ) return null;
		var eyes = new List<(int Index, MdlFile.StudioEyeball Eye)>();
		for ( var part = 0; part < mdl.BodyPartCount; part++ )
			for ( var choice = 0; choice < mdl.GetBodyPart( part ).NumModels; choice++ )
			{
				var model = mdl.GetModel( part, choice );
				for ( var i = 0; i < model.NumEyeBalls; i++ ) eyes.Add( (model.EyeBallIndex + i, mdl.GetEyeball( part, choice, i )) );
			}
		if ( eyes.Count != 2 || eyes[0].Index == eyes[1].Index || Enumerable.Range( 0, mdl.Bones.Length ).Any( bone => mdl.GetBoneName( bone ) is "eye_L" or "eye_R" ) ) return null;
		var centres = eyes.Select( e => boneTransforms[e.Eye.Bone].PointToWorld( e.Eye.Origin ) ).ToArray();
		var left = centres[0].y > centres[1].y ? 0 : 1;
		var bones = new EyeBone[eyes.Max( e => e.Index ) + 1];
		for ( var i = 0; i < 2; i++ )
		{
			var (index, eye) = eyes[i];
			bones[index] = new( i == left ? "eye_L" : "eye_R", mdl.Bones.Length + i, mdl.GetBoneName( eye.Bone ),
				new Transform( centres[i], boneTransforms[eye.Bone].Rotation ) );
		}
		return bones;
	}

	/// <summary>An eyeball rides on its own bone, which turns its iris with it.</summary>
	private void SkinToEyeBone( SkinnedVertex[] vertices, int eyeIndex )
	{
		if ( _eyeBones is not { } bones || (uint)eyeIndex >= (uint)bones.Length || bones[eyeIndex].Name is null ) return;
		var bone = (byte)bones[eyeIndex].Index;
		for ( var i = 0; i < vertices.Length; i++ )
			vertices[i] = vertices[i] with { blendIndices = new Color32( bone, 0, 0, 0 ), blendWeights = new Color32( 255, 0, 0, 0 ) };
	}

	/// <summary>Adds the planned bones straight after the skeleton, so that they get the indices the eyeballs are skinned to.</summary>
	private string[] AddEyeBones( ModelBuilder builder )
	{
		var bones = _eyeBones?.Where( bone => bone.Name is not null ).OrderBy( bone => bone.Index ).ToArray() ?? [];
		foreach ( var bone in bones )
			builder.AddBone( bone.Name, bone.Bind.Position, bone.Bind.Rotation, bone.Parent );
		return [.. bones.Select( bone => bone.Name )];
	}

	private static void AddConvex( PhysicsBodyBuilder body, Vector3[] convex )
	{
		// A triangulated convex has at most 6V-12 half-edges; native hulls allow 256.
		// IVR retains authored points instead of expanding the hull or dropping it.
		PhysicsBodyBuilder.HullSimplify? simplify = convex.Length > MaxUnsimplifiedHullVertices
			? new PhysicsBodyBuilder.HullSimplify { Method = PhysicsBodyBuilder.SimplifyMethod.IVR }
			: null;
		body.AddHull( convex, simplify: simplify );
	}
}
