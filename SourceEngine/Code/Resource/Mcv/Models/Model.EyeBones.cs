namespace Source1;

// Eyeballs, and bones that turn them.
internal sealed partial class SourceModelBuilder
{
	/// <param name="Index">Index among all eyeballs of the model.</param>
	private readonly record struct Eyeball( int Part, int Choice, int Index, MdlFile.StudioEyeball Data )
	{
		public Vector3 GetCenter( Transform[] boneTransforms ) => boneTransforms[Data.Bone].PointToWorld( Data.Origin );
	}

	private static List<Eyeball> ListEyeballs( MdlFile mdl )
	{
		var eyeballs = new List<Eyeball>();
		for ( var part = 0; part < mdl.BodyPartCount; part++ )
			for ( var choice = 0; choice < mdl.GetBodyPart( part ).NumModels; choice++ )
			{
				var model = mdl.GetModel( part, choice );
				for ( var i = 0; i < model.NumEyeBalls; i++ )
					eyeballs.Add( new( part, choice, model.EyeBallIndex + i, mdl.GetEyeball( part, choice, i ) ) );
			}
		return eyeballs;
	}

	/// <param name="Index">Index in the finished skeleton.</param>
	private readonly record struct EyeBone( string Name, int Index, string Parent, Transform BindTransform );

	/// <summary>By the eyeball's index. Null for a model without such bones.</summary>
	private EyeBone[] _eyeBones;

	/// <summary>
	/// Plans the bones eye_L and eye_R for a model with two eyeballs. Each is at the center of its eyeball and turned like its parent, so
	/// it changes nothing until something turns it. Source characters face +x, so the left eye is the one farther along +y.
	/// </summary>
	private EyeBone[] PlanEyeBones( MdlFile mdl, Transform[] boneTransforms )
	{
		if ( !Host.AddsEyeBones || mdl.TotalVertices == 0 ) return null;
		var eyes = ListEyeballs( mdl );
		if ( eyes.Count != 2 || eyes[0].Index == eyes[1].Index
			|| Enumerable.Range( 0, mdl.Bones.Length ).Any( bone => mdl.GetBoneName( bone ) is "eye_L" or "eye_R" ) ) return null;
		var left = eyes[0].GetCenter( boneTransforms ).y > eyes[1].GetCenter( boneTransforms ).y ? 0 : 1;
		var bones = new EyeBone[eyes.Max( eye => eye.Index ) + 1];
		for ( var i = 0; i < 2; i++ )
		{
			var parent = eyes[i].Data.Bone;
			bones[eyes[i].Index] = new( i == left ? "eye_L" : "eye_R", mdl.Bones.Length + i, mdl.GetBoneName( parent ),
				new Transform( eyes[i].GetCenter( boneTransforms ), boneTransforms[parent].Rotation ) );
		}
		return bones;
	}

	/// <summary>Has to come straight after the skeleton, so that the bones get the planned indices. Returns their names.</summary>
	private string[] AddEyeBones( ModelBuilder builder )
	{
		var bones = _eyeBones?.Where( bone => bone.Name is not null ).OrderBy( bone => bone.Index ).ToArray() ?? [];
		foreach ( var bone in bones )
			builder.AddBone( bone.Name, bone.BindTransform.Position, bone.BindTransform.Rotation, bone.Parent );
		return [.. bones.Select( bone => bone.Name )];
	}

	/// <summary>Skins an eyeball to its planned bone alone, so that both turn together.</summary>
	private void SkinToEyeBone( SkinnedVertex[] vertices, int eyeIndex )
	{
		if ( _eyeBones is not { } bones || (uint)eyeIndex >= (uint)bones.Length || bones[eyeIndex].Name is null ) return;
		var bone = (byte)bones[eyeIndex].Index;
		for ( var i = 0; i < vertices.Length; i++ )
			vertices[i] = vertices[i] with { blendIndices = new Color32( bone, 0, 0, 0 ), blendWeights = new Color32( 255, 0, 0, 0 ) };
	}
}
