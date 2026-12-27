namespace Source1.Mcv;

/// <summary>A hand of a player's body that follows the hand of a soldier's reload clip, by the IK of the player's own animation.</summary>
internal sealed class ReloadHand
{
	readonly SkinnedModelRenderer _body;
	readonly string _ikParameter;
	readonly string _shoulderBone;
	readonly string _handBone;
	/// <summary>From the soldier's hand to this one.</summary>
	readonly Rotation _rotationOffset;
	/// <summary>In the space of this hand.</summary>
	readonly Vector3 _palmCenter;
	/// <summary>In the space of the soldier's hand.</summary>
	readonly Vector3 _soldierPalmCenter;
	/// <summary>Largest distance from the shoulder to the wrist, in inches.</summary>
	readonly float _maxReach;
	/// <summary>The hand on the gun without a reload, in the space of the gun's main bone.</summary>
	Transform _grip;

	/// <summary>The hand on one side, or null for a body without a person's arm and fingers.</summary>
	/// <param name="side">L or R.</param>
	internal static ReloadHand Find( SkinnedModelRenderer body, char side, ReloadAnimationSet.HandRestPose soldier )
	{
		Transform? Rest( string name ) => body.Model.Bones.GetBone( $"{name}_{side}" )?.LocalTransform;
		if ( Rest( "hand" ) is not { } wrist || Rest( "finger_index_0" ) is not { } index || Rest( "finger_middle_0" ) is not { } middle )
			return null;
		// Some bodies have no little finger.
		if ( (Rest( "finger_pinky_0" ) ?? Rest( "finger_ring_0" )) is not { } last ) return null;
		if ( Rest( "arm_upper" ) is not { } shoulder || Rest( "arm_lower" ) is not { } elbow ) return null;
		var armLength = shoulder.Position.Distance( elbow.Position ) + elbow.Position.Distance( wrist.Position );
		return new( body, side, soldier, new( wrist, index, middle, last ), armLength );
	}

	ReloadHand( SkinnedModelRenderer body, char side, ReloadAnimationSet.HandRestPose soldier, ReloadAnimationSet.HandRestPose own,
		float armLength )
	{
		(_body, _shoulderBone, _handBone) = (body, $"arm_upper_{side}", $"hand_{side}");
		_ikParameter = side == 'L' ? "ik.hand_left" : "ik.hand_right";
		var turn = ArmRetargeter.ComputePalmRotation( soldier.Wrist, soldier.Index, soldier.Last )
			* ArmRetargeter.ComputePalmRotation( own.Wrist, own.Index, own.Last ).Inverse;
		_rotationOffset = soldier.Wrist.Rotation.Inverse * turn * own.Wrist.Rotation;
		_palmCenter = own.Wrist.PointToLocal( own.Middle.Position ) / 2;
		_soldierPalmCenter = soldier.Wrist.PointToLocal( soldier.Middle.Position ) / 2;
		// A fully straight arm looks stiff.
		const float maxStraightness = 0.97f;
		_maxReach = armLength * maxStraightness;
	}

	/// <summary>Moves the hand to the soldier's, as far as the arm reaches.</summary>
	/// <param name="gun">The gun's main bone in world space.</param>
	/// <param name="soldier">The soldier's hand in the space of that bone.</param>
	/// <returns>How far the hand is off, in world space.</returns>
	internal Vector3 FollowSoldier( Transform gun, Transform soldier )
	{
		var rotation = soldier.Rotation * _rotationOffset;
		// The palms go to the same place, whatever the size of the hands.
		return MoveTo( gun.ToWorld( new Transform( soldier.PointToWorld( _soldierPalmCenter ) - rotation * _palmCenter, rotation ) ) );
	}

	internal void RememberGrip( Transform gun )
	{
		if ( _body.TryGetBoneTransform( _handBone, out var hand ) ) _grip = gun.ToLocal( hand );
	}

	/// <summary>Keeps the hand where <see cref="RememberGrip"/> found it on the gun.</summary>
	internal void HoldGrip( Transform gun ) => MoveTo( gun.ToWorld( _grip ) );

	/// <summary>Moves the hand to a target in world space, as far as the arm reaches, and returns how far it is off.</summary>
	Vector3 MoveTo( Transform target )
	{
		var wanted = target.Position;
		if ( _body.TryGetBoneTransform( _shoulderBone, out var shoulder ) )
			target.Position = shoulder.Position + (wanted - shoulder.Position).ClampLength( _maxReach * _body.WorldScale.x );
		var parameters = _body.Animation.Parameters;
		if ( parameters.TrySet( _ikParameter, _body.WorldTransform.ToLocal( target ).WithScale( 1 ) ) )
			parameters.TrySet( $"{_ikParameter}.enabled", true );
		return target.Position - wanted;
	}

	/// <summary>Leaves the hand to the player's own animation again.</summary>
	internal void Release()
	{
		if ( _body.IsValid() ) _body.Animation.Parameters.TrySet( $"{_ikParameter}.enabled", false );
	}
}
