namespace Source1.Mcv;

/// <summary>
/// Keeps a gun in front of a player while the right hand is off it. A held gun hangs from that hand and would go along with it. Here it
/// moves with the chest instead, the way it does for the game's soldiers, and comes back to the hand in the end.
/// </summary>
internal sealed class FreeGun
{
	/// <summary>The bone of the body that the gun moves with.</summary>
	const string Chest = "spine_2";
	/// <summary>Seconds in which the gun goes back to the hand. The player's animation takes as long to let go of the hand.</summary>
	const float ReturnTime = 0.35f;

	readonly SkinnedModelRenderer _gun, _body;
	/// <summary>Where the gun is in the hand, and where it was on the chest at first.</summary>
	readonly Transform _held, _onChest;
	/// <summary>The main bone of the gun, in the space of its model.</summary>
	readonly Transform _bone;
	/// <summary>How the soldier has moved the gun from where it was at first, in the space it had there.</summary>
	Transform _moved = Transform.Zero;
	TimeSince? _returning;

	/// <summary>True once the gun is back in the hand.</summary>
	internal bool IsBack => _returning >= ReturnTime;

	/// <summary>Takes a gun off the hand, or gives null for a body without the chest of a person.</summary>
	internal static FreeGun Take( SkinnedModelRenderer gun, SkinnedModelRenderer body, Transform bone ) =>
		body.TryGetBoneTransform( Chest, out var chest ) ? new( gun, body, bone, chest ) : null;

	FreeGun( SkinnedModelRenderer gun, SkinnedModelRenderer body, Transform bone, Transform chest )
	{
		(_gun, _body, _bone, _held) = (gun, body, bone, gun.LocalTransform);
		_onChest = chest.ToLocal( gun.WorldTransform.ToWorld( bone ) );
	}

	/// <summary>Where the main bone of the gun is while it hangs from the chest, in the world.</summary>
	/// <param name="moved">How the soldier has moved the gun.</param>
	internal Transform Move( Transform moved )
	{
		_moved = moved;
		return _body.TryGetBoneTransform( Chest, out var chest )
			? chest.ToWorld( _onChest ).ToWorld( _moved ) : _gun.WorldTransform.ToWorld( _bone );
	}

	/// <summary>Lets the gun go back to the hand.</summary>
	internal void Return() => _returning ??= 0;

	/// <summary>Puts the gun in its place, once the body has its pose for this frame.</summary>
	internal void Place()
	{
		if ( !_gun.IsValid() || !_body.IsValid() ) return;
		var held = _gun.GameObject.Parent.WorldTransform.ToWorld( _held );
		var free = Move( _moved ).ToWorld( _bone.ToLocal( Transform.Zero ) );
		var back = _returning is { } since ? (since / ReturnTime).Clamp( 0, 1 ) : 0;
		_gun.WorldTransform = Transform.Lerp( free, held, back, true ).WithScale( held.Scale );
	}

	/// <summary>Puts the gun back into the hand at once.</summary>
	internal void Drop()
	{
		if ( _gun.IsValid() ) _gun.LocalTransform = _held;
	}
}
