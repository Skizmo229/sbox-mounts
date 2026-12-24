using System;

namespace Source1.Mcv;

/// <summary>Makes a fat zombie leave a cloud of poison gas behind. See <see cref="ZombieCloud"/>.</summary>
[Title( "MCV Zombie Gas" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class ZombieGas : ZombieBehaviour
{
	/// <summary>Seconds to wait after leaving a cloud before the next one.</summary>
	[Property] public float Cooldown { get; set; } = 13;
	/// <summary>The radius of the cloud, in inches.</summary>
	[Property] public float Radius { get; set; } = 96;
	/// <summary>Seconds that the cloud stays.</summary>
	[Property] public float CloudTime { get; set; } = 15;

	// How near someone has to be for the zombie to do this, in inches. The game's settings don't have this, so the number is ours.
	const float Nearest = 320;
	string _clip;
	// In seconds: when the gas comes out after the clip starts, and how long the clip is.
	float _release, _length;
	// Whether the attack is going on, and whether the gas has come out in this attack.
	bool _busy, _out;
	TimeSince _began;
	TimeUntil _next = 4;

	public override IEnumerable<string> GestureChoices => [_clip];
	internal override bool HoldsArms => _busy;

	protected override void OnConfigure( Model model, ModelSequences sequences )
	{
		_clip = FindGesture( model, sequences, "ACT_GESTURE_FART_ATTACK1" );
		_release = Moment( sequences, _clip, "AE_NBZ_ATTACK_SPECIAL", 0.34f );
		_length = Duration( _clip, 1 );
	}

	internal override void Interrupt()
	{
		_busy = false;
		_next = Cooldown;
	}

	public override bool Think( GameObject target )
	{
		if ( !_busy )
		{
			if ( _clip is null || !target.IsValid() || _next > 0 || Zombie.ArmsHeld
				|| Zombie.Gap( target ) > Nearest ) return false;
			_busy = true;
			_out = false;
			_began = 0;
			PlayGesture( _clip );
			return false;
		}
		if ( !_out && _began >= _release )
		{
			_out = true;
			PlaySound( $"{Zombie.Cries}.Fart" );
			ZombieCloud.Release( GameObject, Mount, WorldPosition + Vector3.Up * 36 - WorldRotation.Forward * 12, Radius, CloudTime );
		}
		if ( _began >= _length ) Interrupt();
		return false;
	}
}
