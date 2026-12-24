using System;

namespace Source1.Mcv;

/// <summary>What firing, sprinting and walking do to the view and to the gun in it: the kick, the shake and the sway.</summary>
public partial class Firearm
{
	/// <summary>
	/// Seconds over which each shot slides the view, at an even speed. The next shot's slide takes the place of what is left of the last
	/// one.
	/// </summary>
	const float SlideLength = 0.075f;
	/// <summary>How far the last shot slides the view in all, and how many seconds are left of that.</summary>
	Angles _slide;
	float _slideLeft;
	/// <summary>
	/// Seconds for which an automatic has been fired without a break, and the same seconds up to the script's SlideTime. The second count
	/// runs back down after the burst instead of starting again.
	/// </summary>
	float _held, _heldSlide;

	/// <summary>Kicks the view of the player who fires: the script's slide and jolt, and a shake.</summary>
	protected override bool KickView( Angles? punch = null )
	{
		if ( LocalPlayer && Firing is { } script )
		{
			// On its bipod, the gun doesn't slide the view.
			if ( !BipodDown )
			{
				var slide = !_aiming ? script.Slide
					: Vector2.Lerp( script.AimedSlide, script.HeldSlide, script.SlideTime > 0 ? _heldSlide / script.SlideTime : 0 );
				if ( Owner.IsDucking ) slide *= 0.5f;
				_slide = new Angles( -slide.x, slide.y * Game.Random.Float( 0.8f, 1.1f ) * (Game.Random.Int( 1 ) == 0 ? 1 : -1), 0 );
				_slideLeft = SlideLength;
			}
			if ( script.Shake.Scale > 0 ) (ShakeAmplitude, ShakeFrequency, ShakeDuration) = ShotShake( script );
			_crosshair = Math.Min( _crosshair + script.CrosshairGrowth, 15 );
			punch ??= Jolt( script );
		}
		return base.KickView( punch );
	}

	/// <summary>
	/// The strength of a shot's shake, its shakes a second and its seconds. With the sights up, the shake has the script's whole strength,
	/// but is slower and shorter. From the hip, it has 0.7 of the strength. Crouching takes off a quarter, and firing on for a second
	/// brings the shake down to a quarter.
	/// </summary>
	(float, float, float) ShotShake( ScriptWeapon script )
	{
		var (scale, frequency, duration) = script.Shake;
		if ( _aiming ) (frequency, duration) = (frequency * 0.8f, duration * 0.7f);
		else scale *= 0.7f;
		return (scale * MathX.Lerp( 1, 0.25f, Math.Min( _held, 1 ) ) * (Owner.IsDucking ? 0.75f : 1), frequency, duration);
	}

	/// <summary>
	/// A random jolt to the view from the range in a script, or null if the script has no range. The game lowers the sideways part to two
	/// thirds, and the tilt to a half.
	/// </summary>
	internal static Angles? Jolt( ScriptWeapon script )
	{
		var (low, high) = (script.KickMin, script.KickMax);
		if ( low == high ) return null;
		return new Angles(
			-Game.Random.Float( low.pitch, high.pitch ),
			-Game.Random.Float( low.yaw, high.yaw ) * 2 / 3,
			-Game.Random.Float( low.roll, high.roll ) * 0.5f );
	}

	/// <summary>How far back firing on has pushed the gun, in units.</summary>
	float _pushed;
	/// <summary>
	/// How far the holder has walked, and how fast they walk. The distance is counted in seconds of walking at 320 units a second, and the
	/// speed follows the holder's real one with a little delay.
	/// </summary>
	float _bob, _bobSpeed;
	/// <summary>What the last shots have added to the gap in the crosshair, in pixels of a screen with 480 lines.</summary>
	float _crosshair;
	/// <summary>How far a sprint has widened the view, from 0 to 1.</summary>
	float _sprint;

	/// <summary>
	/// Runs each frame for the player who has the gun in their hands: carries on what the last shots and steps have started.
	/// </summary>
	void UpdateKick( ScriptWeapon script )
	{
		if ( _slideLeft > 0 )
		{
			var step = Math.Min( _slideLeft, Time.Delta );
			_slideLeft -= step;
			Owner.EyeAngles += _slide * (step / SlideLength);
		}
		var held = PrimaryAutomatic && PrimaryDelay < 1 && Clip1 > 0 && Input.Down( "attack1" )
			&& TimeSinceShoot < PrimaryDelay + 0.05f;
		_held = held ? _held + Time.Delta : 0;
		_heldSlide = Math.Clamp( _heldSlide + (held ? Time.Delta : -Time.Delta), 0, script.SlideTime );
		_sprint = Math.Clamp( _sprint + Time.Delta * (SprintsNow ? 4 * (1 - _sprint) : -3 * _sprint), 0, 1 );
		var firing = TimeSinceShoot < PrimaryDelay + 0.05f;
		_pushed = firing ? Math.Min( _pushed + Time.Delta * MathX.Lerp( 0.85f, 0.5f, Aim ), script.PushBack )
			: _pushed * MathF.Pow( 0.85f, Time.Delta * 60 );
		_crosshair *= MathF.Exp( -5 * Time.Delta );
		// The gun swings by the distance the holder has walked, so that it keeps time with their steps.
		_bobSpeed = _bobSpeed.Approach( Math.Min( Owner.Velocity.WithZ( 0 ).Length, 320 ), Time.Delta * 640 );
		_bob += Time.Delta * _bobSpeed / 320;
	}

	/// <summary>How far the gun is moved in the view by firing on, and by walking with the sights up.</summary>
	Vector3 Sway( ScriptWeapon script )
	{
		// Seconds of one swing up and down while the holder walks at 320 units a second.
		const float cycle = 0.8f * 2 / 7;
		// A heavier gun swings further. In the air it hardly swings.
		var perSpeed = HasOwner && Owner.IsOnGround ? 0.00625f : 0.00125f;
		var stride = HasOwner ? _bobSpeed * perSpeed * Math.Max( script.Mass, 2 ) / 8 * script.AimedBob * Aim : 0;
		var step = _bob / cycle * MathF.Tau;
		// The gun goes up and down with each step, and only a little to the side.
		var side = Math.Clamp( (0.3f + 0.7f * MathF.Sin( step * 0.5f )) * stride * 0.4f, -8, 8 ) * 0.075f;
		var up = Math.Clamp( (0.3f + 0.7f * MathF.Sin( step )) * stride * 0.25f, -7, 4 ) * 1.15f;
		return new( -_pushed, -side, up );
	}
}
