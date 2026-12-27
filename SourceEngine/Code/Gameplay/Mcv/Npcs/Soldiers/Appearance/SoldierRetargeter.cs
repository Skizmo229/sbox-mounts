using System;

namespace Source1.Mcv;

/// <summary>
/// Retargets the pose of a Sandbox player's body to one of the game's soldiers, so that everything the player's animations do works for the
/// soldier too. The soldier is taller and has longer arms. It is therefore scaled to the player's size, and inverse kinematics put its
/// hands and feet where the player's are.
/// </summary>
internal sealed partial class SoldierRetargeter
{
	const string BonePrefix = "ValveBiped.Bip01_";
	/// <summary>Share of the hand's twist that the end of the sleeve follows. Measured in the game's own clips.</summary>
	const float SleeveTwistFraction = 0.6f;
	/// <summary>Null for a pair that can't be retargeted.</summary>
	static readonly Dictionary<(Model Body, Model Soldier), SoldierRetargeter> _cache = [];

	/// <summary>A bone of the soldier's.</summary>
	/// <param name="Parent">Index of the soldier's bone that it moves with, or -1.</param>
	/// <param name="RestOffset">Position at rest in the parent's space, at the player's size.</param>
	/// <param name="RestRotation">Rotation at rest in the parent's space.</param>
	/// <param name="PlayerBone">Index of the player's bone that turns it, or -1 for a bone that only follows its parent.</param>
	/// <param name="PlayerToSoldier">Rotation from the player's bone to this one.</param>
	readonly record struct Joint( int Parent, Vector3 RestOffset, Rotation RestRotation, int PlayerBone, Rotation PlayerToSoldier );

	/// <summary>
	/// An arm or a leg, by the indices of its bones: upper arm, forearm and hand, or thigh, calf and foot. The two contacts are the points
	/// that have to meet, each in the space of its own hand or foot.
	/// </summary>
	readonly record struct Limb( int Upper, int Lower, int End,
		int PlayerLower, int PlayerEnd, Vector3 PlayerContact, Vector3 SoldierContact );

	/// <summary>The end of a sleeve, which twists with the hand. The bones are indices.</summary>
	/// <param name="RestRotation">The bone's rotation at rest in the forearm's space.</param>
	/// <param name="HandRestRotation">The hand's rotation at rest in the forearm's space.</param>
	/// <param name="Axis">Along the forearm to the hand, in the forearm's space.</param>
	readonly record struct Wrist( int Bone, int Forearm, int Hand, Rotation RestRotation, Rotation HandRestRotation, Vector3 Axis );

	readonly Joint[] _joints;
	/// <summary>Bone indices in an order that has every parent before its children.</summary>
	readonly int[] _parentsFirst;
	readonly Limb[] _limbs;
	readonly Wrist[] _wrists;
	readonly int _playerPelvis;
	/// <summary>From the player's pelvis to the soldier's, in the space of the player's.</summary>
	readonly Vector3 _pelvisOffset;
	/// <summary>Player's size divided by the soldier's.</summary>
	readonly float _sizeRatio;
	// World transforms of the soldier's bones, which Solve works on.
	readonly Rotation[] _rotations;
	readonly Vector3[] _positions;

	/// <summary>The retargeter for a pair of models, or null if the player's body lacks the bones of a person.</summary>
	internal static SoldierRetargeter Get( Model body, Model soldier )
	{
		if ( body is null || soldier is null ) return null;
		if ( _cache.TryGetValue( (body, soldier), out var retargeter ) ) return retargeter;
		try { retargeter = new( body, soldier ); }
		catch ( KeyNotFoundException ) { retargeter = null; }
		return _cache[(body, soldier)] = retargeter;
	}

	SoldierRetargeter( Model body, Model soldier )
	{
		var rest = new RestPoses( body, soldier );
		_sizeRatio = rest.SizeRatio;
		_rotations = new Rotation[rest.BoneCount];
		_positions = new Vector3[rest.BoneCount];
		_limbs = [rest.CreateArm( 'L' ), rest.CreateLeg( 'L' ), rest.CreateArm( 'R' ), rest.CreateLeg( 'R' )];
		(_playerPelvis, _pelvisOffset) = rest.GetPelvis();
		_joints = rest.CreateJoints();

		int Depth( int bone ) => _joints[bone].Parent is >= 0 and var parent ? Depth( parent ) + 1 : 0;
		_parentsFirst = [.. Enumerable.Range( 0, rest.BoneCount ).OrderBy( Depth )];
		_wrists = rest.CreateWrists();
	}

	/// <summary>Computes the soldier's pose for this frame.</summary>
	/// <param name="body">World transforms of the player's bones.</param>
	/// <param name="scale">The player's scale.</param>
	/// <param name="soldier">Receives the world transforms of the soldier's bones.</param>
	internal void Solve( ReadOnlySpan<Transform> body, float scale, Span<Transform> soldier )
	{
		FollowPlayer( body, scale );
		foreach ( var limb in _limbs ) SolveLimb( limb, body, scale );
		MoveAttachedBones( scale );
		foreach ( var wrist in _wrists ) TwistSleeve( wrist );
		for ( var bone = 0; bone < soldier.Length; bone++ ) soldier[bone] = new( _positions[bone], _rotations[bone], _sizeRatio * scale );
	}

	/// <summary>Turns every bone like the player's, and attaches it to its parent.</summary>
	void FollowPlayer( ReadOnlySpan<Transform> body, float scale )
	{
		foreach ( var bone in _parentsFirst )
		{
			var joint = _joints[bone];
			_rotations[bone] = joint.PlayerBone >= 0
				? body[joint.PlayerBone].Rotation * joint.PlayerToSoldier
				: _rotations[joint.Parent] * joint.RestRotation;
			_positions[bone] = joint.Parent >= 0
				? _positions[joint.Parent] + _rotations[joint.Parent] * joint.RestOffset * scale
				: body[_playerPelvis].Position + body[_playerPelvis].Rotation * _pelvisOffset * scale;
		}
	}

	/// <summary>
	/// Moves a hand or foot to the player's, and bends the elbow or knee to fit. This is inverse kinematics of two bones: the law of
	/// cosines gives how far along the line to the target the joint between them is.
	/// </summary>
	void SolveLimb( Limb limb, ReadOnlySpan<Transform> body, float scale )
	{
		var from = _positions[limb.Upper];
		var tip = body[limb.PlayerEnd];
		var target = tip.Position + tip.Rotation * limb.PlayerContact * scale - _rotations[limb.End] * limb.SoldierContact * scale;
		var upper = _joints[limb.Lower].RestOffset.Length * scale;
		var lower = _joints[limb.End].RestOffset.Length * scale;
		var reach = target - from;
		// Between the folded and the straight limb.
		var distance = Math.Clamp( reach.Length, Math.Abs( upper - lower ) + 0.01f, upper + lower - 0.01f );
		var direction = reach.Normal;
		// The elbow or knee points the way that the player's does.
		var bend = body[limb.PlayerLower].Position - from;
		bend = (bend - direction * bend.Dot( direction )).Normal;
		var projection = (upper * upper - lower * lower + distance * distance) / (2 * distance);
		var elbow = from + direction * projection + bend * MathF.Sqrt( Math.Max( upper * upper - projection * projection, 0 ) );
		AimBone( limb.Upper, limb.Lower, elbow - from );
		_positions[limb.Lower] = elbow;
		var end = from + direction * distance;
		AimBone( limb.Lower, limb.End, end - elbow );
		_positions[limb.End] = end;
	}

	/// <summary>Moves everything that is attached to an arm or a leg along with it.</summary>
	void MoveAttachedBones( float scale )
	{
		foreach ( var bone in _parentsFirst )
		{
			var joint = _joints[bone];
			if ( joint.Parent < 0 || IsPlacedByLimb( bone ) ) continue;
			if ( joint.PlayerBone < 0 ) _rotations[bone] = _rotations[joint.Parent] * joint.RestRotation;
			_positions[bone] = _positions[joint.Parent] + _rotations[joint.Parent] * joint.RestOffset * scale;
		}
	}

	/// <summary>Turns the end of a sleeve part of the way with the hand, around the forearm.</summary>
	void TwistSleeve( Wrist wrist )
	{
		var turned = _rotations[wrist.Forearm].Inverse * _rotations[wrist.Hand] * wrist.HandRestRotation.Inverse;
		// Only the part of the rotation around the forearm.
		var twist = new Vector3( turned.x, turned.y, turned.z ).Dot( wrist.Axis );
		var twistAngle = 2 * MathF.Atan( twist / turned.w ).RadianToDegree();
		_rotations[wrist.Bone] = _rotations[wrist.Forearm]
			* Rotation.FromAxis( wrist.Axis, twistAngle * SleeveTwistFraction ) * wrist.RestRotation;
	}

	/// <summary>Whether <see cref="SolveLimb"/> has placed a bone.</summary>
	bool IsPlacedByLimb( int bone )
	{
		foreach ( var limb in _limbs )
			if ( bone == limb.Lower || bone == limb.End ) return true;
		return false;
	}

	/// <summary>Turns a bone so that the next one lies in this direction from it.</summary>
	void AimBone( int bone, int next, Vector3 direction )
	{
		var current = _rotations[bone] * _joints[next].RestOffset;
		_rotations[bone] = Rotation.FromToRotation( current.Normal, direction.Normal ) * _rotations[bone];
	}
}
