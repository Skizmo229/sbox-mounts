using System;
using Sandbox.Npcs;
using Sandbox.Npcs.Layers;

namespace Source1.Mcv;

/// <summary>
/// What an <see cref="Animal"/> does by itself. A calm animal stands around, pecks or grazes, and now and then wanders off a little. It
/// runs away from shots that it hears and from whoever hurts it, until it has heard nothing for a while. A shy one also keeps a few steps
/// away from anyone who comes near. One that <see cref="Animal.Charges"/> runs at whoever hurt it and rams them instead. One that a player
/// leads follows that player. MCV's chicken listens for shots and bullet impacts in the same way (the game's events weapon_fire and
/// bullet_impact); the distances and times are ours.
/// </summary>
[Hide]
public sealed class AnimalInstinct : CreatureBehaviour, INpcPart
{
	/// <summary>What the animal is doing: grazing, moving off from someone too near, fleeing, or attacking whoever hurt it.</summary>
	enum Mood { Calm, Shy, Panic, Charge }

	// In seconds: how often the animal looks for people near it and for a new way to go, how long a charge
	// lasts, and the time between two rams.
	const float LookInterval = 0.4f, PathInterval = 0.5f, ChargeTime = 8, RamInterval = 1.5f;
	// A bullet that lands this near scares the animal however far away it was fired, in inches.
	const float ImpactRange = 300;

	Mood _mood;
	// The place it wanders around, and what it runs from.
	Vector3 _home, _danger;
	// Who it is charging.
	GameObject _foe;
	TimeUntil _calm, _nextWander, _nextCall, _nextLook;
	TimeSince _path = 10, _rammed = 10, _charging;
	AnimalEars _ears;

	Animal Animal => Npc as Animal;

	public override IEnumerable<(string Name, bool Loop)> AnimationChoices => [];
	protected override void OnConfigure( Model model, ModelSequences sequences ) { }

	protected override void OnStart()
	{
		_home = WorldPosition;
		_nextCall = Game.Random.Float( 2, 10 );
		_nextWander = Game.Random.Float( 1, 6 );
	}

	/// <summary>The animal's walking and running speeds, in inches a second.</summary>
	float Walk => Animal.WalkSpeed > 0 ? Animal.WalkSpeed : Npc.PaceFor( false );
	float Run => Animal.RunSpeed > 0 ? Animal.RunSpeed : Npc.PaceFor( true );

	public override bool Think( GameObject target )
	{
		if ( Animal is not { } animal || animal.Health <= 0 ) return true;
		_ears ??= new( this, ImpactRange, Heard );
		_ears.Range = animal.HearingRange;
		_ears.Listen();
		if ( Npc.IsAirborne || Npc.Movement is not { } mover ) return true;

		if ( _mood == Mood.Charge && (!_foe.IsValid() || Npcs.HealthOf( _foe ) is not { Health: > 0 } || _charging > ChargeTime) ) Settle();
		if ( _mood is Mood.Panic or Mood.Shy && _calm <= 0 ) Settle();

		switch ( _mood )
		{
			case Mood.Charge:
				Charge( mover );
				break;
			case Mood.Panic:
				Flee( mover, Run );
				break;
			case Mood.Shy:
				Flee( mover, Run );
				break;
			default:
				if ( LookAbout() ) break;
				if ( Npc.Leader.IsValid() ) Follow( mover, Npc.Leader );
				else Wander( mover );
				if ( _nextCall <= 0 )
				{
					_nextCall = Game.Random.Float( 6, 20 );
					animal.Call( "Idle" );
				}
				break;
		}
		return true;
	}

	void Settle()
	{
		_mood = Mood.Calm;
		_foe = null;
		// The animal calms down where it fled to, and wanders around that place from here on.
		_home = WorldPosition;
		_nextWander = Game.Random.Float( 2, 6 );
		Npc.Movement?.Stop();
	}

	/// <summary>Makes the animal flee from a shot, a blast or whoever hurt it. One that is charging doesn't let itself be scared.</summary>
	void Frighten( Vector3 from )
	{
		if ( _mood == Mood.Charge ) return;
		_danger = from;
		_calm = Animal.PanicTime;
		if ( _mood != Mood.Panic ) Animal.Call( "Panic" );
		_mood = Mood.Panic;
		_path = PathInterval;
	}

	/// <summary>
	/// Looks for someone who is too near. The animal hurries off a few steps from them, but doesn't panic
	/// or cry out. True if there is anyone.
	/// </summary>
	bool LookAbout()
	{
		if ( Animal.ShyDistance <= 0 || _nextLook > 0 ) return false;
		_nextLook = LookInterval;
		var near = Scene.FindInPhysics( new Sphere( WorldPosition, Animal.ShyDistance ) )
			.Select( Characters.Of )
			.Where( who => who.IsValid() && who != GameObject && who != Npc.Leader
				&& who.GetComponent<Animal>() is null && who.GetComponent<Fish>() is null && Npcs.HealthOf( who ) is { Health: > 0 } )
			.OrderBy( who => who.WorldPosition.DistanceSquared( WorldPosition ) ).FirstOrDefault();
		if ( !near.IsValid() ) return false;
		_danger = near.WorldPosition;
		_calm = 1.5f;
		_mood = Mood.Shy;
		_path = PathInterval;
		return true;
	}

	/// <summary>Runs away from the danger, and turns aside where the straight way is blocked.</summary>
	void Flee( MovementLayer mover, float speed )
	{
		if ( _path < PathInterval ) return;
		_path = 0;
		var away = (WorldPosition - _danger).WithZ( 0 );
		away = away.LengthSquared > 1 ? away.Normal : Rotation.FromYaw( Game.Random.Float( 0, 360 ) ).Forward;
		var reach = _mood == Mood.Shy ? 160 : 360;
		foreach ( var turn in new[] { 0f, 35, -35, 70, -70, 110, -110 } )
		{
			var spot = WorldPosition + Rotation.FromYaw( turn + Game.Random.Float( -15, 15 ) ) * away * reach;
			if ( mover.ProjectPoint( spot ) is not { } point || MathF.Abs( point.z - WorldPosition.z ) > 96
				|| point.WithZ( 0 ).Distance( WorldPosition.WithZ( 0 ) ) < reach * 0.4f ) continue;
			mover.MoveTo( point, 16, speed );
			return;
		}
	}

	/// <summary>Now and then walks to a random spot near the animal's home.</summary>
	void Wander( MovementLayer mover )
	{
		if ( _nextWander > 0 ) return;
		_nextWander = Game.Random.Float( 4, 12 );
		// Six times out of ten the animal walks off. Otherwise it stays where it is for a while longer.
		if ( Game.Random.Float() > 0.6f ) return;
		var spot = _home + Rotation.FromYaw( Game.Random.Float( 0, 360 ) ).Forward * Game.Random.Float( 32, Animal.WanderRadius );
		if ( mover.ProjectPoint( spot ) is { } point && MathF.Abs( point.z - _home.z ) < 64 ) mover.MoveTo( point, 16, Walk );
	}

	/// <summary>Keeps near the player who leads the animal, and runs to catch up.</summary>
	void Follow( MovementLayer mover, GameObject leader )
	{
		_home = leader.WorldPosition;
		if ( _path < PathInterval ) return;
		_path = 0;
		var gap = leader.WorldPosition.WithZ( 0 ).Distance( WorldPosition.WithZ( 0 ) );
		if ( gap > 96 ) mover.MoveTo( leader.WorldPosition, 64, gap > 300 ? Run : Walk, leader );
		else if ( mover.MoveTarget is not null ) mover.Stop();
	}

	/// <summary>Runs at whoever hurt the animal, and rams them once in reach.</summary>
	void Charge( MovementLayer mover )
	{
		var body = Npc.Renderer?.Model?.Bounds ?? BBox.FromPositionAndSize( 0, 32 );
		var reach = body.Size.x * 0.5f + 28;
		var gap = _foe.WorldPosition.WithZ( 0 ).Distance( WorldPosition.WithZ( 0 ) );
		if ( gap <= reach )
		{
			var toward = (_foe.WorldPosition - WorldPosition).WithZ( 0 ).Normal;
			WorldRotation = Rotation.Slerp( WorldRotation, Rotation.LookAt( toward ), Math.Min( Time.Delta * 8, 1 ) );
			if ( _rammed > RamInterval && WorldRotation.Forward.Dot( toward ) > 0.5f ) Ram( toward );
			return;
		}
		if ( _path < 0.25f ) return;
		_path = 0;
		mover.MoveTo( _foe.WorldPosition, reach * 0.5f, Run, _foe );
	}

	void Ram( Vector3 toward )
	{
		_rammed = 0;
		var damage = Animal.RamDamage;
		var at = CombatNpc.Body( _foe ).Center;
		var impulse = (toward + Vector3.Up * 0.4f).Normal * DamageForce.FromDamage( damage ) * 2;
		Npc.Damage( _foe, WorldPosition + Vector3.Up * 24, at, "melee", damage, impulse: impulse );
		if ( Npcs.IsPlayer( _foe ) ) CreatureNpc.KnockbackPlayer( _foe, toward * 420 + Vector3.Up * 220 );
		Animal.Call( "Moo" );
	}

	void INpcPart.OnNpcHurt( Component.IDamageable.DamageEvent damage )
	{
		if ( Animal is not { } animal || animal.Health <= 0 ) return;
		var attacker = damage.Instigator;
		if ( animal.Charges && attacker.IsValid() && attacker != GameObject && Npcs.HealthOf( attacker ) is { Health: > 0 } )
		{
			if ( _mood != Mood.Charge ) _charging = 0;
			_foe = attacker;
			_mood = Mood.Charge;
			_path = 1;
			return;
		}
		Frighten( attacker.IsValid() && attacker != GameObject ? attacker.WorldPosition : damage.DamageInfo.Origin );
	}

	void Heard( Vector3 from )
	{
		if ( Animal is { Health: > 0 } ) Frighten( from );
	}

	protected override void OnDestroy() => _ears?.Close();
}
