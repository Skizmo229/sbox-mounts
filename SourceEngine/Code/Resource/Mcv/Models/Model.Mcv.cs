namespace Source1;

// What vehicles and soldiers read from a model.
internal sealed partial class SourceModel
{
	/// <summary>Turns the whole model to face the way its animations do, or null.</summary>
	internal Rotation? BindHeading => bindHeading;
	/// <summary>Null if the model was read without them.</summary>
	internal MdlFile.ImportedAnimations Animations => animations;
}

internal sealed partial class SourceModelBuilder
{
	/// <summary>Has to run before the meshes are built.</summary>
	private void PrepareFace( MdlFile mdl, VtxFile vtx, Transform[] boneTransforms )
	{
		BorrowFaceShapes( mdl, vtx );
		_eyeBones = vtx is null ? null : PlanEyeBones( mdl, boneTransforms );
	}

	/// <summary>The engine names a bodygroup choice after its meshes, so a readable name goes on them.</summary>
	private Mesh CreateMesh( Material material, MdlFile mdl, int part, int choice ) =>
		Host.GetBodyGroupChoiceTitle( FullPath, mdl.GetBodyPartName( part ), choice, mdl.GetBodyPart( part ).NumModels )
			is { Length: > 0 } name ? new Mesh( name, material ) : new Mesh( material );

	/// <summary>Simplifies a hull that has too many vertices for the engine.</summary>
	private static void AddConvexHull( PhysicsBodyBuilder body, Vector3[] vertices )
	{
		// A convex hull of V vertices, cut into triangles, has at most 6V - 12 half-edges, and the engine's hulls allow 256.
		// The IVR method keeps some of the original points instead of growing the hull or dropping it.
		PhysicsBodyBuilder.HullSimplify? simplify = vertices.Length > MaxUnsimplifiedHullVertices
			? new PhysicsBodyBuilder.HullSimplify { Method = PhysicsBodyBuilder.SimplifyMethod.IVR }
			: null;
		body.AddHull( vertices, simplify: simplify );
	}
}
