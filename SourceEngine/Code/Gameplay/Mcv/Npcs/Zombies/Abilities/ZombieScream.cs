using System;

namespace Source1.Mcv;

/// <summary>Makes a zombie stand and scream, which hurts every enemy around who is in its sight.</summary>
[Title( "MCV Zombie Scream" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class ZombieScream : ZombieBehaviour
{
	/// <summary>How far the scream hurts, in inches.</summary>
	[Property] public float Radius { get; set; } = 320;
	/// <summary>In seconds.</summary>
	[Property] public float DamageInterval { get; set; } = 0.2f;
	/// <summary>Seconds of a scream that hurt. The clip can be longer.</summary>
	[Property] public float DamageDuration { get; set; } = 2.5f;

	// Chosen for this mount. The game's settings have neither.

	/// <summary>Per <see cref="DamageInterval"/>.</summary>
	const float Damage = 1;
	/// <summary>Seconds after a scream before the next one.</summary>
	const float Cooldown = 10;

	[Sync( SyncFlags.FromHost )] bool IsScreaming { get; set; }
	string _clip;
	float _clipDuration;
	TimeSince _sinceStart;
	TimeUntil _nextScream = 1;
	TimeUntil _nextDamage;
	GameObject _effect;

	public override string Animation => IsScreaming ? _clip : null;
	public override IEnumerable<(string Name, bool Loop)> AnimationChoices => [(_clip, false)];
	internal override bool KeepsArmsBusy => IsScreaming;

	protected override void OnConfigure( Model model, ModelSequences sequences )
	{
		_clip = sequences.FindActivity( "ACT_SCREAM" );
		_clipDuration = Duration( _clip, 1 );
	}

	internal override void Interrupt()
	{
		IsScreaming = false;
		_nextScream = Cooldown;
	}

	public override bool Think( GameObject target )
	{
		if ( !IsScreaming )
		{
			if ( _clip is null || !target.IsValid() || _nextScream > 0 || Zombie.AreArmsBusy || Npc.IsAirborne
				|| Zombie.GetGroundDistance( target ) > Radius * 0.8f || !Zombie.SeesPrey || !HasLineOfSight( target ) ) return false;
			IsScreaming = true;
			_sinceStart = 0;
			_nextDamage = 0.3f;
			Zombie.PlayVoice( "Attack" );
			ExplosionEffect.Shake( WorldPosition, 10, Radius * 1.5f, DamageDuration );
		}
		Zombie.Halt( target );
		if ( _sinceStart <= DamageDuration && _nextDamage <= 0 )
		{
			_nextDamage = DamageInterval;
			foreach ( var victim in FindVictims( Npc.EyePosition, Radius ).ToArray() )
				if ( HasLineOfSight( victim ) ) Npc.Damage( victim, Npc.EyePosition, Npcs.CapturePoint( victim ), "sonic", Damage );
		}
		if ( _sinceStart >= _clipDuration ) Interrupt();
		return true;
	}

	protected override void OnUpdate() =>
		ShowEffectWhile( IsScreaming, ref _effect, "vietnam_zombies_screamer_scream_cont", "mouth" );

	protected override void OnDisabled() => NpcEffects.Stop( ref _effect );
}
