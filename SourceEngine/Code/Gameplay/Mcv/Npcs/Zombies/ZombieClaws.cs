using System;

namespace Source1.Mcv;

/// <summary>
/// Chases the prey and attacks them hand to hand. A swing hits at the events in the model's clips. Most zombies swing their arms while the
/// legs run on. The big ones and the burning one have clips of the whole body instead, some for standing and some for lunging.
/// </summary>
[Title( "MCV Zombie Claws" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class ZombieClaws : ZombieBehaviour
{
	/// <summary>
	/// Distance from which the zombie swings, in inches. It swings a little early, at 12 inches more than this, and at 46 inches in any
	/// case, because two bodies can't get much nearer.
	/// </summary>
	[Property] public float SwingRange { get; set; } = 42;
	/// <summary>Distance from which the zombie lunges, in inches, if the model has clips for that.</summary>
	[Property] public float LungeRange { get; set; }
	/// <summary>Voice line of a swing, unless the clip has one already.</summary>
	[Property] public string AttackVoiceLine { get; set; } = "Attack";

	/// <summary>The middles of two people can't get nearer to each other than this, in inches.</summary>
	const float MinBodyDistance = 34;
	/// <summary>Seconds that a swing goes on after its last hit.</summary>
	const float FollowThroughTime = 0.7f;
	/// <summary>The clip of the whole body that is played now, or null.</summary>
	[Sync( SyncFlags.FromHost )] string SwingClip { get; set; }
	/// <summary>Swings that move only the arms.</summary>
	string[] _armClips = [];
	string[] _standingClips = [];
	string[] _lungeClips = [];
	ModelSequences _sequences;
	/// <summary>When the current swing hits, in seconds from its start.</summary>
	float[] _hitTimes = [];
	/// <summary>Index into <see cref="_hitTimes"/>.</summary>
	int _nextHit;
	TimeSince _sinceStart = 10;
	float _swingDuration;
	bool _isSwinging;
	bool _isLunging;
	string _lastClip;
	GameObject _target;
	/// <summary>The place that the zombie wanders around: where it last chased someone.</summary>
	Vector3 _home;
	TimeUntil _nextWander;

	public override string Animation => SwingClip;
	public override IEnumerable<(string Name, bool Loop)> AnimationChoices =>
		_standingClips.Concat( _lungeClips ).Select( clip => (clip, false) );
	public override IEnumerable<string> GestureChoices => _armClips;
	internal override float? ChaseSpeed =>
		_isLunging && _sequences?.Get( SwingClip )?.GroundSpeed is > 20 and var speed ? speed : null;

	protected override void OnStart() => _home = WorldPosition;

	protected override void OnConfigure( Model model, ModelSequences sequences )
	{
		_sequences = sequences;
		string[] Clips( string activity ) => sequences.All
			.Where( s => !s.Delta && s.Activity == activity && model.AnimationClips().ContainsKey( s.Name ) )
			.Select( s => s.Name ).ToArray();
		_armClips = Clips( "ACT_GESTURE_MELEE_ATTACK1" );
		_standingClips = Clips( "ACT_ATTACK" );
		_lungeClips = Clips( "ACT_ATTACK_MOVE" );
	}

	internal override void Interrupt()
	{
		_isSwinging = _isLunging = false;
		SwingClip = null;
	}

	public override bool Think( GameObject target )
	{
		if ( _isSwinging )
		{
			while ( _nextHit < _hitTimes.Length && _sinceStart >= _hitTimes[_nextHit] )
			{
				_nextHit++;
				if ( _target.IsValid() ) Npc.MeleeHullAttack( _target, null );
			}
			if ( _sinceStart >= _swingDuration ) Interrupt();
		}
		if ( !target.IsValid() ) return Wander();

		_home = WorldPosition;
		if ( SwingClip is not null && !_isLunging ) Zombie.Halt( target );
		else Zombie.Chase( target, MinBodyDistance );
		var distance = Zombie.GetGroundDistance( target );
		if ( !_isSwinging && !Npc.IsAirborne && !Zombie.AreArmsBusy ) TryStartSwing( target, distance );
		return true;
	}

	/// <summary>Starts a swing or a lunge if the target is in reach, in sight and in front of the zombie.</summary>
	void TryStartSwing( GameObject target, float distance )
	{
		// A little early, to hit someone who is running away.
		var reach = Math.Max( SwingRange, MinBodyDistance ) + 12;
		var lunging = distance > reach && _lungeClips.Length > 0;
		if ( distance > (lunging ? Math.Max( LungeRange, reach ) : reach) || !HasLineOfSight( target ) ) return;
		var facing = WorldRotation.Forward.Dot( (target.WorldPosition - WorldPosition).WithZ( 0 ).Normal );
		if ( facing < 0.6f )
		{
			if ( distance <= MinBodyDistance ) Zombie.Halt( target );
			return;
		}

		var clips = _armClips.Length > 0 ? _armClips : lunging ? _lungeClips : _standingClips;
		if ( clips.Length > 0 ) StartSwing( target, clips );
	}

	void StartSwing( GameObject target, string[] clips )
	{
		var clip = Game.Random.FromArray( clips );
		// A second draw makes it less likely that the same clip comes twice in a row.
		if ( clip == _lastClip ) clip = Game.Random.FromArray( clips );
		_lastClip = clip;
		var length = Duration( clip, 1 );
		var events = _sequences.Get( clip ).Events;
		_hitTimes = events.Where( e => e.Name == "AE_NBZ_ATTACK_MELEE" ).Select( e => e.Cycle * length ).Order().ToArray();
		if ( _hitTimes.Length == 0 ) _hitTimes = [length * 0.25f];
		_nextHit = 0;
		_swingDuration = Math.Min( _hitTimes[^1] + FollowThroughTime, length );
		_sinceStart = 0;
		_isSwinging = true;
		_target = target;
		_isLunging = clips == _lungeClips;
		if ( clips == _armClips ) PlayGesture( clip );
		else SwingClip = clip;
		var hasVoice = events.Any( e => Sounds.IsSoundEvent( e ) && e.Options?.Contains( "Attack", StringComparison.Ordinal ) == true );
		if ( !string.IsNullOrEmpty( AttackVoiceLine ) && !hasVoice ) Zombie.PlayVoice( AttackVoiceLine );
	}

	/// <summary>With nobody to chase, walks around its home.</summary>
	/// <returns>False if the zombie follows a leader or was called somewhere, which the base class takes care of.</returns>
	bool Wander()
	{
		if ( Npc.Leader.IsValid() || Npc.HasCommandGoal ) return false;
		if ( Npc.IsAirborne || Npc.Movement is not { } mover || _nextWander > 0 ) return true;
		_nextWander = Game.Random.Float( 5, 14 );
		var spot = _home + Rotation.FromYaw( Game.Random.Float( 0, 360 ) ).Forward * Game.Random.Float( 48, 240 );
		if ( mover.ProjectPoint( spot ) is { } point && MathF.Abs( point.z - _home.z ) < 64 ) mover.MoveTo( point, 16, Zombie.WalkSpeed );
		return true;
	}
}
