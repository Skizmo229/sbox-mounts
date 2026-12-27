using System;

namespace Source1.Mcv;

/// <summary>
/// The gunner: getting on and off, where they aim, their hands on the grips, and the trigger that their machine sends to the host.
/// </summary>
public sealed partial class MountedGun
{
	/// <summary>Seconds after manning the gun before the gunner can walk off it.</summary>
	const float MinMannedTime = 0.5f;

	/// <summary>The body of the gunner whose hands are on the grips.</summary>
	SkinnedModelRenderer _gunnerBody;
	bool _wasTriggerSent;

	public override bool CanEnter( PlayerController player ) => !IsBroken && base.CanEnter( player );

	public override void UpdatePlayerAnimator( PlayerController controller, SkinnedModelRenderer renderer )
	{
		base.UpdatePlayerAnimator( controller, renderer );
		if ( !renderer.IsValid() || !Renderer.IsValid() ) return;
		if ( _gunnerBody != renderer ) ReleaseHands();
		_gunnerBody = renderer;
		PlaceHand( "ik.hand_left", "L_hand" );
		PlaceHand( "ik.hand_right", "R_hand" );
	}

	/// <summary>Puts one of the gunner's hands on a grip.</summary>
	/// <param name="hand">Name of the animation parameter that moves the hand.</param>
	/// <param name="grip">Name of the attachment on the gun's model.</param>
	void PlaceHand( string hand, string grip )
	{
		if ( Renderer.GetAttachment( grip ) is not { } gripTransform ) return;
		var parameters = _gunnerBody.Animation.Parameters;
		if ( parameters.TrySet( hand, _gunnerBody.WorldTransform.ToLocal( gripTransform ) ) ) parameters.TrySet( $"{hand}.enabled", true );
	}

	void ReleaseHands()
	{
		if ( _gunnerBody.IsValid() )
		{
			_gunnerBody.Animation.Parameters.TrySet( "ik.hand_left.enabled", false );
			_gunnerBody.Animation.Parameters.TrySet( "ik.hand_right.enabled", false );
		}
		_gunnerBody = null;
	}

	public override Transform CalculateEyeTransform( PlayerController player )
	{
		var eye = base.CalculateEyeTransform( player );
		// The game's own view of the gunner is an attachment of the gun.
		return Renderer.IsValid() && Renderer.GetAttachment( "camera" ) is { } camera ? eye.WithPosition( camera.Position ) : eye;
	}

	/// <summary>Where a gunner aims, as far as the gun goes that way.</summary>
	Angles GetAimAngles( PlayerController player )
	{
		var aim = player.EyeAngles.Normal;
		return new Angles( aim.pitch.Clamp( PitchRange.x, PitchRange.y ), aim.yaw.Clamp( YawRange.x, YawRange.y ), 0 );
	}

	/// <summary>Tells the host whether the gunner holds the trigger.</summary>
	[Rpc.Host]
	void SetTrigger( PlayerController player, bool down )
	{
		if ( !player.IsValid() || player != GetOccupant() ) return;
		if ( !GunFire.IsCalledBy( player ) ) return;
		_triggerOwner = down ? player : null;
	}
}
