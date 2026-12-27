using System;

namespace Source1.Mcv;

/// <summary>
/// Moves the arms of a player's body to where the soldier's arms are on one of the game's view models. The fingers go to the soldier's
/// joint by joint, since they hold something. The rest of the arm follows in its own proportions.
/// </summary>
internal sealed partial class ArmRetargeter
{
	/// <summary>Null for models that don't fit.</summary>
	static readonly Dictionary<(Model View, Model Body), ArmRetargeter> _cache = [];

	/// <summary>Left and right.</summary>
	readonly Arm[] _arms;
	/// <summary>The bones that aren't part of an arm. Side is the index of the arm that hangs from the bone, or -1.</summary>
	readonly (int Bone, int Side)[] _otherBones;

	/// <summary>Null if either model has no arms and fingers like a person's, which shows as a bone that isn't found.</summary>
	internal static ArmRetargeter Get( Model view, Model body )
	{
		if ( view is null || body is null ) return null;
		if ( _cache.TryGetValue( (view, body), out var retargeter ) ) return retargeter;
		try
		{
			retargeter = new( view, body );
		}
		catch ( KeyNotFoundException )
		{
			retargeter = null;
		}
		return _cache[(view, body)] = retargeter;
	}

	internal static bool HasArms( Model model ) =>
		model.Bones.AllBones.Any( bone => bone.Name.StartsWith( "arm_" ) || bone.Name.StartsWith( "hand_" ) );

	/// <summary>Fills in the world transforms of all bones of the player's body.</summary>
	/// <param name="view">The view model's bones in world space.</param>
	internal void Solve( ReadOnlySpan<Transform> view, Span<Transform> body )
	{
		foreach ( var arm in _arms )
		{
			// The knuckles have to match more than the wrists do, so the hand is placed by them.
			var knuckles = Vector3.Zero;
			foreach ( var knuckle in arm.SoldierKnuckles ) knuckles += view[knuckle].Position;
			var hand = ComputeDrivenRotation( view, arm.Hand );
			var wrist = knuckles / arm.SoldierKnuckles.Length - hand * arm.KnuckleCenter * arm.Scale;
			body[arm.Hand.Index] = new( wrist, hand, arm.Scale );

			var elbow = PlaceSegment( view, arm.Lower, wrist, arm.Scale, body );
			PlaceSegment( view, arm.Upper, elbow, arm.Scale, body );

			foreach ( var finger in arm.Fingers )
				body[finger.Index] = new( view[finger.Driver].Position, ComputeDrivenRotation( view, finger ), arm.Scale );
			PosePalm( arm, body );
			PoseTwists( arm, hand, body );
			foreach ( var bone in arm.AttachedBones ) body[bone.Index] = body[bone.Parent].ToWorld( bone.Rest );
		}

		// The rest of the body is shrunk to nothing, between the shoulders or in the shoulder that hangs from it.
		var middle = ComputeHiddenTransform( body );
		foreach ( var (bone, side) in _otherBones ) body[bone] = side < 0 ? middle : body[_arms[side].Upper.Bone.Index].WithScale( 0 );
	}

	/// <summary>Places a segment from the joint where the soldier's starts to where the player's ends. Returns its start.</summary>
	/// <param name="end">In world space.</param>
	static Vector3 PlaceSegment( ReadOnlySpan<Transform> view, ArmSegment segment, Vector3 end, float armScale, Span<Transform> body )
	{
		var reach = end - view[segment.Bone.Driver].Position;
		var length = segment.Vector.Length;
		var scale = Math.Clamp( reach.Length / length, armScale, armScale * segment.MaxStretch );
		var rotation = ComputeDrivenRotation( view, segment.Bone );
		rotation = Rotation.FromToRotation( rotation * segment.Vector.Normal, reach.Normal ) * rotation;
		var start = end - reach.Normal * length * scale;
		body[segment.Bone.Index] = new( start, rotation, scale );
		return start;
	}

	static void PosePalm( Arm arm, Span<Transform> body )
	{
		foreach ( var bone in arm.PalmBones )
		{
			var rest = body[arm.Hand.Index].ToWorld( bone.Rest );
			var toKnuckle = (body[bone.Knuckle].Position - rest.Position).Normal;
			body[bone.Index] = rest.WithRotation( Rotation.FromToRotation( rest.Rotation * bone.Direction, toKnuckle ) * rest.Rotation );
		}
	}

	static void PoseTwists( Arm arm, Rotation hand, Span<Transform> body )
	{
		var forearm = body[arm.Lower.Bone.Index];
		var axis = arm.Lower.Vector.Normal;
		var turn = forearm.Rotation.Inverse * hand * arm.HandRestRotation.Inverse;
		var twist = 2 * MathF.Atan2( new Vector3( turn.x, turn.y, turn.z ).Dot( axis ), turn.w ).RadianToDegree();
		twist -= 360 * MathF.Round( twist / 360 );
		foreach ( var bone in arm.TwistBones )
		{
			var rest = forearm.ToWorld( bone.Rest );
			var rotation = forearm.Rotation * Rotation.FromAxis( axis, twist * bone.TwistFraction ) * bone.Rest.Rotation;
			body[bone.Index] = rest.WithRotation( rotation );
		}
	}

	static Rotation ComputeDrivenRotation( ReadOnlySpan<Transform> view, DrivenBone bone ) =>
		view[bone.Driver].Rotation * bone.RotationOffset;

	/// <summary>Where the hidden parts of the body go: between the shoulders, at a scale of 0.</summary>
	internal Transform ComputeHiddenTransform( ReadOnlySpan<Transform> body ) =>
		new( (body[_arms[0].Upper.Bone.Index].Position + body[_arms[1].Upper.Bone.Index].Position) / 2, Rotation.Identity, 0 );

	/// <summary>
	/// A palm's rotation from its wrist and the first joints of its index and last finger: forward along the fingers, up at a right angle
	/// to the palm.
	/// </summary>
	internal static Rotation ComputePalmRotation( Transform wrist, Transform index, Transform last )
	{
		Vector3 first = index.Position - wrist.Position, second = last.Position - wrist.Position;
		return Rotation.LookAt( first + second, first.Cross( second ) );
	}
}
