using System;

namespace Source1.Mcv;

/// <summary>
/// Recoil and sway: what firing and walking do to the view and to the gun in it. The game moves the view with each shot and leaves it there
/// (HipRecoil and AimedRecoil in <see cref="WeaponScriptData"/>), and shakes it. Rifle grenades and blades also kick it (MinKick and
/// MaxKick), which swings back.
/// </summary>
public partial class Firearm
{
	/// <summary>Seconds in which a shot's recoil moves the view, at an even speed. The next shot cuts it short.</summary>
	const float RecoilDuration = 0.075f;
	/// <summary>Walking faster than this, in inches per second, doesn't swing the gun any more.</summary>
	const float MaxSwaySpeed = 320;

	/// <summary>The whole movement of the last shot.</summary>
	Angles _recoil;
	/// <summary>Seconds of that movement that are left.</summary>
	float _recoilTimeLeft;
	/// <summary>Seconds for which an automatic has been fired without a break.</summary>
	float _sustainedFireTime;
	/// <summary>The same up to the script's RecoilRampTime. It runs back down after a burst instead of starting again.</summary>
	float _recoilRampTime;
	/// <summary>How far back sustained fire has pushed the gun in the view, in inches.</summary>
	float _pushBack;
	/// <summary>How far the holder has walked, in seconds of walking at <see cref="MaxSwaySpeed"/>.</summary>
	float _walkTime;
	/// <summary>The holder's horizontal speed, up to <see cref="MaxSwaySpeed"/>, with a little delay.</summary>
	float _smoothedWalkSpeed;
	/// <summary>What the last shots have added to the gap in the crosshair, in pixels of a screen with 480 lines.</summary>
	float _crosshairGrowth;

	protected override bool KickView( Angles? punch = null )
	{
		if ( IsLocalPlayer && ActiveScript is { } script )
		{
			// A gun on its bipod doesn't move the view.
			if ( !BipodDown )
			{
				var ramp = script.RecoilRampTime > 0 ? _recoilRampTime / script.RecoilRampTime : 0;
				var recoil = !_aiming ? script.HipRecoil : Vector2.Lerp( script.AimedRecoil, script.SustainedRecoil, ramp );
				if ( Owner.IsDucking ) recoil *= 0.5f;
				_recoil = new Angles( -recoil.x, recoil.y * Game.Random.Float( 0.8f, 1.1f ) * (Game.Random.Int( 1 ) == 0 ? 1 : -1), 0 );
				_recoilTimeLeft = RecoilDuration;
			}
			ComputeShotShake( script ).ApplyTo( this );
			_crosshairGrowth = Math.Min( _crosshairGrowth + script.CrosshairGrowth, 15 );
			punch ??= RandomKick( script );
		}
		return base.KickView( punch );
	}

	/// <summary>Slower and shorter with the sights up, weaker from the hip and while crouched, and fading with sustained fire.</summary>
	WeaponScriptData.ViewShake ComputeShotShake( WeaponScriptData script )
	{
		var (amplitude, frequency, duration) = script.Shake;
		if ( _aiming ) (frequency, duration) = (frequency * 0.8f, duration * 0.7f);
		else amplitude *= 0.7f;
		var fade = MathX.Lerp( 1, 0.25f, Math.Min( _sustainedFireTime, 1 ) );
		return new( amplitude * fade * (Owner.IsDucking ? 0.75f : 1), frequency, duration );
	}

	/// <summary>A random kick from the script's range, or null. The game takes two thirds of the yaw and half of the roll.</summary>
	internal static Angles? RandomKick( WeaponScriptData script )
	{
		var (low, high) = (script.MinKick, script.MaxKick);
		if ( low == high ) return null;
		return new Angles(
			-Game.Random.Float( low.pitch, high.pitch ),
			-Game.Random.Float( low.yaw, high.yaw ) * 2 / 3,
			-Game.Random.Float( low.roll, high.roll ) * 0.5f );
	}

	void UpdateRecoil( WeaponScriptData script )
	{
		if ( _recoilTimeLeft > 0 )
		{
			var step = Math.Min( _recoilTimeLeft, Time.Delta );
			_recoilTimeLeft -= step;
			Owner.EyeAngles += _recoil * (step / RecoilDuration);
		}
		var isSustained = PrimaryAutomatic && PrimaryDelay < 1 && Clip1 > 0 && Input.Down( "attack1" )
			&& TimeSinceShoot < PrimaryDelay + 0.05f;
		_sustainedFireTime = isSustained ? _sustainedFireTime + Time.Delta : 0;
		_recoilRampTime = Math.Clamp( _recoilRampTime + (isSustained ? Time.Delta : -Time.Delta), 0, script.RecoilRampTime );
		var firing = TimeSinceShoot < PrimaryDelay + 0.05f;
		_pushBack = firing ? Math.Min( _pushBack + Time.Delta * MathX.Lerp( 0.85f, 0.5f, AimFraction ), script.MaxPushBack )
			: _pushBack * MathF.Pow( 0.85f, Time.Delta * 60 );
		_crosshairGrowth *= MathF.Exp( -5 * Time.Delta );
	}

	/// <summary>The gun swings by the distance walked, so that it keeps time with the steps.</summary>
	void UpdateWalkSway()
	{
		_smoothedWalkSpeed = _smoothedWalkSpeed.Approach( Math.Min( HorizontalSpeed, MaxSwaySpeed ), Time.Delta * (2 * MaxSwaySpeed) );
		_walkTime += Time.Delta * _smoothedWalkSpeed / MaxSwaySpeed;
	}

	/// <summary>Offset of the gun in the view from sustained fire, and from walking with the sights up.</summary>
	Vector3 ComputeSway( WeaponScriptData script )
	{
		// Seconds per swing up and down at the highest speed
		const float swingDuration = 0.8f * 2 / 7;
		// A heavier gun swings further. In the air it hardly swings.
		var swingPerSpeed = HasOwner && Owner.IsOnGround ? 0.00625f : 0.00125f;
		var amplitude = HasOwner ? _smoothedWalkSpeed * swingPerSpeed * Math.Max( script.Mass, 2 ) / 8 * script.AimedBob * AimFraction : 0;
		var phase = _walkTime / swingDuration * MathF.Tau;
		var side = Math.Clamp( (0.3f + 0.7f * MathF.Sin( phase * 0.5f )) * amplitude * 0.4f, -8, 8 ) * 0.075f;
		var up = Math.Clamp( (0.3f + 0.7f * MathF.Sin( phase )) * amplitude * 0.25f, -7, 4 ) * 1.15f;
		return new( -_pushBack, -side, up );
	}
}
