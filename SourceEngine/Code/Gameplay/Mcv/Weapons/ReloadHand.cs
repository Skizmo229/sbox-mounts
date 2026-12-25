namespace Source1.Mcv;

/// <summary>One hand of a player's body, which goes along with a soldier's hand while a gun is reloaded.</summary>
internal sealed class ReloadHand
{
	readonly SkinnedModelRenderer _body;
	/// <summary>What the player's animation moves the hand with.</summary>
	readonly string _parameter;
	/// <summary>The bone that the arm hangs from.</summary>
	readonly string _shoulder;
	/// <summary>The turn from the soldier's hand to this one.</summary>
	readonly Rotation _carry;
	/// <summary>The middle of the palm, in the space of the hand, for this hand and for the soldier's.</summary>
	readonly Vector3 _palm, _soldierPalm;
	/// <summary>How far the wrist gets from the shoulder, in inches.</summary>
	readonly float _reach;
	/// <summary>The bone of the hand.</summary>
	readonly string _hand;
	/// <summary>Where the hand holds the gun when no reload plays, in the space of the gun's main bone.</summary>
	Transform _grip;

	/// <summary>Finds the hand on one side, or null for a body without one like a person's.</summary>
	/// <param name="body">The player's body.</param>
	/// <param name="side">L or R.</param>
	/// <param name="soldier">The soldier's hand on that side, at rest.</param>
	internal static ReloadHand Find( SkinnedModelRenderer body, char side, ReloadClips.RestHand soldier )
	{
		Transform? Rest( string name ) => body.Model.Bones.GetBone( $"{name}_{side}" )?.LocalTransform;
		if ( Rest( "hand" ) is not { } wrist || Rest( "finger_index_0" ) is not { } index || Rest( "finger_middle_0" ) is not { } middle )
			return null;
		// Some bodies have four fingers on a hand.
		if ( (Rest( "finger_pinky_0" ) ?? Rest( "finger_ring_0" )) is not { } last ) return null;
		if ( Rest( "arm_upper" ) is not { } shoulder || Rest( "arm_lower" ) is not { } elbow ) return null;
		return new( body, side, soldier, (wrist, index, middle, last), (shoulder, elbow) );
	}

	ReloadHand( SkinnedModelRenderer body, char side, ReloadClips.RestHand soldier,
		(Transform Wrist, Transform Index, Transform Middle, Transform Last) own, (Transform Shoulder, Transform Elbow) arm )
	{
		(_body, _shoulder, _hand) = (body, $"arm_upper_{side}", $"hand_{side}");
		_parameter = side == 'L' ? "ik.hand_left" : "ik.hand_right";
		var turn = ArmsPose.Palm( soldier.Wrist, soldier.Index, soldier.Last ) * ArmsPose.Palm( own.Wrist, own.Index, own.Last ).Inverse;
		_carry = soldier.Wrist.Rotation.Inverse * turn * own.Wrist.Rotation;
		_palm = own.Wrist.PointToLocal( own.Middle.Position ) / 2;
		_soldierPalm = soldier.Wrist.PointToLocal( soldier.Middle.Position ) / 2;
		// A straight arm looks stiff, so it stays a little bent.
		const float bent = 0.97f;
		var elbow = arm.Elbow.Position;
		_reach = (arm.Shoulder.Position.Distance( elbow ) + elbow.Distance( own.Wrist.Position )) * bent;
	}

	/// <summary>Moves the hand to where the soldier's is, as far as the arm reaches.</summary>
	/// <param name="gun">Where the main bone of the gun is, in the world.</param>
	/// <param name="soldier">Where the soldier's hand is, in the space of that bone.</param>
	/// <returns>How far the hand is from where the soldier's would be, in the world.</returns>
	internal Vector3 Move( Transform gun, Transform soldier )
	{
		var turn = soldier.Rotation * _carry;
		// The palms are in the same place, whatever the size of the hands.
		return Reach( gun.ToWorld( new Transform( soldier.PointToWorld( _soldierPalm ) - turn * _palm, turn ) ) );
	}

	/// <summary>Remembers where the hand holds the gun.</summary>
	/// <param name="gun">Where the main bone of the gun is, in the world.</param>
	internal void RememberGrip( Transform gun )
	{
		if ( _body.TryGetBoneTransform( _hand, out var hand ) ) _grip = gun.ToLocal( hand );
	}

	/// <summary>Keeps the hand where it held the gun at first.</summary>
	/// <param name="gun">Where the main bone of the gun is, in the world.</param>
	internal void HoldGrip( Transform gun ) => Reach( gun.ToWorld( _grip ) );

	/// <summary>Moves the hand to a place in the world, as far as the arm reaches, and gives how far it is from there.</summary>
	Vector3 Reach( Transform target )
	{
		var wanted = target.Position;
		if ( _body.TryGetBoneTransform( _shoulder, out var shoulder ) )
			target.Position = shoulder.Position + (wanted - shoulder.Position).ClampLength( _reach * _body.WorldScale.x );
		var parameters = _body.Animation.Parameters;
		if ( parameters.TrySet( _parameter, _body.WorldTransform.ToLocal( target ).WithScale( 1 ) ) )
			parameters.TrySet( $"{_parameter}.enabled", true );
		return target.Position - wanted;
	}

	/// <summary>Leaves the hand to the player's own animation again.</summary>
	internal void Release()
	{
		if ( _body.IsValid() ) _body.Animation.Parameters.TrySet( $"{_parameter}.enabled", false );
	}
}
