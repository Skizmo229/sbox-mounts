namespace Source1.Mcv;

/// <summary>
/// Throwing a knife with the reload key. A tap throws it right away. If the player holds the key, the knife is drawn back first, and leaves
/// when they let go.
/// </summary>
public sealed partial class Melee
{
	/// <summary>Whether the knife can be thrown. Other blades have a clip for it too, but the game lets only these two be thrown.</summary>
	internal bool CanThrow => Script?.ClassName?.ToLowerInvariant() is "weapon_ak47_bayonet" or "weapon_m7_bayonet";

	/// <summary>Seconds that reload is held before the hand starts to draw back, and seconds that drawing back takes.</summary>
	const float HoldFor = 0.25f, DrawTime = 0.3f;
	/// <summary>Seconds from letting go until the knife leaves the hand, after a tap and with the hand drawn back.</summary>
	const float TapLeaves = 0.16666f, HeldLeaves = 0.06666f;
	/// <summary>The knife's speed forward and up as it leaves the hand, in units a second.</summary>
	const float ThrowSpeed = 1000, ThrowLift = 100;
	/// <summary>The steps of a throw while the key is held.</summary>
	enum ThrowSteps { Pressed, DrawingBack, DrawnBack }
	/// <summary>The time since the player pressed reload, or null while they aren't throwing.</summary>
	TimeSince? _sinceReload;
	/// <summary>When the knife leaves the hand, or null while it isn't about to.</summary>
	TimeUntil? _leaves;
	ThrowSteps _throwStep;

	/// <summary>Runs each frame: takes a throw from one step to the next.</summary>
	void UpdateThrow()
	{
		if ( !LocalPlayer || !IsActive || !CanThrow ) return;
		if ( _leaves is { } leaves )
		{
			SetNextFire( 0.4f );
			if ( leaves > 0 ) return;
			_leaves = null;
			Release( Owner.EyeTransform.ForwardRay.Forward );
			return;
		}
		if ( _sinceReload is not { } held )
		{
			if ( !Input.Pressed( "reload" ) || Input.Down( "use" ) || IsDeploying || NextPrimaryFire > 0 ) return;
			_sinceReload = 0;
			_throwStep = ThrowSteps.Pressed;
			SetNextFire( 0.1f );
			return;
		}
		SetNextFire( 0.1f );
		if ( _throwStep == ThrowSteps.Pressed && Input.Down( "reload" ) )
		{
			if ( held < HoldFor ) return;
			_throwStep = ThrowSteps.DrawingBack;
			Pose( "ACT_VM_THROW_START" );
			return;
		}
		if ( _throwStep == ThrowSteps.DrawingBack && held >= HoldFor + DrawTime )
		{
			_throwStep = ThrowSteps.DrawnBack;
			Pose( "ACT_VM_THROW_LOOP" );
		}
		// If the player lets go while the hand is on its way back, it still goes all the way before the knife is thrown.
		if ( Input.Down( "reload" ) || _throwStep == ThrowSteps.DrawingBack ) return;
		_sinceReload = null;
		var isDrawnBack = _throwStep == ThrowSteps.DrawnBack;
		_leaves = isDrawnBack ? HeldLeaves : TapLeaves;
		Pose( isDrawnBack ? "ACT_VM_THROW_END" : "ACT_VM_THROW" );
	}

	/// <summary>On the host: drops the knife itself with the speed of a throw. Whoever finds it can pick it up.</summary>
	[Rpc.Host( NetFlags.OwnerOnly )]
	void Release( Vector3 forward )
	{
		if ( !CanThrow || !HasOwner || !Inventory.IsValid() || Inventory.ActiveItem != this ) return;
		var thrower = Owner.GameObject;
		var velocity = forward.Normal * ThrowSpeed + Vector3.Up * ThrowLift + Owner.Velocity * 0.5f;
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
			body.AngularVelocity = WorldRotation.Right * -ThrownKnife.Tumble.DegreeToRadian();
		}
		GetOrAddComponent<ThrownKnife>().Begin( thrower, mount );
	}
}
