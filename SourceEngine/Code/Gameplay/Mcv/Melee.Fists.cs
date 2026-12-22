using System;

namespace Source1.Mcv;

/// <summary>
/// Bare fists. Attack1 punches with one hand and attack2 with the other, when it's let go, each at its own pace. Attack2 held for a
/// moment draws that fist back for a punch that hurts far more and knocks the gun out of someone's hands.
/// </summary>
public sealed partial class Melee
{
	public enum Punches { First, Other, Power }

	// Held this long the fist is drawn back, and this much later it's ready.
	const float DrawBackAfter = 0.25f, DrawBackTime = 0.3f;
	// The game's code has these instead of the script's reach.
	const float PunchReach = 48, PunchWidth = 2;
	const float PowerDamage = 50, PowerRest = 1, HitRest = 0.3f;
	// The blow is heard a little after the punch starts.
	const float PunchLands = 0.075f;

	TimeSince? _fistHeld;
	TimeUntil _fistReady;
	bool _fistPowered;
	TimeUntil? _punchLands;
	string _punchSound;

	/// <summary>Whether the fist is drawn back, for everyone who sees it.</summary>
	[Sync] public bool FistDrawn { get; set; }
	float _fistPose;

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

	void LowerFist()
	{
		_fistHeld = null;
		_fistPowered = false;
		if ( !IsProxy ) FistDrawn = false;
	}

	void Punch( Punches punch )
	{
		if ( Script is not { } script ) return;
		var aim = AimRay;
		var trace = Scene.Trace.Ray( aim, PunchReach ).IgnoreGameObjectHierarchy( AimIgnoreRoot ).WithoutTags( "trigger", "playercontroller" ).WithCollisionRules( "bullet" ).UseHitboxes();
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
		// The clips have the sound of the swing in them.
		MeleeSwingEffects( hit.StartPosition, hit.EndPosition, alternate: false, playSound: false, clip: Setup.ViewModel is { } model ? WeaponViewModel.Clip( ModelSequences.Of( model ), clip ) : null );
		if ( HasOwner ) KickView( Firearm.Jolt( script ) );
		if ( !hit.Hit ) return;
		var someone = Npcs.IsCharacter( hit.GameObject );
		var power = punch == Punches.Power;
		_punchLands = PunchLands;
		_punchSound = (power, someone) switch { (true, true) => "special1", (true, false) => "special2", (false, true) => "melee_hit", _ => "melee_hit_world" };
		var damage = power ? PowerDamage : Damage * (HasOwner ? RunStrength : 1);
		MeleeHit( hit, damage, damage * DamageForce.ImpulsePerDamage, "" );
		if ( power && hit.GameObject.GetComponentInParent<PlayerController>() is { } victim ) Disarm( victim );
	}

	void UpdatePunch()
	{
		if ( _punchLands is not { } lands || lands > 0 ) return;
		_punchLands = null;
		PunchLanded( _punchSound );
	}

	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	void PunchLanded( string sound ) => Sounds.PlayWeaponSound( this, sound );

	/// <summary>Only guns are knocked away. What else someone may hold stays in their hands.</summary>
	[Rpc.Host( NetFlags.OwnerOnly )]
	void Disarm( PlayerController victim )
	{
		if ( Kind != Kinds.Fists || !HasOwner || !victim.IsValid() || victim.WorldPosition.Distance( Owner.WorldPosition ) > PunchReach * 3 ) return;
		if ( victim.GetComponent<BaseInventoryComponent>() is { ActiveItem: Firearm gun } inventory ) inventory.Drop( gun );
	}

	/// <summary>Everyone sees the fist it's thrown with.</summary>
	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	void ShowPunch( Punches punch ) => HumanWeaponPose.ChooseSwing( this, Holder?.Renderer, (int)punch );

	protected override void UpdateBodyAnimations( SkinnedModelRenderer body )
	{
		base.UpdateBodyAnimations( body );
		if ( Kind != Kinds.Fists || HoldGraph is null ) return;
		_fistPose = _fistPose.Approach( FistDrawn ? 1 : 0, Time.Delta / (FistDrawn ? DrawBackTime : 0.1f) );
		body.Animation.Parameters.TrySet( "holdtype_pose", _fistPose );
	}

	void ReleaseFists()
	{
		LowerFist();
		_punchLands = null;
		if ( _fistPose > 0 ) Holder?.Renderer?.Animation.Parameters.TrySet( "holdtype_pose", 0f );
		_fistPose = 0;
	}
}
