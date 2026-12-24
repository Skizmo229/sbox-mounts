using System;

namespace Source1.Mcv;

/// <summary>
/// A Military Conflict: Vietnam gun. This file holds aiming down its sights and what its viewmodel shows. Holding attack2 brings the
/// sights up: the viewmodel blends to its aimed clips, the cone and the recoil go to the script's aimed values, and the view narrows.
/// </summary>
public partial class Firearm : Csgo.Firearm, PlayerController.IEvents
{
	/// <summary>The view's field of view that the script's AimedFov is added to, in degrees.</summary>
	const float DefaultFov = 90;
	/// <summary>The share by which a sprint widens the view.</summary>
	const float SprintFov = 0.025f;
	/// <summary>
	/// How fast the sights start to move up and down, as a share of the whole way per second, for a script with an AimSpeed of 1. They slow
	/// down on the way, so going up takes 0.5 s and going down 0.33 s.
	/// </summary>
	const float RaiseSpeed = 4, LowerSpeed = 6;
	/// <summary>
	/// The share of their walking speed that a player keeps with the sights up. The viewmodels' aimed walk is made for speeds up to 130
	/// units a second, and their walk from the hip for speeds up to 276.
	/// </summary>
	const float AimedMoveScale = 130 / 276f;

	protected ScriptWeapon Script => Setup.Data as ScriptWeapon;
	protected bool LocalPlayer => HasOwner && !NpcControlled && !Owner.IsProxy;
	protected virtual bool CanAim => Firing is { CanAim: true };

	readonly WorldDress _dress = new();
	readonly Scope _scope = new();
	readonly StrafeLean _lean = new();
	/// <summary>How far the sights are up: 0 at the hip, 1 at the eye.</summary>
	float _raise;
	/// <summary>Whether the sights are up or on their way up, and whether a sprint took them down while attack2 was held.</summary>
	bool _aiming, _sprintedOut;

	/// <summary>How far the sights are up, from 0 at the hip to 1 at the eye.</summary>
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
		UpdateSights( script );
		MuzzleFlashParticle = Aim > 0.5f ? script.AimedFlash ?? script.Flash : script.Flash;
		if ( WeaponModel is WeaponViewModel view ) view.Aim = Aim;
		_scope.Update( this, script );
		UpdateKick( Firing );
		_lean.Update( Owner, script.Mass, _aiming );
	}

	/// <summary>Moves the sights up while attack2 is held and nothing keeps them down, and back down otherwise.</summary>
	void UpdateSights( ScriptWeapon script )
	{
		// Use and attack2 together are the special attack, unless the sights are up already.
		var isSpecialAttack = _specialHeld || !_aiming && Input.Down( "use" ) && HasSpecialKey( script );
		// Breaking into a sprint takes the sights down. They come back when the sprint ends, or when the player presses attack2 again.
		if ( _aiming && SprintsNow && Input.AnalogMove.x > 0 && Input.Pressed( Owner.AltMoveButton ) ) _sprintedOut = true;
		else if ( !Sprinting || !Input.Down( "attack2" ) ) _sprintedOut = false;

		var wantsSights = CanAim && Input.Down( "attack2" ) && !_sprintedOut && !isSpecialAttack
			&& !Occupied && !_walled && !IsDeploying && !IsReloading;
		if ( wantsSights != _aiming )
		{
			_aiming = wantsSights;
			var name = $"Weapon_Foley_Ironsights.{(wantsSights ? "In" : "Out")}";
			if ( Sounds.Sound( name, MountContent.OfWeapon( this ) ) is { } foley ) GameObject.PlaySound( foley );
		}

		// The sights' speed is proportional to the square root of the way they have left. So that root shrinks evenly, at half the speed
		// they start with.
		var startSpeed = wantsSights ? RaiseSpeed : LowerSpeed;
		var step = Time.Delta * Firing.AimSpeed * (SprintsNow ? 0.95f : 1) * startSpeed / 2;
		var rootLeft = Math.Max( MathF.Sqrt( wantsSights ? 1 - _raise : _raise ) - step, 0 );
		_raise = wantsSights ? 1 - rootLeft * rootLeft : rootLeft * rootLeft;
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

	/// <summary>
	/// Puts the sights down at once and forgets all that depends on how the gun was held and fired. For a gun that this player doesn't have
	/// in their hands.
	/// </summary>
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

	/// <summary>The field of view that the sights narrow the view to, in degrees, for how far they are up.</summary>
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

	/// <summary>
	/// The share of its usual speed that the player's view turns at while they aim. It drops by as much as the view, or the picture in the
	/// scope, is magnified.
	/// </summary>
	protected virtual float LookScale
	{
		get
		{
			var scale = AimedFov / DefaultFov;
			if ( Script is not { } script || _scope.FieldOfView( script ) is not (> 0 and var lens) ) return scale;
			return MathX.Lerp( 1, Math.Min( scale, lens / ((DefaultFov + script.AimedFov) * script.ScopeSize) ), Aim );
		}
	}

	public override void DrawCrosshair( Painter painter, Vector2 center )
	{
		if ( Aim >= 0.5f || Firing is not { } script ) return;
		// The gap from the script and the growth from each shot are in pixels of a screen with 480 lines.
		var gap = script.CrosshairGap * CrosshairScale + _crosshair;
		Crosshair.Draw( painter, center, CanPrimaryAttack(), (gap * Screen.Height / 480 - 16) / 32 );
	}

	/// <summary>How much wider the gap in the crosshair is for how the holder stands and moves.</summary>
	float CrosshairScale
	{
		get
		{
			if ( !HasOwner ) return 1;
			if ( !Owner.IsOnGround ) return 2;
			if ( Owner.IsDucking ) return 0.5f;
			return Owner.Velocity.WithZ( 0 ).Length > 100 ? 1.5f : 1;
		}
	}

	// The viewmodel's own clips show the gun swinging with each step, so the shared code adds no bob.
	internal override ViewModelMotion.Settings MotionSettings => base.MotionSettings with { BobCycle = 0, TurnSway = 1.6f };
	internal override float ViewModelSway => MathX.Lerp( 1, 0.4f, Aim );
	// The game draws its viewmodels with a field of view of 64 degrees from the hip, and of 54 degrees with the sights up.
	internal override float ViewModelFovOffset => 10 * Aim;

	internal override global::Transform ViewModelOffset( ViewModel model )
	{
		if ( Firing is not { } script ) return global::Transform.Zero;
		var lean = _lean.Offset( Owner );
		return new( Vector3.Lerp( script.HipOffset, script.AimedOffset, Aim ) + Sway( script ) + lean.Position,
			lean.Rotation * Rotation.Slerp( script.HipAngles.ToRotation(), script.AimedAngles.ToRotation(), Aim ) );
	}

	// Aiming holds attack2. The shared code would take that for an attack that goes on, and leave the last clip up.
	internal override bool ShouldPlayIdle =>
		!UsesPrimaryClip || IncrementalReloading || !(Input.Down( "attack1" ) || Input.Down( "reload" ));

	internal override string SelectAttackClip( WeaponClips clips )
	{
		if ( _barrelsShown > 1 && Clip( "ACT_VM_RECOIL1" ) is { } allBarrels ) return allBarrels;
		// Null leaves it to the shared code, which has the clip for the last shot.
		if ( !IsPair && Clip1 == 0 && UsesPrimaryClip && clips.LastShot is not null && !BipodDown ) return null;
		return (WeaponModel as WeaponViewModel)?.PickShot( this );
	}

	/// <summary>
	/// The speed a clip plays at. The clip of the bolt or pump plays faster, up to four times, to fit in what is left of the time between
	/// two shots.
	/// </summary>
	internal override float ThrowClipRate( string clip )
	{
		if ( Setup.ViewModel is not { } model ) return 1;
		if ( ModelSequences.Of( model ).Get( clip )?.Activity != "ACT_VM_BOLTPULL" ) return 1;
		var left = PrimaryDelay - TimeSinceShoot;
		return left > 0 ? Math.Clamp( WeaponClips.Duration( model, clip ) / left, 1, 4 ) : 1;
	}

	/// <summary>
	/// False, as the game draws a flash only where the animation of the shot asks for one. The shots of a crossbow and a grenade launcher
	/// don't.
	/// </summary>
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
			// Both guns of a pair fired at once.
			case "AE_MUZZLEFLASH2":
				foreach ( var muzzle in new[] { "muzzle", "muzzle2" } )
				{
					if ( view.Renderer.GetAttachmentObject( muzzle ) is not { IsValid: true } port ) continue;
					WeaponEffects.MuzzleFlash( Setup.FlashType, view.EffectAnchor( port ), true, MountContent.OfWeapon( this ),
						Setup.FlashScale, MuzzleFlashParticle );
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
			if ( (Aim > 0.5f ? script.AimedFlashSmoke : script.FlashSmoke) is not { } smoke ) return;
			if ( view.Renderer.GetAttachmentObject( muzzle ) is not { IsValid: true } origin ) return;
			MountedEffects.Attach( smoke, view.EffectAnchor( origin ), MountContent.OfWeapon( this ) );
		}
	}
}
