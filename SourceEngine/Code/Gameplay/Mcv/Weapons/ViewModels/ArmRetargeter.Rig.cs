using System;

namespace Source1.Mcv;

/// <summary>Compares the arms of both models at rest, and finds out from that what each bone of the player's arms has to follow.</summary>
internal sealed partial class ArmRetargeter
{
	/// <summary>How far a forearm may stretch to reach the soldier's elbow.</summary>
	const float MaxForearmStretch = 1.15f;
	/// <summary>How far an upper arm may stretch to reach the soldier's shoulder.</summary>
	const float MaxUpperArmStretch = 1.3f;
	/// <summary>As in the bones of both models.</summary>
	static readonly string[] FingerNames = ["thumb", "index", "middle", "ring", "pinky"];

	/// <summary>A bone of the body that takes its rotation from a bone of the soldier's, its driver.</summary>
	readonly record struct DrivenBone( int Index, int Driver, Rotation RotationOffset );
	/// <summary>The upper arm or the forearm.</summary>
	/// <param name="Vector">From its start to its end, in the space of the bone.</param>
	/// <param name="MaxStretch">How far it may stretch, relative to the size of the arm.</param>
	readonly record struct ArmSegment( DrivenBone Bone, Vector3 Vector, float MaxStretch );
	/// <summary>A bone in the palm, which points from the wrist to a knuckle.</summary>
	/// <param name="Rest">In the space of the hand.</param>
	/// <param name="Knuckle">The first joint of the finger.</param>
	/// <param name="Direction">To the knuckle, in the bone's own space.</param>
	readonly record struct PalmBone( int Index, Transform Rest, int Knuckle, Vector3 Direction );
	/// <summary>A bone along the forearm that takes a fraction of the hand's twist.</summary>
	/// <param name="Rest">In the space of the forearm.</param>
	readonly record struct TwistBone( int Index, Transform Rest, float TwistFraction );
	/// <summary>A bone that only follows its parent.</summary>
	readonly record struct AttachedBone( int Index, int Parent, Transform Rest );

	/// <summary>One arm of the body. Lower is the forearm.</summary>
	sealed class Arm
	{
		internal ArmSegment Upper, Lower;
		internal DrivenBone Hand;
		/// <summary>In the space of the forearm.</summary>
		internal Rotation HandRestRotation;
		internal DrivenBone[] Fingers;
		internal int[] SoldierKnuckles;
		/// <summary>From the wrist to the middle of the knuckles without the thumb's, in the space of the hand.</summary>
		internal Vector3 KnuckleCenter;
		/// <summary>The scale at which the body's fingers are as long as the soldier's.</summary>
		internal float Scale;
		internal PalmBone[] PalmBones;
		internal TwistBone[] TwistBones;
		/// <summary>All other bones of the arm, each after its parent.</summary>
		internal AttachedBone[] AttachedBones;
	}

	/// <summary>Both models at rest, for the arm on one side. Bones go by their names without the side at the end.</summary>
	readonly record struct ArmRestPose(
		Dictionary<string, BoneCollection.Bone> SoldierBones, Dictionary<string, BoneCollection.Bone> BodyBones, char Side )
	{
		internal Transform SoldierRest( string bone ) => SoldierBones[$"{bone}_{Side}"].LocalTransform;
		internal BoneCollection.Bone BodyBone( string bone ) => BodyBones[$"{bone}_{Side}"];
		internal Transform BodyRest( string bone ) => BodyBone( bone ).LocalTransform;
		internal bool Has( string bone ) => BodyBones.ContainsKey( $"{bone}_{Side}" );

		/// <param name="align">The rotation from the body's bone to the soldier's, with both at rest.</param>
		internal DrivenBone MakeDrivenBone( string bone, string driver, Rotation align ) => new(
			BodyBone( bone ).Index,
			SoldierBones[$"{driver}_{Side}"].Index,
			SoldierRest( driver ).Rotation.Inverse * align * BodyRest( bone ).Rotation );
	}

	ArmRetargeter( Model view, Model body )
	{
		var soldier = view.Bones.AllBones.ToDictionary( bone => bone.Name, StringComparer.OrdinalIgnoreCase );
		var own = body.Bones.AllBones.ToDictionary( bone => bone.Name );
		_arms = [.. "LR".Select( side => MakeArm( new( soldier, own, side ) ) )];
		var arms = "LR".Select( side => own[$"arm_upper_{side}"] ).ToArray();
		_otherBones =
		[
			.. own.Values.Where( bone => !arms.Any( arm => IsSameOrDescendant( bone, arm ) ) )
				.Select( bone => (bone.Index, Array.FindIndex( arms, arm => arm.Parent == bone )) )
		];
	}

	static Arm MakeArm( ArmRestPose rest )
	{
		var soldierUpper = rest.SoldierRest( "lowerarm" ).Position - rest.SoldierRest( "upperarm" ).Position;
		var soldierLower = rest.SoldierRest( "hand" ).Position - rest.SoldierRest( "lowerarm" ).Position;
		var bodyUpper = rest.BodyRest( "arm_lower" ).Position - rest.BodyRest( "arm_upper" ).Position;
		var bodyLower = rest.BodyRest( "hand" ).Position - rest.BodyRest( "arm_lower" ).Position;
		// The axis that the elbow bends around says how an arm is twisted.
		Vector3 soldierElbowAxis = soldierUpper.Cross( soldierLower ), bodyElbowAxis = bodyUpper.Cross( bodyLower );

		// A citizen has no little finger.
		var digits = FingerNames.Where( digit => rest.Has( $"finger_{digit}_0" ) ).ToArray();
		if ( !digits.Contains( "index" ) || digits[^1] == "index" ) throw new KeyNotFoundException( "The hand has too few fingers" );
		var last = digits[^1];
		var soldierPalm = ComputePalmRotation(
			rest.SoldierRest( "hand" ), rest.SoldierRest( "index_01" ), rest.SoldierRest( $"{last}_01" ) );
		var bodyPalm = ComputePalmRotation(
			rest.BodyRest( "hand" ), rest.BodyRest( "finger_index_0" ), rest.BodyRest( $"finger_{last}_0" ) );
		var palm = soldierPalm * bodyPalm.Inverse;
		var knuckles = digits.Where( digit => digit != "thumb" ).ToArray();
		var arm = new Arm
		{
			Upper = new(
				rest.MakeDrivenBone( "arm_upper", "upperarm",
					Frame( soldierUpper, soldierElbowAxis ) * Frame( bodyUpper, bodyElbowAxis ).Inverse ),
				rest.BodyRest( "arm_upper" ).PointToLocal( rest.BodyRest( "arm_lower" ).Position ), MaxUpperArmStretch ),
			Lower = new(
				rest.MakeDrivenBone( "arm_lower", "lowerarm",
					Frame( soldierLower, soldierElbowAxis ) * Frame( bodyLower, bodyElbowAxis ).Inverse ),
				rest.BodyRest( "arm_lower" ).PointToLocal( rest.BodyRest( "hand" ).Position ), MaxForearmStretch ),
			Hand = rest.MakeDrivenBone( "hand", "hand", palm ),
			HandRestRotation = rest.BodyRest( "arm_lower" ).Rotation.Inverse * rest.BodyRest( "hand" ).Rotation,
			Fingers = MakeFingers( rest, digits, palm, out var scale ),
			SoldierKnuckles = [.. knuckles.Select( digit => rest.SoldierBones[$"{digit}_01_{rest.Side}"].Index )],
			KnuckleCenter = rest.BodyRest( "hand" )
				.PointToLocal( Average( knuckles.Select( digit => rest.BodyRest( $"finger_{digit}_0" ).Position ) ) ),
			Scale = scale,
			PalmBones = [.. digits.Where( digit => rest.Has( $"finger_{digit}_meta" ) ).Select( digit => MakePalmBone( rest, digit ) )]
		};
		arm.TwistBones = MakeTwistBones( rest, arm.Lower.Vector );
		arm.AttachedBones = MakeAttachedBones( rest, arm );
		return arm;

		static Rotation Frame( Vector3 way, Vector3 up ) => Rotation.LookAt( way.Normal, up.Normal );
	}

	/// <summary>Drives the three joints of each finger by the soldier's.</summary>
	/// <param name="palm">The rotation from the body's palm to the soldier's.</param>
	/// <param name="scale">Length of the soldier's fingers relative to the body's.</param>
	static DrivenBone[] MakeFingers( ArmRestPose rest, string[] digits, Rotation palm, out float scale )
	{
		var fingers = new List<DrivenBone>();
		float soldierLength = 0, bodyLength = 0;
		foreach ( var digit in digits )
		{
			var align = palm;
			for ( var joint = 0; joint < 3; joint++ )
			{
				string Bone( int at ) => $"finger_{digit}_{at}";
				string Driver( int at ) => $"{digit}_0{at + 1}";
				// The last joint has no next one to point to, so it's turned like the one before it.
				if ( joint < 2 )
				{
					var soldierVector = rest.SoldierRest( Driver( joint + 1 ) ).Position - rest.SoldierRest( Driver( joint ) ).Position;
					var bodyVector = rest.BodyRest( Bone( joint + 1 ) ).Position - rest.BodyRest( Bone( joint ) ).Position;
					align = Rotation.FromToRotation( palm * bodyVector.Normal, soldierVector.Normal ) * palm;
					soldierLength += soldierVector.Length;
					bodyLength += bodyVector.Length;
				}
				fingers.Add( rest.MakeDrivenBone( Bone( joint ), Driver( joint ), align ) );
			}
		}
		scale = soldierLength / bodyLength;
		return [.. fingers];
	}

	static PalmBone MakePalmBone( ArmRestPose rest, string digit )
	{
		var (meta, knuckle) = ($"finger_{digit}_meta", $"finger_{digit}_0");
		return new( rest.BodyBone( meta ).Index, rest.BodyRest( "hand" ).ToLocal( rest.BodyRest( meta ) ),
			rest.BodyBone( knuckle ).Index, rest.BodyRest( meta ).PointToLocal( rest.BodyRest( knuckle ).Position ).Normal );
	}

	/// <summary>The nearer to the hand a twist bone is, the more of the hand's twist it takes.</summary>
	static TwistBone[] MakeTwistBones( ArmRestPose rest, Vector3 lowerVector )
	{
		var lower = rest.BodyBone( "arm_lower" );
		return [.. rest.BodyBones.Values.Where( bone => bone.Parent == lower && bone.Name.Contains( "_twist" ) ).Select( bone =>
		{
			var place = lower.LocalTransform.ToLocal( bone.LocalTransform );
			return new TwistBone( bone.Index, place, Math.Clamp( place.Position.Dot( lowerVector ) / lowerVector.LengthSquared, 0, 1 ) );
		} )];
	}

	/// <summary>The bones of the arm that nothing else poses.</summary>
	static AttachedBone[] MakeAttachedBones( ArmRestPose rest, Arm arm )
	{
		int[] posed =
		[
			arm.Upper.Bone.Index, arm.Lower.Bone.Index, arm.Hand.Index,
			.. arm.Fingers.Select( bone => bone.Index ),
			.. arm.PalmBones.Select( bone => bone.Index ),
			.. arm.TwistBones.Select( bone => bone.Index )
		];
		var shoulder = rest.BodyBone( "arm_upper" );
		return [.. rest.BodyBones.Values.Where( bone => !posed.Contains( bone.Index ) && IsSameOrDescendant( bone, shoulder ) )
			.OrderBy( Depth )
			.Select( bone => new AttachedBone(
				bone.Index, bone.Parent.Index, bone.Parent.LocalTransform.ToLocal( bone.LocalTransform ) ) )];

		static int Depth( BoneCollection.Bone bone ) => bone.Parent is null ? 0 : Depth( bone.Parent ) + 1;
	}

	static bool IsSameOrDescendant( BoneCollection.Bone bone, BoneCollection.Bone top )
	{
		for ( ; bone is not null; bone = bone.Parent )
			if ( bone == top ) return true;
		return false;
	}

	static Vector3 Average( IEnumerable<Vector3> points )
	{
		var (sum, count) = (Vector3.Zero, 0);
		foreach ( var point in points ) (sum, count) = (sum + point, count + 1);
		return sum / count;
	}
}
