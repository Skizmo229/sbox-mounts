namespace Source1.Mcv;

/// <summary>
/// Throwing a knife with reload. A tap throws it right away. Holding the key draws the knife back first and throws it when the key is let
/// go.
/// </summary>
public sealed partial class Melee
{
	/// <summary>Seconds that reload has to be held before the hand draws back.</summary>
	const float ThrowHoldDelay = 0.25f;
	/// <summary>Seconds that the hand then takes to draw back.</summary>
	const float ThrowDrawTime = 0.3f;
	/// <summary>Seconds until the knife leaves the hand after a tap.</summary>
	const float TapReleaseDelay = 0.16666f;
	/// <summary>The same with the hand drawn back.</summary>
	const float DrawnReleaseDelay = 0.06666f;
	const float ThrowSpeed = 1000;
	/// <summary>Added straight up.</summary>
	const float ThrowUpwardSpeed = 100;

	/// <summary>The stages of a throw while the key is held.</summary>
	enum ThrowSteps { Pressed, DrawingBack, DrawnBack }

	ThrowSteps _throwStep;
	/// <summary>Null while no throw has begun.</summary>
	TimeSince? _sinceThrowPressed;
	/// <summary>When the knife leaves the hand. Null while it isn't about to.</summary>
	TimeUntil? _knifeRelease;

	/// <summary>Other blades have an animation for it too, but the game only lets these two be thrown.</summary>
	internal bool CanThrow => Script?.RulesName?.ToLowerInvariant() is "weapon_ak47_bayonet" or "weapon_m7_bayonet";

	void UpdateThrow()
	{
		if ( !IsLocalPlayer || !IsActive || !CanThrow ) return;
		if ( _knifeRelease is { } release )
		{
			SetNextFire( 0.4f );
			if ( release > 0 ) return;
			_knifeRelease = null;
			ThrowKnife( Owner.EyeTransform.ForwardRay.Forward );
			return;
		}
		if ( _sinceThrowPressed is not { } held )
		{
			if ( !Input.Pressed( "reload" ) || Input.Down( "use" ) || IsDeploying || NextPrimaryFire > 0 ) return;
			_sinceThrowPressed = 0;
			_throwStep = ThrowSteps.Pressed;
			SetNextFire( 0.1f );
			return;
		}
		SetNextFire( 0.1f );
		if ( _throwStep == ThrowSteps.Pressed && Input.Down( "reload" ) )
		{
			if ( held < ThrowHoldDelay ) return;
			_throwStep = ThrowSteps.DrawingBack;
			PlayActivity( "ACT_VM_THROW_START" );
			return;
		}
		if ( _throwStep == ThrowSteps.DrawingBack && held >= ThrowHoldDelay + ThrowDrawTime )
		{
			_throwStep = ThrowSteps.DrawnBack;
			PlayActivity( "ACT_VM_THROW_LOOP" );
		}
		// If the key is let go while the hand is drawing back, the hand finishes that first.
		if ( Input.Down( "reload" ) || _throwStep == ThrowSteps.DrawingBack ) return;
		_sinceThrowPressed = null;
		var isDrawnBack = _throwStep == ThrowSteps.DrawnBack;
		_knifeRelease = isDrawnBack ? DrawnReleaseDelay : TapReleaseDelay;
		PlayActivity( isDrawnBack ? "ACT_VM_THROW_END" : "ACT_VM_THROW" );
	}

	/// <summary>Drops the knife itself with the speed of a throw, so whoever finds it can pick it up.</summary>
	[Rpc.Host( NetFlags.OwnerOnly )]
	void ThrowKnife( Vector3 forward )
	{
		if ( !CanThrow || !HasOwner || !Inventory.IsValid() || Inventory.ActiveItem != this ) return;
		var thrower = Owner.GameObject;
		var velocity = forward.Normal * ThrowSpeed + Vector3.Up * ThrowUpwardSpeed + Owner.Velocity * 0.5f;
		var from = Owner.EyeTransform.Position + forward.Normal * 5;
		var mount = MountContent.OfWeapon( this );
		Inventory.Drop( this );
		if ( HasOwner ) return;
		WorldPosition = from;
		WorldRotation = Rotation.LookAt( velocity );
		Transform.ClearInterpolation();
		if ( GetComponent<Rigidbody>( true ) is { } body )
		{
			body.EnhancedCcd = true;
			body.Velocity = velocity;
			body.AngularVelocity = WorldRotation.Right * -ThrownKnife.TumbleSpeed.DegreeToRadian();
		}
		GetOrAddComponent<ThrownKnife>().Launch( thrower, mount );
	}
}
