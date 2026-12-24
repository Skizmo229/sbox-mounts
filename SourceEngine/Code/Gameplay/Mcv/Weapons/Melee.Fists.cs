using System;

namespace Source1.Mcv;

/// <summary>
/// Bare fists. Attack1 punches with one hand, and attack2 with the other when the player lets go of it. Each hand has its own pace. If the
/// player holds attack2 for a moment, that fist is drawn back for a punch that hurts far more and knocks the gun out of someone's hands.
/// </summary>
public sealed partial class Melee
{
	/// <summary>The punch of attack1, the punch of attack2, and the one with the fist drawn back.</summary>
	public enum Punches { First, Other, Power }

	/// <summary>Seconds that attack2 is held before the fist starts to go back, and seconds until it is ready then.</summary>
	const float DrawBackAfter = 0.25f, DrawBackTime = 0.3f;
	/// <summary>How far a punch reaches, and half its width, in units. The game's code has these and ignores the script's reach.</summary>
	const float PunchReach = 48, PunchWidth = 2;
	/// <summary>
	/// The damage of a punch with the fist drawn back, the seconds until the next punch after it, and the seconds that any other punch
	/// takes longer when it hits.
	/// </summary>
	const float PowerDamage = 50, PowerRest = 1, HitRest = 0.3f;
	/// <summary>Seconds from the start of a punch until the blow is heard.</summary>
	const float PunchLands = 0.075f;

	/// <summary>The time since attack2 was pressed, or null while it isn't held.</summary>
	TimeSince? _fistHeld;
	/// <summary>When the fist is all the way back, and whether it is.</summary>
	TimeUntil _fistReady;
	bool _fistPowered;
	/// <summary>When the blow of the last punch is heard, or null if there is none to hear, and its sound.</summary>
	TimeUntil? _punchLands;
	string _punchSound;

	/// <summary>Whether the fist is drawn back or on its way, for everyone who sees the body.</summary>
	[Sync] public bool FistDrawn { get; set; }
	/// <summary>How far the fist on the body is drawn back, from 0 to 1.</summary>
	float _fistPose;

	/// <summary>Runs each frame: draws the fist back while attack2 is held, and punches when the player lets go.</summary>
	void UpdateFists()
	{
		if ( !Input.Down( "attack2" ) )
		{
			if ( _fistHeld is null ) return;
			var power = _fistPowered;
			LowerFist();
			if ( power ) Punch( Punches.Power );
			else if ( NextSecondaryFire <= 0 ) Punch( Punches.Other );
			return;
		}
		if ( _fistHeld is not { } held )
		{
			if ( !IsDeploying ) _fistHeld = 0;
			return;
		}
		if ( !FistDrawn )
		{
			if ( held < DrawBackAfter || NextPrimaryFire > 0 ) return;
			FistDrawn = true;
			_fistReady = DrawBackTime;
			Pose( "ACT_VM_FISTS_CHARGE_START" );
		}
		else if ( !_fistPowered && _fistReady <= 0 )
		{
			_fistPowered = true;
			Pose( "ACT_VM_FISTS_CHARGE_LOOP" );
		}
	}

	/// <summary>Ends drawing the fist back, whether it was ready or not.</summary>
	void LowerFist()
	{
		_fistHeld = null;
		_fistPowered = false;
		if ( !IsProxy ) FistDrawn = false;
	}

	/// <summary>Punches, and hurts what is in the way.</summary>
	void Punch( Punches punch )
	{
		if ( Script is not { } script ) return;
		var aim = AimRay;
		var trace = Scene.Trace.Ray( aim, PunchReach ).IgnoreGameObjectHierarchy( AimIgnoreRoot ).AsBullet();
		var hit = trace.Run();
		if ( !hit.Hit ) hit = trace.Size( BBox.FromPositionAndSize( Vector3.Zero, PunchWidth * 2 ) ).Run();
		var rest = PrimaryDelay + (hit.Hit ? HitRest : 0);
		switch ( punch )
		{
			case Punches.First: SetNextPrimaryFire( rest ); break;
			case Punches.Other: SetNextSecondaryFire( rest ); break;
			default: SetNextFire( PowerRest ); break;
		}
		var clip = punch switch
		{
			Punches.First => hit.Hit ? "ACT_VM_SECONDARYATTACK" : "ACT_VM_MISSCENTER2",
			Punches.Other => hit.Hit ? "ACT_VM_PRIMARYATTACK" : "ACT_VM_MISSCENTER1",
			_ => "ACT_VM_FISTS_CHARGE_END"
		};
		ShowPunch( punch );
		var viewClip = WeaponViewModel.Clip( this, clip );
		// The sound of the swing is in the clips themselves.
		MeleeSwingEffects( hit.StartPosition, hit.EndPosition, alternate: false, playSound: false, clip: viewClip );
		if ( HasOwner ) KickView( Firearm.Jolt( script ) );
		if ( !hit.Hit ) return;
		var power = punch == Punches.Power;
		_punchLands = PunchLands;
		_punchSound = HitSound( power, hit.GameObject );
		var damage = power ? PowerDamage : Damage * (HasOwner ? RunStrength : 1);
		MeleeHit( hit, damage, damage * DamageForce.ImpulsePerDamage, "" );
		if ( power && hit.GameObject.GetComponentInParent<PlayerController>() is { } victim ) Disarm( victim );
	}

	/// <summary>Plays the sound of the blow when its time has come.</summary>
	void UpdatePunch()
	{
		if ( _punchLands is not { } lands || lands > 0 ) return;
		_punchLands = null;
		PunchLanded( _punchSound );
	}

	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	void PunchLanded( string sound ) => Sounds.PlayWeaponSound( this, sound );

	/// <summary>On the host: knocks a gun out of someone's hands. Anything else they may hold stays there.</summary>
	[Rpc.Host( NetFlags.OwnerOnly )]
	void Disarm( PlayerController victim )
	{
		if ( Kind != Kinds.Fists || !HasOwner || !victim.IsValid() ) return;
		if ( victim.WorldPosition.Distance( Owner.WorldPosition ) > PunchReach * 3 ) return;
		if ( victim.GetComponent<BaseInventoryComponent>() is { ActiveItem: Firearm gun } inventory ) inventory.Drop( gun );
	}

	/// <summary>Shows everyone the punch on the holder's body, with the right hand for it.</summary>
	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	void ShowPunch( Punches punch ) => HumanWeaponPose.ChooseSwing( this, Holder?.Renderer, (int)punch );

	protected override void UpdateBodyAnimations( SkinnedModelRenderer body )
	{
		base.UpdateBodyAnimations( body );
		if ( Kind != Kinds.Fists || HoldGraph is null ) return;
		_fistPose = _fistPose.Approach( FistDrawn ? 1 : 0, Time.Delta / (FistDrawn ? DrawBackTime : 0.1f) );
		body.Animation.Parameters.TrySet( "holdtype_pose", _fistPose );
	}

	/// <summary>Forgets everything about punches, for when the fists are put away.</summary>
	void ReleaseFists()
	{
		LowerFist();
		_punchLands = null;
		if ( _fistPose > 0 ) Holder?.Renderer?.Animation.Parameters.TrySet( "holdtype_pose", 0f );
		_fistPose = 0;
	}
}
