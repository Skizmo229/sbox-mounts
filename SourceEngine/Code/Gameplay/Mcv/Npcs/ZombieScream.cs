using System;

namespace Source1.Mcv;

/// <summary>Makes a zombie stand and scream, which hurts everyone around who is in its sight.</summary>
[Title( "MCV Zombie Scream" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class ZombieScream : ZombieBehaviour
{
	/// <summary>How far the scream hurts, in inches.</summary>
	[Property] public float Radius { get; set; } = 320;
	/// <summary>Seconds between two times that the scream hurts someone.</summary>
	[Property] public float Interval { get; set; } = 0.2f;
	/// <summary>Seconds that the scream hurts for.</summary>
	[Property] public float Length { get; set; } = 2.5f;

	// Damage each time that the scream hurts someone, and seconds to wait after a scream before the next one. The game's settings don't
	// have these, so the numbers are ours.
	const float Damage = 1, Cooldown = 10;
	[Sync( SyncFlags.FromHost )] bool Screaming { get; set; }
	string _clip;
	float _length;
	TimeSince _began;
	TimeUntil _next = 1, _nextHarm;
	GameObject _wave;

	public override string Animation => Screaming ? _clip : null;
	public override IEnumerable<(string Name, bool Loop)> AnimationChoices => [(_clip, false)];
	internal override bool HoldsArms => Screaming;

	protected override void OnConfigure( Model model, ModelSequences sequences )
	{
		_clip = sequences.FindActivity( "ACT_SCREAM" );
		_length = Duration( _clip, 1 );
	}

	internal override void Interrupt()
	{
		Screaming = false;
		_next = Cooldown;
	}

	public override bool Think( GameObject target )
	{
		if ( !Screaming )
		{
			if ( _clip is null || !target.IsValid() || _next > 0 || Zombie.ArmsHeld || Npc.IsAirborne
				|| Zombie.Gap( target ) > Radius * 0.8f || !Zombie.SeesPrey || !CanSee( target ) ) return false;
			Screaming = true;
			_began = 0;
			_nextHarm = 0.3f;
			Zombie.Cry( "Attack" );
			ExplosionEffect.Shake( WorldPosition, 10, Radius * 1.5f, Length );
		}
		Zombie.Halt( target );
		if ( _began <= Length && _nextHarm <= 0 )
		{
			_nextHarm = Interval;
			foreach ( var victim in Victims( Npc.EyePosition, Radius ).ToArray() )
				if ( CanSee( victim ) ) Npc.Damage( victim, Npc.EyePosition, Npcs.CapturePoint( victim ), "sonic", Damage );
		}
		if ( _began >= _length ) Interrupt();
		return true;
	}

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer ) return;
		var show = Screaming && Npc.IsValid() && Npc.Health > 0;
		if ( show && !_wave.IsValid() ) _wave = MountedEffects.Attach( "vietnam_zombies_screamer_scream_cont", Anchor( "mouth" ), Mount );
		else if ( !show && _wave.IsValid() ) Stop();
	}

	void Stop()
	{
		if ( _wave.IsValid() ) ITemporaryEffect.DisableLoopingEffects( _wave );
		_wave = null;
	}

	protected override void OnDisabled() => Stop();
}
