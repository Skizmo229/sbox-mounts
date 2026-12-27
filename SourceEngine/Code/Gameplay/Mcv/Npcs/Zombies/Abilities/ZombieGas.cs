using System;

namespace Source1.Mcv;

/// <summary>Makes a fat zombie leave a <see cref="ZombieGasCloud"/> behind.</summary>
[Title( "MCV Zombie Gas" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class ZombieGas : ZombieBehaviour
{
	/// <summary>Seconds after a cloud before the next one.</summary>
	[Property] public float Cooldown { get; set; } = 13;
	/// <summary>Radius of the cloud, in inches.</summary>
	[Property] public float Radius { get; set; } = 96;
	/// <summary>In seconds.</summary>
	[Property] public float CloudLifetime { get; set; } = 15;

	/// <summary>Distance from the prey, in inches. Chosen for this mount: the game has no setting for it.</summary>
	const float TriggerRange = 320;
	string _clip;
	/// <summary>Seconds from the start of the clip until the gas comes out.</summary>
	float _releaseTime;
	float _clipDuration;
	bool _isAttacking;
	bool _hasReleased;
	TimeSince _sinceStart;
	TimeUntil _nextAttack = 4;

	public override IEnumerable<string> GestureChoices => [_clip];
	internal override bool KeepsArmsBusy => _isAttacking;

	protected override void OnConfigure( Model model, ModelSequences sequences )
	{
		_clip = FindGesture( model, sequences, "ACT_GESTURE_FART_ATTACK1" );
		_releaseTime = GetEventTime( sequences, _clip, "AE_NBZ_ATTACK_SPECIAL", 0.34f );
		_clipDuration = Duration( _clip, 1 );
	}

	internal override void Interrupt()
	{
		_isAttacking = false;
		_nextAttack = Cooldown;
	}

	public override bool Think( GameObject target )
	{
		if ( !_isAttacking )
		{
			if ( _clip is null || !target.IsValid() || _nextAttack > 0 || Zombie.AreArmsBusy
				|| Zombie.GetGroundDistance( target ) > TriggerRange ) return false;
			_isAttacking = true;
			_hasReleased = false;
			_sinceStart = 0;
			PlayGesture( _clip );
			return false;
		}
		if ( !_hasReleased && _sinceStart >= _releaseTime )
		{
			_hasReleased = true;
			PlaySound( $"{Zombie.SoundPrefix}.Fart" );
			ZombieGasCloud.Spawn( GameObject, MountName, WorldPosition + Vector3.Up * 36 - WorldRotation.Forward * 12,
				Radius, CloudLifetime );
		}
		if ( _sinceStart >= _clipDuration ) Interrupt();
		return false;
	}
}
