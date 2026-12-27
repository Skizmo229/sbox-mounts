using System;

namespace Source1.Mcv;

/// <summary>
/// Aiming down the sights. While attack2 is held the sights come up: the view model blends to its aimed clips, spread and recoil go to the
/// script's aimed values, and the view narrows.
/// </summary>
public partial class Firearm : PlayerController.IEvents
{
	/// <summary>The field of view, in degrees, that a script's <see cref="WeaponScriptData.AimedFovOffset"/> is relative to.</summary>
	const float DefaultFov = 90;
	const float SprintFovIncrease = 0.025f;
	/// <summary>
	/// Initial speed of the sights in aim fractions per second, for a script with an AimSpeed of 1. They slow down on the way: going up
	/// takes 0.5 s and going down 0.33 s.
	/// </summary>
	const float SightsRaiseSpeed = 4;
	const float SightsLowerSpeed = 6;

	protected virtual bool CanAim => ActiveScript is { CanAim: true };

	readonly Scope _scope = new();
	float _aimFraction;
	/// <summary>Whether the sights are up or on their way up.</summary>
	bool _aiming;
	/// <summary>Whether a sprint took the sights down while attack2 was held.</summary>
	bool _sprintCanceledAim;
	/// <summary>How far a sprint has widened the view, from 0 to 1.</summary>
	float _sprintFraction;

	/// <summary>How far the sights are up: 0 at the hip, 1 at the eye.</summary>
	internal float AimFraction => _aimFraction;

	void UpdateSights( WeaponScriptData script )
	{
		// Use + attack2 is the special attack, unless the sights are up already.
		var isSpecialAttack = _specialHeld || !_aiming && Input.Down( "use" ) && HasSpecialAction( script );
		// Breaking into a sprint takes the sights down until the sprint ends or attack2 is pressed again.
		if ( _aiming && IsSprinting && Input.AnalogMove.x > 0 && Input.Pressed( Owner.AltMoveButton ) ) _sprintCanceledAim = true;
		else if ( !IsSprintHeld || !Input.Down( "attack2" ) ) _sprintCanceledAim = false;

		var wantsSights = CanAim && Input.Down( "attack2" ) && !_sprintCanceledAim && !isSpecialAttack
			&& !IsBusy && !_nearWall && !IsDeploying && !IsReloading;
		if ( wantsSights != _aiming )
		{
			_aiming = wantsSights;
			var name = $"Weapon_Foley_Ironsights.{(wantsSights ? "In" : "Out")}";
			if ( Sounds.Sound( name, MountContent.OfWeapon( this ) ) is { } foley ) GameObject.PlaySound( foley );
		}

		// The sights' speed is proportional to the square root of the way that is left, so that root shrinks linearly, at half the initial
		// speed.
		var startSpeed = wantsSights ? SightsRaiseSpeed : SightsLowerSpeed;
		var step = Time.Delta * ActiveScript.AimSpeed * (IsSprinting ? 0.95f : 1) * startSpeed / 2;
		var rootLeft = Math.Max( MathF.Sqrt( wantsSights ? 1 - _aimFraction : _aimFraction ) - step, 0 );
		_aimFraction = wantsSights ? 1 - rootLeft * rootLeft : rootLeft * rootLeft;
	}

	/// <summary>The view's field of view at the current aim fraction, in degrees.</summary>
	float AimFov => DefaultFov + (ActiveScript?.AimedFovOffset ?? 0) * AimFraction;

	protected override void ApplyZoom( CameraComponent camera, ref CameraView view )
	{
		if ( AimFraction > 0 ) view.FieldOfView = ZoomedFov( view.FieldOfView, AimFov );
		view.FieldOfView *= 1 + SprintFovIncrease * _sprintFraction;
	}

	void UpdateSprintFov()
	{
		var rate = IsSprinting ? 4 * (1 - _sprintFraction) : -3 * _sprintFraction;
		_sprintFraction = Math.Clamp( _sprintFraction + Time.Delta * rate, 0, 1 );
	}

	void PlayerController.IEvents.OnEyeAngles( ref Angles input )
	{
		if ( IsActive && AimFraction > 0 ) input *= AimSensitivity;
	}

	/// <summary>Share of the usual look speed. It drops with the magnification of the view or of the picture in the scope.</summary>
	protected virtual float AimSensitivity
	{
		get
		{
			var scale = AimFov / DefaultFov;
			if ( Script is not { } script || _scope.LensFieldOfView( script ) is not (> 0 and var lensFov) ) return scale;
			return MathX.Lerp( 1, Math.Min( scale, lensFov / ((DefaultFov + script.AimedFovOffset) * script.ScopeSize) ), AimFraction );
		}
	}
}
