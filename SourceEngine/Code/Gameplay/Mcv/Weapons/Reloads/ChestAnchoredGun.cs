namespace Source1.Mcv;

/// <summary>
/// Keeps a gun in front of a player while the right hand, which it normally hangs from, is off it. It moves with the chest instead, as it
/// does for the game's soldiers, and returns to the hand at the end of the reload.
/// </summary>
internal sealed class ChestAnchoredGun
{
	const string ChestBone = "spine_2";
	/// <summary>Seconds in which the gun returns to the hand. The player's animation takes as long to let go of the hand.</summary>
	const float ReturnTime = 0.35f;

	readonly SkinnedModelRenderer _gun, _body;
	/// <summary>The gun's transform in the hand.</summary>
	readonly Transform _inHand;
	/// <summary>The transform of the gun's main bone in the space of the chest, when the gun left the hand.</summary>
	readonly Transform _onChest;
	/// <summary>The gun's main bone in the space of its model.</summary>
	readonly Transform _gunBone;
	/// <summary>How the soldier's animation has moved the gun since then, in the space of <see cref="_onChest"/>.</summary>
	Transform _soldierOffset = Transform.Zero;
	TimeSince? _sinceReturn;

	internal bool HasReturned => _sinceReturn >= ReturnTime;

	/// <summary>Null for a body without a person's chest.</summary>
	internal static ChestAnchoredGun TryCreate( SkinnedModelRenderer gun, SkinnedModelRenderer body, Transform bone ) =>
		body.TryGetBoneTransform( ChestBone, out var chest ) ? new( gun, body, bone, chest ) : null;

	ChestAnchoredGun( SkinnedModelRenderer gun, SkinnedModelRenderer body, Transform bone, Transform chest )
	{
		(_gun, _body, _gunBone, _inHand) = (gun, body, bone, gun.LocalTransform);
		_onChest = chest.ToLocal( gun.WorldTransform.ToWorld( bone ) );
	}

	/// <summary>Moves the gun like the soldier's animation does, and returns its main bone in world space.</summary>
	internal Transform SetOffset( Transform soldierOffset )
	{
		_soldierOffset = soldierOffset;
		return _body.TryGetBoneTransform( ChestBone, out var chest )
			? chest.ToWorld( _onChest ).ToWorld( _soldierOffset ) : _gun.WorldTransform.ToWorld( _gunBone );
	}

	internal void ReturnToHand() => _sinceReturn ??= 0;

	/// <summary>Runs once the body has its pose for this frame.</summary>
	internal void UpdateTransform()
	{
		if ( !_gun.IsValid() || !_body.IsValid() ) return;
		var held = _gun.GameObject.Parent.WorldTransform.ToWorld( _inHand );
		var free = SetOffset( _soldierOffset ).ToWorld( _gunBone.ToLocal( Transform.Zero ) );
		var back = _sinceReturn is { } since ? (since / ReturnTime).Clamp( 0, 1 ) : 0;
		_gun.WorldTransform = Transform.Lerp( free, held, back, true ).WithScale( held.Scale );
	}

	/// <summary>Puts the gun back into the hand at once.</summary>
	internal void SnapToHand()
	{
		if ( _gun.IsValid() ) _gun.LocalTransform = _inHand;
	}
}
