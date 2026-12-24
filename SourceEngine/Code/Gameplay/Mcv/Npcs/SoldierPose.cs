using System;

namespace Source1.Mcv;

/// <summary>
/// Puts one of the game's soldiers in the pose of the body that a player has in the Sandbox game, bone by bone. Every way that the player
/// holds something, sits or stumbles then works for the soldier too. The soldier is taller than the player and has longer arms, so the
/// soldier is scaled to the player's size, and the hands and feet are moved to where the player's are.
/// </summary>
internal sealed class SoldierPose
{
	/// <summary>What the names of the soldier's main bones start with.</summary>
	const string Prefix = "ValveBiped.Bip01_";
	/// <summary>The share of a hand's twist that the end of the sleeve follows, as measured in the game's own clips.</summary>
	const float SleeveTwist = 0.6f;
	/// <summary>The poses worked out so far, by pair of models. Null for a pair that doesn't work.</summary>
	static readonly Dictionary<(Model Body, Model Soldier), SoldierPose> _known = [];

	/// <summary>A bone of the soldier's.</summary>
	/// <param name="Parent">The soldier's bone that it hangs from, or -1.</param>
	/// <param name="Offset">Its place at rest, in the space of the parent, at the player's size.</param>
	/// <param name="Turn">Its rotation at rest, in the space of the parent.</param>
	/// <param name="Driver">The player's bone that turns it, or -1 for a bone that only follows its parent.</param>
	/// <param name="Carry">The rotation from the driver's to its own.</param>
	record struct Joint( int Parent, Vector3 Offset, Rotation Turn, int Driver, Rotation Carry );

	/// <summary>An arm or a leg.</summary>
	/// <param name="Upper">The soldier's upper arm or thigh.</param>
	/// <param name="Lower">The soldier's forearm or calf.</param>
	/// <param name="End">The soldier's hand or foot.</param>
	/// <param name="Elbow">The player's forearm or calf, which starts at the elbow or knee.</param>
	/// <param name="Tip">The player's hand or foot.</param>
	/// <param name="Reach">The spot at the player's hand or foot that the soldier's has to get to, in the space
	/// of the player's hand or foot.</param>
	/// <param name="Grip">The spot at the soldier's hand or foot that has to get there, in the space of the soldier's hand or foot.</param>
	readonly record struct Limb( int Upper, int Lower, int End, int Elbow, int Tip, Vector3 Reach, Vector3 Grip );

	readonly Joint[] _joints;
	// The bones in an order that has every parent before what hangs from it.
	readonly int[] _order;
	readonly Limb[] _limbs;
	/// <summary>
	/// The bones at the ends of the sleeves, each with the forearm and the hand. Sleeve and Palm are the rotations at rest of the sleeve's
	/// end and of the hand, in the space of the forearm. Axis points along the forearm to the hand.
	/// </summary>
	readonly (int Bone, int Arm, int Hand, Rotation Sleeve, Rotation Palm, Vector3 Axis)[] _wrists;
	// The player's pelvis, and where the soldier's is from it, in its space.
	readonly int _hips;
	readonly Vector3 _hipOffset;
	/// <summary>The player's size as a share of the soldier's.</summary>
	readonly float _size;
	// The rotations and places of the soldier's bones in the world, which Solve fills in.
	readonly Rotation[] _turns;
	readonly Vector3[] _places;

	/// <summary>The pose for a pair of models, or null if the player's body isn't built like a person's.</summary>
	internal static SoldierPose Of( Model body, Model soldier )
	{
		if ( body is null || soldier is null ) return null;
		if ( _known.TryGetValue( (body, soldier), out var pose ) ) return pose;
		try { pose = new( body, soldier ); }
		catch ( KeyNotFoundException ) { pose = null; }
		return _known[(body, soldier)] = pose;
	}

	SoldierPose( Model body, Model soldier )
	{
		var rest = new RestPoses( body, soldier );
		_size = rest.Size;
		_turns = new Rotation[rest.BoneCount];
		_places = new Vector3[rest.BoneCount];
		_limbs = [rest.Arm( 'L' ), rest.Leg( 'L' ), rest.Arm( 'R' ), rest.Leg( 'R' )];
		(_hips, _hipOffset) = rest.Hips();
		_joints = rest.Joints();

		int Depth( int bone ) => _joints[bone].Parent is >= 0 and var parent ? Depth( parent ) + 1 : 0;
		_order = [.. Enumerable.Range( 0, rest.BoneCount ).OrderBy( Depth )];
		_wrists = rest.Wrists();
	}

	/// <summary>
	/// Works out how the two bodies compare, from their bones at rest. "Theirs" are the player's bones, and "own" are the soldier's.
	/// </summary>
	sealed class RestPoses
	{
		const string Sides = "LR";

		readonly Dictionary<string, BoneCollection.Bone> _theirs, _own;
		readonly BoneCollection.Bone[] _bones;
		/// <summary>
		/// For each of the soldier's bones that follows one of the player's: the player's bone, and how much the soldier's
		/// has to turn from its rest to point the way that the player's does.
		/// </summary>
		readonly Dictionary<string, (string Bone, Rotation Align)> _drivers = new();

		/// <summary>The player's size as a share of the soldier's, by the height of the head.</summary>
		internal float Size { get; }
		internal int BoneCount => _bones.Length;

		internal RestPoses( Model body, Model soldier )
		{
			_theirs = body.Bones.AllBones.ToDictionary( bone => bone.Name );
			_bones = soldier.Bones.AllBones.ToArray();
			_own = _bones.ToDictionary( bone => bone.Name );
			Size = Their( "head" ).Position.z / Own( "Head1" ).Position.z;

			Follow( "Pelvis", "pelvis" );
			Follow( "Spine", "spine_0" );
			Follow( "Spine1", "spine_1" );
			Follow( "Spine2", "spine_2" );
			Follow( "Spine4", "spine_2" );
			Follow( "Neck1", "neck_0" );
			Follow( "Head1", "head" );
			foreach ( var side in Sides )
			{
				FollowLimbs( side );
				FollowHand( side );
			}
		}

		Transform Own( string name ) => _own[Prefix + name].LocalTransform;
		Transform Their( string name ) => _theirs[name].LocalTransform;
		int OwnIndex( string name ) => _own[Prefix + name].Index;

		/// <summary>Has one of the soldier's bones turn with one of the player's.</summary>
		void Follow( string name, string bone, Rotation? align = null ) => _drivers[Prefix + name] = (bone, align ?? Rotation.Identity);

		/// <summary>
		/// The turn that makes the way between two of the soldier's bones point like the way between two of the player's.
		/// </summary>
		/// <param name="first">A turn that is done before that.</param>
		Rotation Along( string from, string to, string bone, string next, Rotation? first = null )
		{
			var turn = first ?? Rotation.Identity;
			var own = turn * (Own( to ).Position - Own( from ).Position).Normal;
			return Rotation.FromToRotation( own, (Their( next ).Position - Their( bone ).Position).Normal ) * turn;
		}

		void FollowLimbs( char side )
		{
			Follow( $"{side}_Clavicle", $"clavicle_{side}",
				Along( $"{side}_Clavicle", $"{side}_UpperArm", $"clavicle_{side}", $"arm_upper_{side}" ) );
			Follow( $"{side}_UpperArm", $"arm_upper_{side}",
				Along( $"{side}_UpperArm", $"{side}_Forearm", $"arm_upper_{side}", $"arm_lower_{side}" ) );
			Follow( $"{side}_Forearm", $"arm_lower_{side}",
				Along( $"{side}_Forearm", $"{side}_Hand", $"arm_lower_{side}", $"hand_{side}" ) );
			Follow( $"{side}_Thigh", $"leg_upper_{side}",
				Along( $"{side}_Thigh", $"{side}_Calf", $"leg_upper_{side}", $"leg_lower_{side}" ) );
			Follow( $"{side}_Calf", $"leg_lower_{side}",
				Along( $"{side}_Calf", $"{side}_Foot", $"leg_lower_{side}", $"ankle_{side}" ) );
			// Both bodies stand flat on their feet at rest.
			Follow( $"{side}_Foot", $"ankle_{side}" );
			Follow( $"{side}_Toe0", $"ball_{side}" );
		}

		void FollowHand( char side )
		{
			// A citizen has four fingers on a hand. The soldier's little finger then does as the one beside it.
			var lastFinger = _theirs.ContainsKey( $"finger_pinky_0_{side}" ) ? "pinky" : "ring";
			string[] fingers = ["thumb", "index", "middle", "ring", lastFinger];
			// The fingers curl around the palm, which the two bodies hold differently at rest.
			var palm = Palm( Their( $"hand_{side}" ), Their( $"finger_index_0_{side}" ), Their( $"finger_{lastFinger}_0_{side}" ) )
				* Palm( Own( $"{side}_Hand" ), Own( $"{side}_Finger1" ), Own( $"{side}_Finger{(lastFinger == "ring" ? 3 : 4)}" ) ).Inverse;
			Follow( $"{side}_Hand", $"hand_{side}", palm );
			for ( var finger = 0; finger < fingers.Length; finger++ )
			{
				var align = palm;
				for ( var joint = 0; joint < 3; joint++ )
				{
					string Name( int at ) => $"{side}_Finger{finger}{(at == 0 ? "" : at.ToString())}";
					string Bone( int at ) => $"finger_{fingers[finger]}_{at}_{side}";
					// The last joint has no next one to point to, and turns like the joint before it.
					if ( joint < 2 ) align = Along( Name( joint ), Name( joint + 1 ), Bone( joint ), Bone( joint + 1 ), palm );
					Follow( Name( joint ), Bone( joint ), align );
				}
			}
		}

		/// <summary>Which way a palm faces: forward is along the fingers, and up is at a right angle to the palm.</summary>
		static Rotation Palm( Transform wrist, Transform index, Transform pinky )
		{
			var first = index.Position - wrist.Position;
			var last = pinky.Position - wrist.Position;
			return Rotation.LookAt( first + last, first.Cross( last ) );
		}

		internal Limb Arm( char side )
		{
			// Something held sits between the wrist and the knuckles, so that spot of both hands has to be in one place.
			var theirHand = Their( $"hand_{side}" );
			var theirPalm = Vector3.Lerp( theirHand.Position, Their( $"finger_middle_0_{side}" ).Position, 0.5f );
			var ownHand = Own( $"{side}_Hand" );
			var ownPalm = Vector3.Lerp( ownHand.Position, Own( $"{side}_Finger2" ).Position, 0.5f );
			return new( OwnIndex( $"{side}_UpperArm" ), OwnIndex( $"{side}_Forearm" ), OwnIndex( $"{side}_Hand" ),
				_theirs[$"arm_lower_{side}"].Index, _theirs[$"hand_{side}"].Index,
				theirHand.PointToLocal( theirPalm ), ownHand.PointToLocal( ownPalm ) * Size );
		}

		internal Limb Leg( char side )
		{
			// Boots have thicker soles than bare feet, so the soldier's ankle is higher.
			var ankle = Their( $"ankle_{side}" );
			var sole = Vector3.Up * (Own( $"{side}_Foot" ).Position.z * Size - ankle.Position.z);
			return new( OwnIndex( $"{side}_Thigh" ), OwnIndex( $"{side}_Calf" ), OwnIndex( $"{side}_Foot" ),
				_theirs[$"leg_lower_{side}"].Index, _theirs[$"ankle_{side}"].Index,
				ankle.Rotation.Inverse * sole, Vector3.Zero );
		}

		/// <summary>The player's pelvis, and where the soldier's is from it, in its space.</summary>
		internal (int Bone, Vector3 Offset) Hips()
		{
			var pelvis = Their( "pelvis" );
			return (_theirs["pelvis"].Index, pelvis.Rotation.Inverse * (Own( "Pelvis" ).Position * Size - pelvis.Position));
		}

		/// <summary>All of the soldier's bones, by their number.</summary>
		internal Joint[] Joints()
		{
			var joints = new Joint[_bones.Length];
			foreach ( var bone in _bones )
			{
				var rest = bone.LocalTransform;
				var parent = ParentOf( bone );
				var hang = parent?.LocalTransform ?? global::Transform.Zero;
				var driver = _drivers.TryGetValue( bone.Name, out var follow ) ? _theirs[follow.Bone] : null;
				var carry = driver is null ? Rotation.Identity : driver.LocalTransform.Rotation.Inverse * follow.Align * rest.Rotation;
				joints[bone.Index] = new( parent?.Index ?? -1, hang.PointToLocal( rest.Position ) * Size,
					hang.Rotation.Inverse * rest.Rotation, driver?.Index ?? -1, carry );
			}
			return joints;
		}

		/// <summary>The bone that one of the soldier's bones has to move with, or null for the pelvis.</summary>
		BoneCollection.Bone ParentOf( BoneCollection.Bone bone )
		{
			// In the files, the head's second bone hangs from the hips, and the game's own clips move it along with the head.
			if ( bone.Name == "head_0" ) return _own[Prefix + "Head1"];
			if ( bone.Parent is { } parent ) return parent;
			return bone.Name == Prefix + "Pelvis" ? null : _own[Prefix + "Pelvis"];
		}

		/// <summary>The ends of the sleeves, for the bodies that have bones for them.</summary>
		internal (int Bone, int Arm, int Hand, Rotation Sleeve, Rotation Palm, Vector3 Axis)[] Wrists() =>
			[.. Sides.Where( side => _own.ContainsKey( $"{Prefix}{side}_Wrist" ) ).Select( side =>
			{
				Transform arm = Own( $"{side}_Forearm" ), hand = Own( $"{side}_Hand" ), wrist = Own( $"{side}_Wrist" );
				return (OwnIndex( $"{side}_Wrist" ), OwnIndex( $"{side}_Forearm" ), OwnIndex( $"{side}_Hand" ),
					arm.Rotation.Inverse * wrist.Rotation, arm.Rotation.Inverse * hand.Rotation, arm.PointToLocal( hand.Position ).Normal);
			} )];
	}

	/// <summary>Works out where every bone of the soldier goes. Runs every frame.</summary>
	/// <param name="body">The player's bones in the world.</param>
	/// <param name="scale">The size of the player, where 1 is the usual one.</param>
	/// <param name="soldier">Gets the world transforms of the soldier's bones.</param>
	internal void Solve( ReadOnlySpan<Transform> body, float scale, Span<Transform> soldier )
	{
		// Turns every bone like the player's, and hangs each on its parent.
		foreach ( var bone in _order )
		{
			var joint = _joints[bone];
			_turns[bone] = joint.Driver >= 0 ? body[joint.Driver].Rotation * joint.Carry : _turns[joint.Parent] * joint.Turn;
			_places[bone] = joint.Parent >= 0
				? _places[joint.Parent] + _turns[joint.Parent] * joint.Offset * scale
				: body[_hips].Position + body[_hips].Rotation * _hipOffset * scale;
		}

		// Moves the hands and feet to the player's, and bends the elbows and knees to fit.
		foreach ( var limb in _limbs )
		{
			var from = _places[limb.Upper];
			var tip = body[limb.Tip];
			var target = tip.Position + tip.Rotation * limb.Reach * scale - _turns[limb.End] * limb.Grip * scale;
			float upper = _joints[limb.Lower].Offset.Length * scale, lower = _joints[limb.End].Offset.Length * scale;
			var reach = target - from;
			// The hand or foot can't get farther than the straight limb, nor nearer than the folded one.
			var distance = Math.Clamp( reach.Length, Math.Abs( upper - lower ) + 0.01f, upper + lower - 0.01f );
			var way = reach.Normal;
			// The elbow or knee bends to the side that the player's does.
			var bend = body[limb.Elbow].Position - from;
			bend = (bend - way * bend.Dot( way )).Normal;
			// How far along the line to the target the elbow or knee is. The rest is Pythagoras.
			var along = (upper * upper - lower * lower + distance * distance) / (2 * distance);
			var middle = from + way * along + bend * MathF.Sqrt( Math.Max( upper * upper - along * along, 0 ) );
			Point( limb.Upper, limb.Lower, middle - from );
			_places[limb.Lower] = middle;
			var end = from + way * distance;
			Point( limb.Lower, limb.End, end - middle );
			_places[limb.End] = end;
		}

		// Moves everything that hangs from an arm or a leg to where that went.
		foreach ( var bone in _order )
		{
			var joint = _joints[bone];
			if ( joint.Parent < 0 || IsLimb( bone ) ) continue;
			if ( joint.Driver < 0 ) _turns[bone] = _turns[joint.Parent] * joint.Turn;
			_places[bone] = _places[joint.Parent] + _turns[joint.Parent] * joint.Offset * scale;
		}

		// Turns the end of each sleeve part of the way with the hand, around the forearm.
		foreach ( var (bone, arm, hand, sleeve, palm, axis) in _wrists )
		{
			var turned = _turns[arm].Inverse * _turns[hand] * palm.Inverse;
			// The part of the hand's turn that is around the forearm.
			var twist = new Vector3( turned.x, turned.y, turned.z ).Dot( axis );
			var twistAngle = 2 * MathF.Atan( twist / turned.w ).RadianToDegree();
			_turns[bone] = _turns[arm] * Rotation.FromAxis( axis, twistAngle * SleeveTwist ) * sleeve;
		}

		for ( var bone = 0; bone < soldier.Length; bone++ ) soldier[bone] = new( _places[bone], _turns[bone], _size * scale );
	}

	/// <summary>Whether a bone's place was already set as the lower part or the end of an arm or a leg.</summary>
	bool IsLimb( int bone )
	{
		foreach ( var limb in _limbs )
			if ( bone == limb.Lower || bone == limb.End ) return true;
		return false;
	}

	/// <summary>Turns a bone so that the next one lies in a direction from it.</summary>
	void Point( int bone, int next, Vector3 way ) =>
		_turns[bone] = Rotation.FromToRotation( (_turns[bone] * _joints[next].Offset).Normal, way.Normal ) * _turns[bone];
}
