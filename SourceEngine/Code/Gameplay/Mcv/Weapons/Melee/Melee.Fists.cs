namespace Source1.Mcv;

/// <summary>
/// Fists. Attack1 punches with one hand, and attack2 with the other as soon as it is let go. Each hand has its own cooldown. Holding
/// attack2 draws that fist back for a charged punch, which hurts far more and knocks a gun out of the victim's hands.
/// </summary>
public sealed partial class Melee
{
	/// <summary>The punch of attack1, that of attack2, and the one with the fist drawn back. The poses go by this order.</summary>
	public enum Punches { Primary, Secondary, Charged }

	/// <summary>Seconds that attack2 has to be held before the fist goes back.</summary>
	const float FistDrawDelay = 0.25f;
	/// <summary>Seconds that the fist then takes to go back.</summary>
	const float FistDrawTime = 0.3f;
	// The game's code has its own reach and width for punches and ignores the script's reach.
	const float PunchReach = 48;
	const float PunchHalfWidth = 2;
	const float ChargedPunchDamage = 50;
	/// <summary>Seconds until the next punch after a charged one.</summary>
	const float ChargedPunchInterval = 1;
	/// <summary>Seconds that any other punch takes longer if it hits.</summary>
	const float PunchHitDelay = 0.3f;
	/// <summary>Seconds from the start of a punch until its sound.</summary>
	const float PunchImpactDelay = 0.075f;

	/// <summary>Whether the fist is drawn back or on its way there. Everyone sees it on the body.</summary>
	[Sync] public bool FistDrawn { get; set; }

	/// <summary>Time since attack2 was pressed. Null while it isn't held.</summary>
	TimeSince? _sinceFistHeld;
	TimeUntil _fistDrawEnds;
	bool _isFistCharged;
	/// <summary>When the last punch's sound is due. Null if there is none to play.</summary>
	TimeUntil? _punchImpact;
	/// <summary>The sound's name in the weapon's script.</summary>
	string _punchSoundRole;
	/// <summary>How far the body's fist is drawn back, from 0 to 1.</summary>
	float _fistPose;

	void UpdateFists()
	{
		if ( !Input.Down( "attack2" ) )
		{
			if ( _sinceFistHeld is null ) return;
			var isCharged = _isFistCharged;
			LowerFist();
			if ( isCharged ) Punch( Punches.Charged );
			else if ( NextSecondaryFire <= 0 ) Punch( Punches.Secondary );
			return;
		}
		if ( _sinceFistHeld is not { } held )
		{
			if ( !IsDeploying ) _sinceFistHeld = 0;
			return;
		}
		if ( !FistDrawn )
		{
			if ( held < FistDrawDelay || NextPrimaryFire > 0 ) return;
			FistDrawn = true;
			_fistDrawEnds = FistDrawTime;
			PlayActivity( "ACT_VM_FISTS_CHARGE_START" );
		}
		else if ( !_isFistCharged && _fistDrawEnds <= 0 )
		{
			_isFistCharged = true;
			PlayActivity( "ACT_VM_FISTS_CHARGE_LOOP" );
		}
	}

	void LowerFist()
	{
		_sinceFistHeld = null;
		_isFistCharged = false;
		if ( !IsProxy ) FistDrawn = false;
	}

	/// <summary>For when the fists are put away.</summary>
	void ResetFists()
	{
		LowerFist();
		_punchImpact = null;
		if ( _fistPose > 0 ) Holder?.Renderer?.Animation.Parameters.TrySet( "holdtype_pose", 0f );
		_fistPose = 0;
	}

	void Punch( Punches punch )
	{
		if ( Script is not { } script ) return;
		var aim = AimRay;
		var trace = Scene.Trace.Ray( aim, PunchReach ).IgnoreGameObjectHierarchy( AimIgnoreRoot ).AsBullet();
		var hit = trace.Run();
		if ( !hit.Hit ) hit = trace.Size( BBox.FromPositionAndSize( Vector3.Zero, PunchHalfWidth * 2 ) ).Run();
		var interval = PrimaryDelay + (hit.Hit ? PunchHitDelay : 0);
		switch ( punch )
		{
			case Punches.Primary: SetNextPrimaryFire( interval ); break;
			case Punches.Secondary: SetNextSecondaryFire( interval ); break;
			default: SetNextFire( ChargedPunchInterval ); break;
		}
		var clip = punch switch
		{
			Punches.Primary => hit.Hit ? "ACT_VM_SECONDARYATTACK" : "ACT_VM_MISSCENTER2",
			Punches.Secondary => hit.Hit ? "ACT_VM_PRIMARYATTACK" : "ACT_VM_MISSCENTER1",
			_ => "ACT_VM_FISTS_CHARGE_END"
		};
		ShowPunch( punch );
		var viewClip = WeaponViewModel.FindClip( this, clip );
		// The sound of the swing is in the animation.
		MeleeSwingEffects( hit.StartPosition, hit.EndPosition, alternate: false, playSound: false, clip: viewClip );
		if ( HasOwner ) KickView( Firearm.RandomKick( script ) );
		if ( !hit.Hit ) return;
		var isCharged = punch == Punches.Charged;
		_punchImpact = PunchImpactDelay;
		_punchSoundRole = HitSoundRole( isCharged, hit.GameObject );
		var damage = isCharged ? ChargedPunchDamage : Damage * (HasOwner ? RunDamageScale : 1);
		MeleeHit( hit, damage, damage * DamageForce.ImpulsePerDamage, "" );
		if ( isCharged && hit.GameObject.GetComponentInParent<PlayerController>() is { } victim ) Disarm( victim );
	}

	void UpdatePunchSound()
	{
		if ( _punchImpact is not { } impact || impact > 0 ) return;
		_punchImpact = null;
		PlayPunchSound( _punchSoundRole );
	}

	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	void PlayPunchSound( string role ) => Sounds.PlayWeaponSound( this, role );

	/// <summary>Knocks a gun out of someone's hands. Whatever else they hold stays there.</summary>
	[Rpc.Host( NetFlags.OwnerOnly )]
	void Disarm( PlayerController victim )
	{
		if ( Kind != Kinds.Fists || !HasOwner || !victim.IsValid() ) return;
		if ( victim.WorldPosition.Distance( Owner.WorldPosition ) > PunchReach * 3 ) return;
		if ( victim.GetComponent<BaseInventoryComponent>() is { ActiveItem: Firearm gun } inventory ) inventory.Drop( gun );
	}

	/// <summary>Plays the punch on the holder's body, with the correct hand.</summary>
	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	void ShowPunch( Punches punch ) => HumanWeaponPose.SelectSwing( this, Holder?.Renderer, (int)punch );

	protected override void UpdateBodyAnimations( SkinnedModelRenderer body )
	{
		base.UpdateBodyAnimations( body );
		if ( Kind != Kinds.Fists || HoldGraph is null ) return;
		_fistPose = _fistPose.Approach( FistDrawn ? 1 : 0, Time.Delta / (FistDrawn ? FistDrawTime : 0.1f) );
		body.Animation.Parameters.TrySet( "holdtype_pose", _fistPose );
	}
}
