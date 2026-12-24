using System;

namespace Source1.Mcv;

/// <summary>
/// Runs after the prey and swings at them. A swing hits at the moments that the model's clips mark. Most zombies swing their arms while the
/// legs run on. The big ones and the burning one have clips of the whole body instead, some for standing and some for lunging.
/// </summary>
[Title( "MCV Zombie Claws" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class ZombieClaws : ZombieBehaviour
{
	/// <summary>How near the prey must be for the zombie to swing, in inches.</summary>
	[Property] public float Range { get; set; } = 42;
	/// <summary>How near the prey must be for the zombie to lunge, in inches, if the model has clips for that.</summary>
	[Property] public float LungeRange { get; set; }
	/// <summary>The cry of a swing. The clips of the big zombies have their cries in them.</summary>
	[Property] public string AttackCry { get; set; } = "Attack";

	// Two people's middles can't get nearer to each other than this, in inches.
	const float Touch = 34;
	/// <summary>Seconds that a swing goes on after its last hit.</summary>
	const float FollowThrough = 0.7f;
	/// <summary>The clip of the whole body that is played now, or null.</summary>
	[Sync( SyncFlags.FromHost )] string Swing { get; set; }
	// The model's clips for swinging the arms while the legs run on, for swinging while standing, and for lunging.
	string[] _arms = [], _standing = [], _lunging = [];
	ModelSequences _sequences;
	// When the swing hits, in seconds from its start, and which of these hits comes next.
	float[] _hits = [];
	int _hit;
	TimeSince _began = 10;
	float _ends;
	bool _swinging, _lunge;
	/// <summary>The clip of the last swing.</summary>
	string _last;
	GameObject _target;
	/// <summary>The place that the zombie wanders around: where it last chased someone.</summary>
	Vector3 _home;
	TimeUntil _nextStroll;

	public override string Animation => Swing;
	public override IEnumerable<(string Name, bool Loop)> AnimationChoices => _standing.Concat( _lunging ).Select( clip => (clip, false) );
	public override IEnumerable<string> GestureChoices => _arms;
	internal override float? Speed => _lunge && _sequences?.Get( Swing )?.GroundSpeed is > 20 and var speed ? speed : null;

	protected override void OnStart() => _home = WorldPosition;

	protected override void OnConfigure( Model model, ModelSequences sequences )
	{
		_sequences = sequences;
		string[] Clips( string activity ) => sequences.All
			.Where( s => !s.Delta && s.Activity == activity && model.AnimationClips().ContainsKey( s.Name ) )
			.Select( s => s.Name ).ToArray();
		_arms = Clips( "ACT_GESTURE_MELEE_ATTACK1" );
		_standing = Clips( "ACT_ATTACK" );
		_lunging = Clips( "ACT_ATTACK_MOVE" );
	}

	internal override void Interrupt()
	{
		_swinging = _lunge = false;
		Swing = null;
	}

	public override bool Think( GameObject target )
	{
		// Lands the hits of a swing when they are due.
		if ( _swinging )
		{
			while ( _hit < _hits.Length && _began >= _hits[_hit] )
			{
				_hit++;
				if ( _target.IsValid() ) Npc.MeleeHullAttack( _target, null );
			}
			if ( _began >= _ends ) Interrupt();
		}
		if ( !target.IsValid() ) return Stroll();

		_home = WorldPosition;
		if ( Swing is not null && !_lunge ) Zombie.Halt( target );
		else Zombie.Chase( target, Touch );
		var gap = Zombie.Gap( target );
		if ( !_swinging && !Npc.IsAirborne && !Zombie.ArmsHeld ) Attack( target, gap );
		return true;
	}

	/// <summary>Starts a swing or a lunge at someone who is in reach, in sight and in front of the zombie.</summary>
	void Attack( GameObject target, float gap )
	{
		// The zombie swings a little early, to hit someone who is running away.
		var reach = Math.Max( Range, Touch ) + 12;
		var lunging = gap > reach && _lunging.Length > 0;
		if ( gap > (lunging ? Math.Max( LungeRange, reach ) : reach) || !CanSee( target ) ) return;
		var facing = WorldRotation.Forward.Dot( (target.WorldPosition - WorldPosition).WithZ( 0 ).Normal );
		if ( facing < 0.6f )
		{
			if ( gap <= Touch ) Zombie.Halt( target );
			return;
		}

		var clips = _arms.Length > 0 ? _arms : lunging ? _lunging : _standing;
		if ( clips.Length == 0 ) return;
		var clip = Game.Random.FromArray( clips );
		// Another try makes it less likely that the same clip comes twice in a row.
		if ( clip == _last ) clip = Game.Random.FromArray( clips );
		_last = clip;
		var length = Duration( clip, 1 );
		var events = _sequences.Get( clip ).Events;
		_hits = events.Where( e => e.Name == "AE_NBZ_ATTACK_MELEE" ).Select( e => e.Cycle * length ).Order().ToArray();
		if ( _hits.Length == 0 ) _hits = [length * 0.25f];
		_hit = 0;
		_ends = Math.Min( _hits[^1] + FollowThrough, length );
		_began = 0;
		_swinging = true;
		_target = target;
		_lunge = lunging && clips == _lunging;
		if ( clips == _arms ) PlayGesture( clip );
		else Swing = clip;
		// Some clips have a cry in them already.
		var hasCry = events.Any( e => Sounds.IsSoundEvent( e ) && e.Options?.Contains( "Attack", StringComparison.Ordinal ) == true );
		if ( !string.IsNullOrEmpty( AttackCry ) && !hasCry ) Zombie.Cry( AttackCry );
	}

	/// <summary>
	/// With nobody to chase, the zombie walks around the place where it last was. False if it follows a leader or was called
	/// somewhere, which the base class does.
	/// </summary>
	bool Stroll()
	{
		if ( Npc.Leader.IsValid() || Npc.HasCommandGoal ) return false;
		if ( Npc.IsAirborne || Npc.Movement is not { } mover || _nextStroll > 0 ) return true;
		_nextStroll = Game.Random.Float( 5, 14 );
		var spot = _home + Rotation.FromYaw( Game.Random.Float( 0, 360 ) ).Forward * Game.Random.Float( 48, 240 );
		if ( mover.ProjectPoint( spot ) is { } point && MathF.Abs( point.z - _home.z ) < 64 ) mover.MoveTo( point, 16, Zombie.WalkSpeed );
		return true;
	}
}
