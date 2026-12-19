using System;

namespace Source1.Mcv;

/// <summary>
/// Runs its prey down and swings at them, at the moments that the model's clips mark. Most swing their arms while the legs run on. The
/// big ones and the burning one have whole clips instead, for standing and for lunging.
/// </summary>
[Title( "MCV Zombie Claws" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class ZombieClaws : ZombieBehaviour
{
	/// <summary>How near it swings from.</summary>
	[Property] public float Range { get; set; } = 42;
	/// <summary>How near it lunges from, if it has clips to lunge with.</summary>
	[Property] public float LungeRange { get; set; }
	/// <summary>What it cries as it swings. The big ones' clips have their cries in them.</summary>
	[Property] public string AttackCry { get; set; } = "Attack";

	// Bodies keep the middles of two people this far apart, and a swing is followed through for this long.
	const float Touch = 34, FollowThrough = 0.7f;
	[Sync( SyncFlags.FromHost )] string Swing { get; set; }
	string[] _arms = [], _standing = [], _lunging = [];
	ModelSequences _sequences;
	float[] _hits = [];
	int _hit;
	TimeSince _began = 10;
	float _ends;
	bool _swinging, _lunge;
	string _last;
	GameObject _target;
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
		string[] Clips( string activity ) => sequences.All.Where( s => !s.Delta && s.Activity == activity && model.AnimationClips().ContainsKey( s.Name ) ).Select( s => s.Name ).ToArray();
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

	void Attack( GameObject target, float gap )
	{
		// Someone running away is hit by swinging a little early.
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
		if ( !string.IsNullOrEmpty( AttackCry ) && !events.Any( e => Sounds.IsSoundEvent( e ) && e.Options?.Contains( "Attack", StringComparison.Ordinal ) == true ) ) Zombie.Cry( AttackCry );
	}

	/// <summary>With nobody to chase it wanders about where it last was. A leader or a call to come is left to the creature itself.</summary>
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
