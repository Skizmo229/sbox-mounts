using System;

namespace Source1.Mcv;

/// <summary>
/// What the holder sees of the gun: which clips the view model plays, where it is in the view, and the events in its clips.
/// </summary>
public partial class Firearm
{
	/// <summary>Seconds that an action without a clip takes.</summary>
	const float MissingClipDuration = 0.5f;

	bool? _isUnderbarrelWeapon;
	/// <summary>Whether the clips of a launcher under the barrel play. True for the weapon that is only such a launcher.</summary>
	bool UsesUnderbarrelClips => GrenadeMode && IsGrenadeUnderbarrel
		|| (_isUnderbarrelWeapon ??= ViewModelPrefab?.GetComponentInChildren<WeaponViewModel>( true ) is
			{ ClipSet: WeaponViewModel.ClipSets.Underbarrel });

	/// <summary>The clip for an activity in the gun's current mode, or null. Works in third person too, without a view model.</summary>
	internal string FindClip( string activity ) => WeaponViewModel.FindClip( this, UsesUnderbarrelClips ? activity + "_GL" : activity );

	/// <summary>Plays a clip, if there is one, and keeps the hands busy for a fraction of it. Returns its duration in seconds.</summary>
	private protected float PlayAction( string clip, float busyFraction = 1 )
	{
		var duration = GetClipDuration( clip );
		if ( duration > 0 ) (WeaponModel as ViewModel)?.OnThrow( clip );
		else duration = MissingClipDuration;
		_busyEnds = duration * busyFraction;
		return duration;
	}

	/// <summary>In seconds. 0 for null.</summary>
	float GetClipDuration( string clip ) => clip is null ? 0 : WeaponClips.Duration( Setup.ViewModel, clip );

	internal bool PlaysFirstDraw => _firstDraw.IsPlaying;
	internal override string SelectDrawClip() => _firstDraw.SelectClip( this );

	internal override string SelectIdleClip( WeaponClips clips )
	{
		if ( BipodDown ) return FindClip( "ACT_VM_DEPLOY" );
		return _nearWall ? FindClip( "ACT_VM_NEARWALL" ) : null;
	}

	internal override string SelectAttackClip( WeaponClips clips )
	{
		if ( _barrelsFired > 1 && FindClip( "ACT_VM_RECOIL1" ) is { } allBarrels ) return allBarrels;
		// The shared code has the clip for the last shot.
		if ( !IsPair && Clip1 == 0 && UsesPrimaryClip && clips.LastShot is not null && !BipodDown ) return null;
		return (WeaponModel as WeaponViewModel)?.PickShotClip( this );
	}

	/// <summary>The bolt or pump clip plays up to four times faster, to fit into what is left of the time between two shots.</summary>
	internal override float ThrowClipRate( string clip )
	{
		if ( Setup.ViewModel is not { } model ) return 1;
		if ( ModelSequences.Of( model ).Get( clip )?.Activity != "ACT_VM_BOLTPULL" ) return 1;
		var left = PrimaryDelay - TimeSinceShoot;
		return left > 0 ? Math.Clamp( WeaponClips.Duration( model, clip ) / left, 1, 4 ) : 1;
	}

	// Attack2 is left out, because the shared code would take aiming for an attack that goes on and never return to the idle.
	internal override bool ShouldPlayIdle =>
		!UsesPrimaryClip || IncrementalReloading || !(Input.Down( "attack1" ) || Input.Down( "reload" ));

	// The view model's own clips show the steps, so the shared code adds no bob.
	internal override ViewModelMotion.Settings MotionSettings => base.MotionSettings with { BobCycle = 0, TurnSway = 1.6f };
	internal override float ViewModelSway => MathX.Lerp( 1, 0.4f, AimFraction );
	// The game draws its view models with a field of view of 64 degrees from the hip and 54 degrees with the sights up.
	internal override float ViewModelFovOffset => 10 * AimFraction;

	internal override global::Transform ViewModelOffset( ViewModel model )
	{
		if ( ActiveScript is not { } script ) return global::Transform.Zero;
		var lean = _lean.ComputeOffset( Owner );
		return new( Vector3.Lerp( script.HipOffset, script.AimedOffset, AimFraction ) + ComputeSway( script ) + lean.Position,
			lean.Rotation * Rotation.Slerp( script.HipAngles.ToRotation(), script.AimedAngles.ToRotation(), AimFraction ) );
	}

	// The game's clips ask for their muzzle flash with an event. Those of the crossbow and the grenade launchers have none.
	internal override bool UseDefaultMuzzleFlash => false;
	internal override string ViewMuzzleAttachment => (WeaponModel as WeaponViewModel)?.ActiveMuzzle;

	internal override void OnViewModelSequenceEvent( ViewModel model, SourceModelSequenceData.Event e )
	{
		base.OnViewModelSequenceEvent( model, e );
		if ( model is not WeaponViewModel view || Script is not { } script ) return;
		view.OnAnimationEvent( this, e );
		switch ( e.Name )
		{
			case "AE_MUZZLEFLASH":
				FlashSmoke( view.ActiveMuzzle );
				break;
			// Both guns of a pair fired at once
			case "AE_MUZZLEFLASH2":
				foreach ( var muzzle in new[] { "muzzle", "muzzle2" } )
				{
					if ( view.Renderer.GetAttachmentObject( muzzle ) is not { IsValid: true } attachment ) continue;
					WeaponEffects.MuzzleFlash( Setup.FlashType, view.EffectAnchor( attachment ), true, MountContent.OfWeapon( this ),
						Setup.FlashScale, MuzzleFlashParticle );
					FlashSmoke( muzzle );
				}
				break;
			case "AE_CLIENT_EJECT_BRASS" when script.Shell is not null:
				view.EjectShell( new ScriptedShellEjection( script, e.Options?.Trim() is { Length: > 0 } side ? side : "eject" ) );
				break;
			case "AE_CLIENT_EJECT_MISC" when script.EjectedClip is { } clip:
				view.EjectShell( clip, e.Options?.Trim() );
				break;
		}

		void FlashSmoke( string muzzle )
		{
			if ( (AimFraction > 0.5f ? script.AimedFlashSmoke : script.FlashSmoke) is not { } smoke ) return;
			if ( view.Renderer.GetAttachmentObject( muzzle ) is not { IsValid: true } origin ) return;
			MountedEffects.Attach( smoke, view.EffectAnchor( origin ), MountContent.OfWeapon( this ) );
		}
	}
}
