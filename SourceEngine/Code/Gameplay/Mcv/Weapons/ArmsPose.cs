using System;

namespace Source1.Mcv;

/// <summary>
/// Works out how the arms of a player's body have to be posed to be where one of the game's viewmodels has the soldier's arms. The fingers
/// go to the soldier's joint by joint, since they hold something. The rest of the arm follows in its own size.
/// </summary>
internal sealed class ArmsPose
{
	/// <summary>
	/// How many times as long as it is the forearm and the upper arm can get, to reach to the soldier's elbow and shoulder.
	/// </summary>
	const float ForearmStretch = 1.15f, UpperStretch = 1.3f;
	/// <summary>The names of the fingers in both models.</summary>
	static readonly string[] Digits = ["thumb", "index", "middle", "ring", "pinky"];
	/// <summary>The poses that have been worked out already, with null for models that don't fit.</summary>
	static readonly Dictionary<(Model View, Model Body), ArmsPose> _known = [];

	/// <summary>
	/// A bone of the body that follows a bone of the soldier's, its driver, and the turn from the driver's rotation to its own.
	/// </summary>
	readonly record struct Follower( int Bone, int Driver, Rotation Carry );
	/// <summary>
	/// A bone in the palm of the body, which reaches from the wrist to the first joint of a finger: where it is at rest on the hand, the
	/// bone of that joint, and the direction to it.
	/// </summary>
	readonly record struct PalmBone( int Bone, Transform Rest, int Knuckle, Vector3 Way );
	/// <summary>
	/// A bone along the forearm of the body, which turns a part of the way with the hand: where it is at rest on the forearm, and that
	/// part.
	/// </summary>
	readonly record struct TwistBone( int Bone, Transform Rest, float Share );
	/// <summary>A bone that only hangs from another one, and where it is at rest on that one.</summary>
	readonly record struct Hanger( int Bone, int Parent, Transform Rest );

	/// <summary>What it takes to pose one arm of the body.</summary>
	sealed class Arm
	{
		internal Follower Upper, Lower, Hand;
		/// <summary>From the shoulder to the elbow and from the elbow to the wrist, in the space of the bone.</summary>
		internal Vector3 UpperWay, LowerWay;
		/// <summary>The rotation of the hand at rest on the forearm.</summary>
		internal Rotation Wrist;
		internal Follower[] Fingers;
		/// <summary>The bones of the soldier's knuckles.</summary>
		internal int[] Knuckles;
		/// <summary>From the wrist to the middle of the knuckles, in the space of the hand.</summary>
		internal Vector3 Palm;
		/// <summary>How large the arm has to be for its fingers to be as long as the soldier's.</summary>
		internal float Size;
		internal PalmBone[] PalmBones;
		internal TwistBone[] Twists;
		/// <summary>All other bones of the arm, each after the one it hangs from.</summary>
		internal Hanger[] Hangers;
	}

	/// <summary>
	/// The bones of the soldier and of the body as both models have them at rest, for the arm on one side. Bones go by their names without
	/// the side at the end.
	/// </summary>
	readonly record struct RestArm(
		Dictionary<string, BoneCollection.Bone> Soldier, Dictionary<string, BoneCollection.Bone> Body, char Side )
	{
		internal Transform Theirs( string bone ) => Soldier[$"{bone}_{Side}"].LocalTransform;
		internal BoneCollection.Bone OurBone( string bone ) => Body[$"{bone}_{Side}"];
		internal Transform Ours( string bone ) => OurBone( bone ).LocalTransform;
		internal bool Has( string bone ) => Body.ContainsKey( $"{bone}_{Side}" );

		/// <summary>Has a bone of the body follow one of the soldier's.</summary>
		/// <param name="bone">The body's bone.</param>
		/// <param name="driver">The soldier's bone.</param>
		/// <param name="align">The turn from the way the body's bone points at rest to the way the soldier's does.</param>
		internal Follower Follow( string bone, string driver, Rotation align ) => new(
			OurBone( bone ).Index, Soldier[$"{driver}_{Side}"].Index, Theirs( driver ).Rotation.Inverse * align * Ours( bone ).Rotation );
	}

	/// <summary>The left arm and the right one.</summary>
	readonly Arm[] _arms;
	/// <summary>
	/// The bones that don't belong to an arm. Each has the side of the arm that hangs from it, or -1 for a bone that has no arm.
	/// </summary>
	readonly (int Bone, int Side)[] _others;

	/// <summary>
	/// The pose for a viewmodel and a body, or null if either has no arms and fingers like a person's. A missing bone shows as a key that
	/// isn't found.
	/// </summary>
	internal static ArmsPose Of( Model view, Model body )
	{
		if ( view is null || body is null ) return null;
		if ( _known.TryGetValue( (view, body), out var pose ) ) return pose;
		try
		{
			pose = new( view, body );
		}
		catch ( KeyNotFoundException )
		{
			pose = null;
		}
		return _known[(view, body)] = pose;
	}

	/// <summary>Whether a model has any bone of an arm or a hand.</summary>
	internal static bool HasArms( Model model ) =>
		model.Bones.AllBones.Any( bone => bone.Name.StartsWith( "arm_" ) || bone.Name.StartsWith( "hand_" ) );

	ArmsPose( Model view, Model body )
	{
		var soldier = view.Bones.AllBones.ToDictionary( bone => bone.Name, StringComparer.OrdinalIgnoreCase );
		var own = body.Bones.AllBones.ToDictionary( bone => bone.Name );
		_arms = [.. "LR".Select( side => MakeArm( new( soldier, own, side ) ) )];
		var arms = "LR".Select( side => own[$"arm_upper_{side}"] ).ToArray();
		_others =
		[
			.. own.Values.Where( bone => !arms.Any( arm => IsUnder( bone, arm ) ) )
				.Select( bone => (bone.Index, Array.FindIndex( arms, arm => arm.Parent == bone )) )
		];
	}

	/// <summary>Whether a bone is another one or hangs from it, directly or through others.</summary>
	static bool IsUnder( BoneCollection.Bone bone, BoneCollection.Bone top )
	{
		for ( ; bone is not null; bone = bone.Parent )
			if ( bone == top ) return true;
		return false;
	}

	static Arm MakeArm( RestArm rest )
	{
		var theirUpper = rest.Theirs( "lowerarm" ).Position - rest.Theirs( "upperarm" ).Position;
		var theirLower = rest.Theirs( "hand" ).Position - rest.Theirs( "lowerarm" ).Position;
		var ourUpper = rest.Ours( "arm_lower" ).Position - rest.Ours( "arm_upper" ).Position;
		var ourLower = rest.Ours( "hand" ).Position - rest.Ours( "arm_lower" ).Position;
		// The axis that the elbow bends around says how an arm is twisted.
		Vector3 theirHinge = theirUpper.Cross( theirLower ), ourHinge = ourUpper.Cross( ourLower );

		// A citizen has no little finger.
		var digits = Digits.Where( digit => rest.Has( $"finger_{digit}_0" ) ).ToArray();
		if ( !digits.Contains( "index" ) || digits[^1] == "index" ) throw new KeyNotFoundException( "The hand has too few fingers" );
		var last = digits[^1];
		var palm = Palm( rest.Theirs( "hand" ), rest.Theirs( "index_01" ), rest.Theirs( $"{last}_01" ) )
			* Palm( rest.Ours( "hand" ), rest.Ours( "finger_index_0" ), rest.Ours( $"finger_{last}_0" ) ).Inverse;
		var knuckles = digits.Where( digit => digit != "thumb" ).ToArray();
		var arm = new Arm
		{
			Upper = rest.Follow( "arm_upper", "upperarm", Frame( theirUpper, theirHinge ) * Frame( ourUpper, ourHinge ).Inverse ),
			Lower = rest.Follow( "arm_lower", "lowerarm", Frame( theirLower, theirHinge ) * Frame( ourLower, ourHinge ).Inverse ),
			Hand = rest.Follow( "hand", "hand", palm ),
			UpperWay = rest.Ours( "arm_upper" ).PointToLocal( rest.Ours( "arm_lower" ).Position ),
			LowerWay = rest.Ours( "arm_lower" ).PointToLocal( rest.Ours( "hand" ).Position ),
			Wrist = rest.Ours( "arm_lower" ).Rotation.Inverse * rest.Ours( "hand" ).Rotation,
			Fingers = MakeFingers( rest, digits, palm, out var size ),
			Knuckles = [.. knuckles.Select( digit => rest.Soldier[$"{digit}_01_{rest.Side}"].Index )],
			Palm = rest.Ours( "hand" ).PointToLocal( Middle( knuckles.Select( digit => rest.Ours( $"finger_{digit}_0" ).Position ) ) ),
			Size = size,
			PalmBones = [.. digits.Where( digit => rest.Has( $"finger_{digit}_meta" ) ).Select( digit => MakePalmBone( rest, digit ) )]
		};
		arm.Twists = MakeTwists( rest, arm.LowerWay );
		arm.Hangers = MakeHangers( rest, arm );
		return arm;

		static Rotation Frame( Vector3 way, Vector3 up ) => Rotation.LookAt( way.Normal, up.Normal );
	}

	/// <summary>Has the three joints of each finger follow the soldier's.</summary>
	/// <param name="rest">Both arms at rest.</param>
	/// <param name="digits">The names of the fingers that the body has.</param>
	/// <param name="palm">The turn from the body's palm to the soldier's.</param>
	/// <param name="size">How many times as long as the body's fingers the soldier's are.</param>
	static Follower[] MakeFingers( RestArm rest, string[] digits, Rotation palm, out float size )
	{
		var fingers = new List<Follower>();
		float theirLength = 0, ourLength = 0;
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
					var theirs = rest.Theirs( Driver( joint + 1 ) ).Position - rest.Theirs( Driver( joint ) ).Position;
					var ours = rest.Ours( Bone( joint + 1 ) ).Position - rest.Ours( Bone( joint ) ).Position;
					align = Rotation.FromToRotation( palm * ours.Normal, theirs.Normal ) * palm;
					theirLength += theirs.Length;
					ourLength += ours.Length;
				}
				fingers.Add( rest.Follow( Bone( joint ), Driver( joint ), align ) );
			}
		}
		size = theirLength / ourLength;
		return [.. fingers];
	}

	static PalmBone MakePalmBone( RestArm rest, string digit )
	{
		var (meta, knuckle) = ($"finger_{digit}_meta", $"finger_{digit}_0");
		return new( rest.OurBone( meta ).Index, rest.Ours( "hand" ).ToLocal( rest.Ours( meta ) ),
			rest.OurBone( knuckle ).Index, rest.Ours( meta ).PointToLocal( rest.Ours( knuckle ).Position ).Normal );
	}

	/// <summary>The bones that twist the forearm. The nearer to the hand one is, the more of the hand's turn it takes.</summary>
	static TwistBone[] MakeTwists( RestArm rest, Vector3 lowerWay )
	{
		var lower = rest.OurBone( "arm_lower" );
		return [.. rest.Body.Values.Where( bone => bone.Parent == lower && bone.Name.Contains( "_twist" ) ).Select( bone =>
		{
			var place = lower.LocalTransform.ToLocal( bone.LocalTransform );
			return new TwistBone( bone.Index, place, Math.Clamp( place.Position.Dot( lowerWay ) / lowerWay.LengthSquared, 0, 1 ) );
		} )];
	}

	/// <summary>The bones of the arm that nothing else poses.</summary>
	static Hanger[] MakeHangers( RestArm rest, Arm arm )
	{
		int[] posed =
		[
			arm.Upper.Bone, arm.Lower.Bone, arm.Hand.Bone,
			.. arm.Fingers.Select( bone => bone.Bone ),
			.. arm.PalmBones.Select( bone => bone.Bone ),
			.. arm.Twists.Select( bone => bone.Bone )
		];
		var shoulder = rest.OurBone( "arm_upper" );
		return [.. rest.Body.Values.Where( bone => !posed.Contains( bone.Index ) && IsUnder( bone, shoulder ) ).OrderBy( Depth )
			.Select( bone => new Hanger( bone.Index, bone.Parent.Index, bone.Parent.LocalTransform.ToLocal( bone.LocalTransform ) ) )];

		static int Depth( BoneCollection.Bone bone ) => bone.Parent is null ? 0 : Depth( bone.Parent ) + 1;
	}

	/// <summary>The rotation of a palm, from the wrist and the first joints of the index finger and of the last finger.</summary>
	internal static Rotation Palm( Transform wrist, Transform index, Transform last )
	{
		Vector3 first = index.Position - wrist.Position, second = last.Position - wrist.Position;
		return Rotation.LookAt( first + second, first.Cross( second ) );
	}

	static Vector3 Middle( IEnumerable<Vector3> points )
	{
		var (sum, count) = (Vector3.Zero, 0);
		foreach ( var point in points ) (sum, count) = (sum + point, count + 1);
		return sum / count;
	}

	/// <summary>Works out where every bone of the player's body goes.</summary>
	/// <param name="view">Where the bones of the viewmodel are in the world.</param>
	/// <param name="body">Where those of the player's body go. This fills it in.</param>
	internal void Solve( ReadOnlySpan<Transform> view, Span<Transform> body )
	{
		foreach ( var arm in _arms )
		{
			// It matters more that the knuckles are in the same place than that the wrists are. So the hand is placed by its knuckles.
			var knuckles = Vector3.Zero;
			foreach ( var knuckle in arm.Knuckles ) knuckles += view[knuckle].Position;
			var hand = Turned( view, arm.Hand );
			var wrist = knuckles / arm.Knuckles.Length - hand * arm.Palm * arm.Size;
			body[arm.Hand.Bone] = new( wrist, hand, arm.Size );

			var elbow = Reach( view, arm.Lower, arm.LowerWay, wrist, arm.Size, ForearmStretch, body );
			Reach( view, arm.Upper, arm.UpperWay, elbow, arm.Size, UpperStretch, body );

			foreach ( var finger in arm.Fingers ) body[finger.Bone] = new( view[finger.Driver].Position, Turned( view, finger ), arm.Size );
			PosePalm( arm, body );
			PoseTwists( arm, hand, body );
			foreach ( var bone in arm.Hangers ) body[bone.Bone] = body[bone.Parent].ToWorld( bone.Rest );
		}

		// The rest of the body is shrunk to nothing, between the shoulders or in the shoulder that hangs from it.
		var middle = Nowhere( body );
		foreach ( var (bone, side) in _others ) body[bone] = side < 0 ? middle : body[_arms[side].Upper.Bone].WithScale( 0 );
	}

	/// <summary>Points the bones in the palm at the first joints of their fingers.</summary>
	static void PosePalm( Arm arm, Span<Transform> body )
	{
		foreach ( var bone in arm.PalmBones )
		{
			var rest = body[arm.Hand.Bone].ToWorld( bone.Rest );
			var toKnuckle = (body[bone.Knuckle].Position - rest.Position).Normal;
			body[bone.Bone] = rest.WithRotation( Rotation.FromToRotation( rest.Rotation * bone.Way, toKnuckle ) * rest.Rotation );
		}
	}

	/// <summary>Turns the bones that twist the forearm by their shares of the hand's turn around it.</summary>
	static void PoseTwists( Arm arm, Rotation hand, Span<Transform> body )
	{
		var forearm = body[arm.Lower.Bone];
		var axis = arm.LowerWay.Normal;
		var turn = forearm.Rotation.Inverse * hand * arm.Wrist.Inverse;
		var twist = 2 * MathF.Atan2( new Vector3( turn.x, turn.y, turn.z ).Dot( axis ), turn.w ).RadianToDegree();
		twist -= 360 * MathF.Round( twist / 360 );
		foreach ( var bone in arm.Twists )
		{
			var rest = forearm.ToWorld( bone.Rest );
			var rotation = forearm.Rotation * Rotation.FromAxis( axis, twist * bone.Share ) * bone.Rest.Rotation;
			body[bone.Bone] = rest.WithRotation( rotation );
		}
	}

	/// <summary>The rotation that the soldier's bone gives to the one that follows it.</summary>
	static Rotation Turned( ReadOnlySpan<Transform> view, Follower bone ) => view[bone.Driver].Rotation * bone.Carry;

	/// <summary>
	/// Places the upper arm or the forearm, so that it points from the joint where the soldier's starts to the joint where ours ends.
	/// </summary>
	/// <param name="view">Where the bones of the viewmodel are.</param>
	/// <param name="bone">The part of the arm.</param>
	/// <param name="way">From its start to its end, in its own space.</param>
	/// <param name="end">Where it ends in the world.</param>
	/// <param name="size">How large the arm is.</param>
	/// <param name="stretch">How many times longer than that the part can get.</param>
	/// <param name="body">Where the bones of the body go.</param>
	/// <returns>Where the part starts in the world.</returns>
	static Vector3 Reach( ReadOnlySpan<Transform> view, Follower bone, Vector3 way, Vector3 end, float size, float stretch,
		Span<Transform> body )
	{
		var reach = end - view[bone.Driver].Position;
		var length = way.Length;
		var scale = Math.Clamp( reach.Length / length, size, size * stretch );
		var turned = Turned( view, bone );
		turned = Rotation.FromToRotation( turned * way.Normal, reach.Normal ) * turned;
		var start = end - reach.Normal * length * scale;
		body[bone.Bone] = new( start, turned, scale );
		return start;
	}

	/// <summary>Where the parts of the body go that aren't shown: between the shoulders, in no size at all.</summary>
	internal Transform Nowhere( ReadOnlySpan<Transform> body ) =>
		new( (body[_arms[0].Upper.Bone].Position + body[_arms[1].Upper.Bone].Position) / 2, Rotation.Identity, 0 );
}
