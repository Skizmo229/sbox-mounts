using System;

namespace Source1;

// What the vehicles and soldiers of this mount read from a model.
internal sealed partial class SourceModel
{
	/// <summary>How the model is turned as a whole to face the way its animations do, or null when it isn't.</summary>
	internal Rotation? BindHeading => bindHeading;
	/// <summary>The model's animation clips, or null if the model was read without them.</summary>
	internal MdlFile.ImportedAnimations Animations => animations;
}

// Bones for the eyes, readable names for bodygroup choices, and collision hulls.
internal sealed partial class SourceModelBuilder
{
	/// <summary>Finds the face shapes that the model borrows and the eye bones that it gets, before its meshes are built.</summary>
	private void PrepareFace( MdlFile mdl, VtxFile vtx, Transform[] boneTransforms )
	{
		BorrowFaceShapes( mdl, vtx );
		_eyeBones = vtx is null ? null : PlanEyeBones( mdl, boneTransforms );
	}

	/// <summary>
	/// Makes a mesh of a bodygroup choice, with the choice's readable name if the mount has one
	/// (<see cref="SourceGameMount.BodyGroupChoiceTitle"/>). The engine names a choice after its meshes.
	/// </summary>
	private Mesh CreateMesh( Material material, MdlFile mdl, int part, int choice ) =>
		Host.BodyGroupChoiceTitle( FullPath, mdl.GetBodyPartName( part ), choice, mdl.GetBodyPart( part ).NumModels )
			is { Length: > 0 } name ? new Mesh( name, material ) : new Mesh( material );

	/// <summary>
	/// The bones to add at the centers of the eyeballs (<see cref="SourceGameMount.HasEyeBones"/>), by the eyeball's number. Null for a
	/// model that gets none.
	/// </summary>
	private EyeBone[] _eyeBones;

	/// <summary>A bone to add for an eyeball.</summary>
	/// <param name="Name">eye_L or eye_R.</param>
	/// <param name="Index">The bone's number in the finished skeleton.</param>
	/// <param name="Parent">Name of the bone that it hangs from.</param>
	/// <param name="Bind">Where it is in the bind pose.</param>
	private readonly record struct EyeBone( string Name, int Index, string Parent, Transform Bind );

	/// <summary>
	/// Plans the bones eye_L and eye_R for a model with two eyeballs, if the mount wants them. Each is at the center of its eyeball and
	/// turned like the bone it hangs from, so it changes nothing until something turns it. Source characters face +x, so the left eye is
	/// the one farther along +y.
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
		if ( eyes.Count != 2 || eyes[0].Index == eyes[1].Index
			|| Enumerable.Range( 0, mdl.Bones.Length ).Any( bone => mdl.GetBoneName( bone ) is "eye_L" or "eye_R" ) ) return null;
		var centers = eyes.Select( e => boneTransforms[e.Eye.Bone].PointToWorld( e.Eye.Origin ) ).ToArray();
		var left = centers[0].y > centers[1].y ? 0 : 1;
		var bones = new EyeBone[eyes.Max( e => e.Index ) + 1];
		for ( var i = 0; i < 2; i++ )
		{
			var (index, eye) = eyes[i];
			bones[index] = new( i == left ? "eye_L" : "eye_R", mdl.Bones.Length + i, mdl.GetBoneName( eye.Bone ),
				new Transform( centers[i], boneTransforms[eye.Bone].Rotation ) );
		}
		return bones;
	}

	/// <summary>
	/// Attaches an eyeball's vertices to its planned bone alone, so that turning the bone turns the eyeball and its iris.
	/// </summary>
	private void SkinToEyeBone( SkinnedVertex[] vertices, int eyeIndex )
	{
		if ( _eyeBones is not { } bones || (uint)eyeIndex >= (uint)bones.Length || bones[eyeIndex].Name is null ) return;
		var bone = (byte)bones[eyeIndex].Index;
		for ( var i = 0; i < vertices.Length; i++ )
			vertices[i] = vertices[i] with { blendIndices = new Color32( bone, 0, 0, 0 ), blendWeights = new Color32( 255, 0, 0, 0 ) };
	}

	/// <summary>
	/// Adds the planned eye bones and returns their names. This has to come straight after the skeleton, so that the bones get the numbers
	/// that the eyeballs are attached to.
	/// </summary>
	private string[] AddEyeBones( ModelBuilder builder )
	{
		var bones = _eyeBones?.Where( bone => bone.Name is not null ).OrderBy( bone => bone.Index ).ToArray() ?? [];
		foreach ( var bone in bones )
			builder.AddBone( bone.Name, bone.Bind.Position, bone.Bind.Rotation, bone.Parent );
		return [.. bones.Select( bone => bone.Name )];
	}

	/// <summary>Adds a convex collision hull to a physics body, with fewer vertices if it has too many for the engine.</summary>
	private static void AddConvex( PhysicsBodyBuilder body, Vector3[] convex )
	{
		// A convex hull of V vertices, cut into triangles, has at most 6V - 12 half-edges, and the engine's hulls allow 256.
		// The IVR method keeps some of the original points instead of growing the hull or dropping it.
		PhysicsBodyBuilder.HullSimplify? simplify = convex.Length > MaxUnsimplifiedHullVertices
			? new PhysicsBodyBuilder.HullSimplify { Method = PhysicsBodyBuilder.SimplifyMethod.IVR }
			: null;
		body.AddHull( convex, simplify: simplify );
	}
}
