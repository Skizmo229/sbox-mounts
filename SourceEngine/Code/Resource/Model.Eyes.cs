using System;
using System.Runtime.InteropServices;

namespace Source1;

internal sealed partial class SourceModelBuilder
{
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

	private static EyeVertex[] CreateEyeVertices( ReadOnlySpan<SkinnedVertex> vertices, MdlFile.StudioEyeball eye,
		MdlFile.Matrix3x4 poseToBone, int eyeIndex, VertexTransform[] vertexTransforms = null )
	{
		var (u, v) = GetEyeProjection( eye, poseToBone );
		var result = new EyeVertex[vertices.Length];
		for ( var i = 0; i < result.Length; i++ )
		{
			var position = new Vector4( vertices[i].position, 1 );
			var uv = new Vector2( Vector4.Dot( position, u ), Vector4.Dot( position, v ) );
			if ( !float.IsFinite( uv.x ) || !float.IsFinite( uv.y ) )
				throw new InvalidDataException( "Invalid MDL iris coordinates." );
			var vertex = vertices[i];
			if ( vertexTransforms is not null )
				vertex = TransformVertex( vertex, vertexTransforms[i] );
			var local = TransformToBone( vertices[i].position, poseToBone );
			result[i] = new EyeVertex( vertex, uv, new Vector4( local - eye.Origin, eyeIndex ) );
		}
		return result;
	}

	internal static (Vector4 U, Vector4 V) GetEyeProjection( MdlFile.StudioEyeball eye, MdlFile.Matrix3x4 poseToBone )
	{
		var (_, right, up) = ModelFlexRules.Eye.GetAxes( -eye.Forward.Normal, eye.Up.Normal, eye.ZOffset );
		if ( !float.IsFinite( right.LengthSquared ) || !float.IsFinite( up.LengthSquared )
			|| right.LengthSquared < 0.5f || up.LengthSquared < 0.5f )
			throw new InvalidDataException( "Invalid MDL eyeball orientation." );

		return (Projection( -right * eye.IrisScale ), Projection( -up * eye.IrisScale ));

		Vector4 Projection( Vector3 axis ) => new(
			axis.x * poseToBone.M11 + axis.y * poseToBone.M21 + axis.z * poseToBone.M31,
			axis.x * poseToBone.M12 + axis.y * poseToBone.M22 + axis.z * poseToBone.M32,
			axis.x * poseToBone.M13 + axis.y * poseToBone.M23 + axis.z * poseToBone.M33,
			0.5f + axis.x * poseToBone.M14 + axis.y * poseToBone.M24 + axis.z * poseToBone.M34 - Vector3.Dot( axis, eye.Origin ) );
	}

	// Only eye meshes need a projected iris UV; other models retain their compact vertex layout.
	[StructLayout( LayoutKind.Sequential )]
	private struct EyeVertex( SkinnedVertex vertex, Vector2 irisUv, Vector4 eyePosition )
	{
		[VertexLayout.Position] public Vector3 position = vertex.position;
		[VertexLayout.Normal] public Vector3 normal = vertex.normal;
		[VertexLayout.Tangent] public Vector4 tangent = vertex.tangent;
		[VertexLayout.TexCoord( 0 )] public Vector2 texcoord = vertex.texcoord;
		[VertexLayout.BlendIndices] public Color32 blendIndices = vertex.blendIndices;
		[VertexLayout.BlendWeight] public Color32 blendWeights = vertex.blendWeights;
		[VertexLayout.TexCoord( 1 )] public Vector2 irisTexcoord = irisUv;
		[VertexLayout.TexCoord( 2 )] public Vector4 eyePositionAndIndex = eyePosition;
	}
}
