using System;

namespace Source1.Mcv;

/// <summary>
/// A Military Conflict: Vietnam gun. Holding attack2 brings its sights up: the viewmodel blends to its aimed clips, the cone
/// and recoil to the script's aimed ones, and the view narrows.
/// </summary>
public partial class Firearm : Csgo.Firearm, PlayerController.IEvents
{
	const float DefaultFov = 90;
	const float SprintFov = 0.025f;
	// How fast the sights start up and down, in whole ways a second, at a script speed of 1. They slow down on the way: up takes 0.5 s, down 0.33 s.
	const float RaiseSpeed = 4, LowerSpeed = 6;
	// The viewmodels' aimed walk is authored up to 130 units a second, of 276 at the hip.
	const float AimedMoveScale = 130 / 276f;

	protected ScriptWeapon Script => Setup.Data as ScriptWeapon;
	protected bool LocalPlayer => HasOwner && !NpcControlled && !Owner.IsProxy;
	protected virtual bool CanAim => Firing is { CanAim: true };

	readonly WorldDress _dress = new();
	readonly Scope _scope = new();
	readonly StrafeLean _lean = new();
	float _raise;
	bool _aiming, _sprintedOut;

	/// <summary>How far the sights are up.</summary>
	internal float Aim => _raise;

	protected override void OnUpdate()
	{
		base.OnUpdate();
		ApplyGrenadeMode();
		_dress.Update( this );
		_firstDraw.Update( this );
		UpdateShotEffects();
		if ( !LocalPlayer || !IsActive || Script is not { } script )
		{
			LowerSights();
			return;
		}

		UpdateHandling( script );
		// Use and attack2 together are the special attack instead, unless the sights are up already.
		var other = _contextHeld || !_aiming && Input.Down( "use" ) && HasSpecialKey( script );
		// Breaking into a sprint takes the sights down. They come back when the sprint ends, or when they're asked for again.
		if ( _aiming && SprintsNow && Input.AnalogMove.x > 0 && Input.Pressed( Owner.AltMoveButton ) ) _sprintedOut = true;
		else if ( !Sprinting || !Input.Down( "attack2" ) ) _sprintedOut = false;
		var wants = CanAim && Input.Down( "attack2" ) && !_sprintedOut && !other && !Occupied && !_walled && !IsDeploying && !IsReloading;
		if ( wants != _aiming )
		{
			_aiming = wants;
			if ( Sounds.Sound( $"Weapon_Foley_Ironsights.{(wants ? "In" : "Out")}", MountContent.OfWeapon( this ) ) is { } foley ) GameObject.PlaySound( foley );
		}
		// Their speed goes by the root of the way left, so that root runs down evenly, at half the speed.
		var left = Math.Max( MathF.Sqrt( wants ? 1 - _raise : _raise ) - Time.Delta * Firing.AimSpeed * (SprintsNow ? 0.95f : 1) * (wants ? RaiseSpeed : LowerSpeed) / 2, 0 );
		_raise = wants ? 1 - left * left : left * left;
		MuzzleFlashParticle = Aim > 0.5f ? script.AimedFlash ?? script.Flash : script.Flash;
		if ( WeaponModel is WeaponViewModel view ) view.Aim = Aim;
		_scope.Update( this, script );
		UpdateKick( Firing );
		_lean.Update( Owner, script.Mass, _aiming );
	}

	protected override void OnHolstered()
	{
		LowerSights();
		HumanWeaponPose.Choose( this, Holder?.Renderer, false );
		Foley.Heard( this, "player_holster" );
		base.OnHolstered();
	}

	protected override void OnDisabled()
	{
		LowerSights();
		_light.Remove();
		base.OnDisabled();
	}

	protected override void OnDestroy()
	{
		LowerSights();
		_light.Remove();
		base.OnDestroy();
	}

	protected virtual void LowerSights()
	{
		_raise = 0;
		_aiming = _sprintedOut = false;
		_lean.Stop();
		if ( WeaponModel is WeaponViewModel view ) view.Aim = 0;
		_scope.Close();
		_slideLeft = _held = _heldSlide = _sprint = _pushed = _crosshair = 0;
		StopHandling();
	}

	float AimedFov => DefaultFov + (Firing?.AimedFov ?? 0) * Aim;

	protected override void ApplyZoom( CameraComponent camera, ref CameraView view )
	{
		if ( Aim > 0 ) view.FieldOfView = ZoomedFov( view.FieldOfView, AimedFov );
		view.FieldOfView *= 1 + SprintFov * _sprint;
	}

	void PlayerController.IEvents.OnEyeAngles( ref Angles input )
	{
		if ( IsActive && Aim > 0 ) input *= LookScale;
	}

	/// <summary>The view turns slower by as much as it, or the picture in the scope, is magnified.</summary>
	protected virtual float LookScale
	{
		get
		{
			var scale = AimedFov / DefaultFov;
			return Script is { } script && _scope.FieldOfView( script ) is > 0 and var lens
				? MathX.Lerp( 1, Math.Min( scale, lens / ((DefaultFov + script.AimedFov) * script.ScopeSize) ), Aim ) : scale;
		}
	}

	public override void DrawCrosshair( Painter painter, Vector2 center )
	{
		if ( Aim >= 0.5f || Firing is not { } script ) return;
		// The gap is the script's, in the game's own pixels, and wider in the air or on the move.
		var gap = script.CrosshairGap * (!HasOwner ? 1 : !Owner.IsOnGround ? 2 : Owner.IsDucking ? 0.5f : Owner.Velocity.WithZ( 0 ).Length > 100 ? 1.5f : 1) + _crosshair;
		Crosshair.Draw( painter, center, CanPrimaryAttack(), (gap * Screen.Height / 480 - 16) / 32 );
	}

	// The walk is in the viewmodel's own clips.
	internal override ViewModelMotion.Settings MotionSettings => base.MotionSettings with { BobCycle = 0, TurnSway = 1.6f };
	internal override float ViewModelSway => MathX.Lerp( 1, 0.4f, Aim );
	// Its own view is 64 degrees wide from the hip and 54 with the sights up.
	internal override float ViewModelFovOffset => 10 * Aim;

	internal override global::Transform ViewModelOffset( ViewModel model )
	{
		if ( Firing is not { } script ) return global::Transform.Zero;
		var lean = _lean.Offset( Owner );
		return new( Vector3.Lerp( script.HipOffset, script.AimedOffset, Aim ) + Sway( script ) + lean.Position,
			lean.Rotation * Rotation.Slerp( script.HipAngles.ToRotation(), script.AimedAngles.ToRotation(), Aim ) );
	}

	// Aiming holds attack2, which would otherwise keep the last clip up.
	internal override bool ShouldPlayIdle => !UsesPrimaryClip || IncrementalReloading || !(Input.Down( "attack1" ) || Input.Down( "reload" ));

	internal override string SelectAttackClip( WeaponClips clips ) => _barrelsShown > 1 && Clip( "ACT_VM_RECOIL1" ) is { } barrels ? barrels
		: !IsPair && Clip1 == 0 && UsesPrimaryClip && clips.LastShot is not null && !BipodDown ? null : (WeaponModel as WeaponViewModel)?.PickShot( this );

	/// <summary>The bolt or pump is worked in what's left of the time between shots.</summary>
	internal override float ThrowClipRate( string clip )
	{
		if ( Setup.ViewModel is not { } model || ModelSequences.Of( model ).Get( clip )?.Activity is not { } activity ) return 1;
		if ( activity != "ACT_VM_BOLTPULL" ) return 1;
		var left = PrimaryDelay - TimeSinceShoot;
		return left > 0 ? Math.Clamp( WeaponClips.Duration( model, clip ) / left, 1, 4 ) : 1;
	}

	/// <summary>The game draws a flash only where the shot's animation asks for one. A crossbow's and a grenade launcher's don't.</summary>
	internal override bool UseDefaultMuzzleFlash => false;

	internal override string ViewMuzzleAttachment => (WeaponModel as WeaponViewModel)?.Muzzle;

	internal override void OnViewModelSequenceEvent( ViewModel model, SourceModelSequenceData.Event e )
	{
		base.OnViewModelSequenceEvent( model, e );
		if ( model is not WeaponViewModel view || Script is not { } script ) return;
		view.OnAnimationEvent( this, e );
		switch ( e.Name )
		{
			case "AE_MUZZLEFLASH":
				FlashSmoke( view.Muzzle );
				break;
			// Both guns of a pair at once.
			case "AE_MUZZLEFLASH2":
				foreach ( var muzzle in new[] { "muzzle", "muzzle2" } )
				{
					if ( view.Renderer.GetAttachmentObject( muzzle ) is not { IsValid: true } port ) continue;
					WeaponEffects.MuzzleFlash( Setup.FlashType, view.EffectAnchor( port ), true, MountContent.OfWeapon( this ), Setup.FlashScale, MuzzleFlashParticle );
					FlashSmoke( muzzle );
				}
				break;
			case "AE_CLIENT_EJECT_BRASS" when script.Shell is not null:
				view.EjectShell( new ScriptShell( script, e.Options?.Trim() is { Length: > 0 } side ? side : "eject" ) );
				break;
			case "AE_CLIENT_EJECT_MISC" when script.EjectedClip is { } clip:
				view.EjectShell( clip, e.Options?.Trim() );
				break;
		}

		void FlashSmoke( string muzzle )
		{
			if ( (Aim > 0.5f ? script.AimedFlashSmoke : script.FlashSmoke) is { } smoke && view.Renderer.GetAttachmentObject( muzzle ) is { IsValid: true } origin )
				MountedEffects.Attach( smoke, view.EffectAnchor( origin ), MountContent.OfWeapon( this ) );
		}
	}
}
