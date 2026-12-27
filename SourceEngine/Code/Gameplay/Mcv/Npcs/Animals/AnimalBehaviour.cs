using System;
using Sandbox.Npcs;
using Sandbox.Npcs.Layers;

namespace Source1.Mcv;

/// <summary>
/// What an <see cref="Animal"/> does by itself: it wanders around its home, follows its leader, moves off from people who come near, and
/// flees from shots and attackers, or charges them (<see cref="Animal.ChargesAttackers"/>). The game's chicken listens to shots and bullet
/// impacts in the same way (events weapon_fire and bullet_impact). The distances and times are this mount's own.
/// </summary>
[Hide]
public sealed class AnimalBehaviour : CreatureBehaviour, INpcPart
{
	enum Mood { Calm, Avoiding, Fleeing, Charging }

	const float PeopleScanInterval = 0.4f;
	const float RepathInterval = 0.5f;
	const float ChargeDuration = 8;
	const float RamCooldown = 1.5f;
	/// <summary>A bullet that lands within this distance (inches) scares the animal, however far away it was fired.</summary>
	const float BulletImpactRange = 300;

	Mood _mood;
	/// <summary>The place that it wanders around.</summary>
	Vector3 _home;
	Vector3 _dangerPosition;
	GameObject _chargeTarget;
	/// <summary>When it stops avoiding or fleeing.</summary>
	TimeUntil _fearEnds;
	TimeUntil _nextWander;
	TimeUntil _nextIdleSound;
	TimeUntil _nextPeopleScan;
	TimeSince _sincePath = 10;
	TimeSince _sinceRam = 10;
	TimeSince _sinceChargeStart;
	GunfireListener _gunfireListener;

	Animal Animal => Npc as Animal;

	public override IEnumerable<(string Name, bool Loop)> AnimationChoices => [];
	protected override void OnConfigure( Model model, ModelSequences sequences ) { }

	protected override void OnStart()
	{
		_home = WorldPosition;
		_nextIdleSound = Game.Random.Float( 2, 10 );
		_nextWander = Game.Random.Float( 1, 6 );
	}

	float WalkSpeed => Animal.WalkSpeed > 0 ? Animal.WalkSpeed : Npc.PaceFor( false );
	float RunSpeed => Animal.RunSpeed > 0 ? Animal.RunSpeed : Npc.PaceFor( true );

	public override bool Think( GameObject target )
	{
		if ( Animal is not { } animal || animal.Health <= 0 ) return true;
		_gunfireListener ??= new( this, BulletImpactRange, OnShotHeard );
		_gunfireListener.HearingRange = animal.HearingRange;
		_gunfireListener.SubscribeToNewWeapons();
		if ( Npc.IsAirborne || Npc.Movement is not { } mover ) return true;

		if ( _mood == Mood.Charging && IsChargeOver() ) CalmDown();
		if ( _mood is Mood.Fleeing or Mood.Avoiding && _fearEnds <= 0 ) CalmDown();

		switch ( _mood )
		{
			case Mood.Charging:
				ChargeTarget( mover );
				break;
			case Mood.Fleeing or Mood.Avoiding:
				Flee( mover );
				break;
			default:
				if ( TryAvoidPeople() ) break;
				if ( Npc.Leader.IsValid() ) FollowLeader( mover, Npc.Leader );
				else Wander( mover );
				if ( _nextIdleSound <= 0 )
				{
					_nextIdleSound = Game.Random.Float( 6, 20 );
					animal.PlayVoice( "Idle" );
				}
				break;
		}
		return true;
	}

	bool IsChargeOver() => !_chargeTarget.IsValid() || Npcs.HealthOf( _chargeTarget ) is not { Health: > 0 }
		|| _sinceChargeStart > ChargeDuration;

	void CalmDown()
	{
		_mood = Mood.Calm;
		_chargeTarget = null;
		// From here on it wanders around the place that it fled to.
		_home = WorldPosition;
		_nextWander = Game.Random.Float( 2, 6 );
		Npc.Movement?.Stop();
	}

	/// <summary>Makes the animal flee, unless it is charging.</summary>
	void Frighten( Vector3 danger )
	{
		if ( _mood == Mood.Charging ) return;
		_dangerPosition = danger;
		_fearEnds = Animal.PanicTime;
		if ( _mood != Mood.Fleeing ) Animal.PlayVoice( "Panic" );
		_mood = Mood.Fleeing;
		_sincePath = RepathInterval;
	}

	/// <summary>Hurries off a few steps from the nearest person within <see cref="Animal.ShyDistance"/>, without a cry of panic.</summary>
	/// <returns>True if this look around found somebody. It only looks every <see cref="PeopleScanInterval"/>.</returns>
	bool TryAvoidPeople()
	{
		if ( Animal.ShyDistance <= 0 || _nextPeopleScan > 0 ) return false;
		_nextPeopleScan = PeopleScanInterval;
		var nearest = Characters.FindNearest( Scene, WorldPosition, Animal.ShyDistance, person =>
			person != GameObject && person != Npc.Leader && person.GetComponent<Animal>() is null && person.GetComponent<Fish>() is null );
		if ( !nearest.IsValid() ) return false;
		_dangerPosition = nearest.WorldPosition;
		_fearEnds = 1.5f;
		_mood = Mood.Avoiding;
		_sincePath = RepathInterval;
		return true;
	}

	/// <summary>Runs away from the danger, with a detour where the straight way is blocked.</summary>
	void Flee( MovementLayer mover )
	{
		if ( _sincePath < RepathInterval ) return;
		_sincePath = 0;
		var away = (WorldPosition - _dangerPosition).WithZ( 0 );
		away = away.LengthSquared > 1 ? away.Normal : Rotation.FromYaw( Game.Random.Float( 0, 360 ) ).Forward;
		var distance = _mood == Mood.Avoiding ? 160 : 360;
		foreach ( var detour in new[] { 0f, 35, -35, 70, -70, 110, -110 } )
		{
			var spot = WorldPosition + Rotation.FromYaw( detour + Game.Random.Float( -15, 15 ) ) * away * distance;
			if ( mover.ProjectPoint( spot ) is not { } point || MathF.Abs( point.z - WorldPosition.z ) > 96
				|| point.WithZ( 0 ).Distance( WorldPosition.WithZ( 0 ) ) < distance * 0.4f ) continue;
			mover.MoveTo( point, 16, RunSpeed );
			return;
		}
	}

	void Wander( MovementLayer mover )
	{
		if ( _nextWander > 0 ) return;
		_nextWander = Game.Random.Float( 4, 12 );
		if ( Game.Random.Float() > 0.6f ) return;
		var spot = _home + Rotation.FromYaw( Game.Random.Float( 0, 360 ) ).Forward * Game.Random.Float( 32, Animal.WanderRadius );
		if ( mover.ProjectPoint( spot ) is { } point && MathF.Abs( point.z - _home.z ) < 64 ) mover.MoveTo( point, 16, WalkSpeed );
	}

	void FollowLeader( MovementLayer mover, GameObject leader )
	{
		_home = leader.WorldPosition;
		if ( _sincePath < RepathInterval ) return;
		_sincePath = 0;
		var distance = leader.WorldPosition.WithZ( 0 ).Distance( WorldPosition.WithZ( 0 ) );
		if ( distance > 96 ) mover.MoveTo( leader.WorldPosition, 64, distance > 300 ? RunSpeed : WalkSpeed, leader );
		else if ( mover.MoveTarget is not null ) mover.Stop();
	}

	void ChargeTarget( MovementLayer mover )
	{
		var bounds = Npc.Renderer?.Model?.Bounds ?? BBox.FromPositionAndSize( 0, 32 );
		var reach = bounds.Size.x * 0.5f + 28;
		var distance = _chargeTarget.WorldPosition.WithZ( 0 ).Distance( WorldPosition.WithZ( 0 ) );
		if ( distance <= reach )
		{
			var direction = (_chargeTarget.WorldPosition - WorldPosition).WithZ( 0 ).Normal;
			WorldRotation = Rotation.Slerp( WorldRotation, Rotation.LookAt( direction ), Math.Min( Time.Delta * 8, 1 ) );
			if ( _sinceRam > RamCooldown && WorldRotation.Forward.Dot( direction ) > 0.5f ) Ram( direction );
			return;
		}
		if ( _sincePath < 0.25f ) return;
		_sincePath = 0;
		mover.MoveTo( _chargeTarget.WorldPosition, reach * 0.5f, RunSpeed, _chargeTarget );
	}

	void Ram( Vector3 direction )
	{
		_sinceRam = 0;
		var damage = Animal.RamDamage;
		var hitPosition = CombatNpc.Body( _chargeTarget ).Center;
		var impulse = (direction + Vector3.Up * 0.4f).Normal * DamageForce.FromDamage( damage ) * 2;
		Npc.Damage( _chargeTarget, WorldPosition + Vector3.Up * 24, hitPosition, "melee", damage, impulse: impulse );
		if ( Npcs.IsPlayer( _chargeTarget ) ) CreatureNpc.KnockbackPlayer( _chargeTarget, direction * 420 + Vector3.Up * 220 );
		Animal.PlayVoice( "Moo" );
	}

	void INpcPart.OnNpcHurt( Component.IDamageable.DamageEvent damage )
	{
		if ( Animal is not { } animal || animal.Health <= 0 ) return;
		var attacker = damage.Instigator;
		if ( animal.ChargesAttackers && attacker.IsValid() && attacker != GameObject && Npcs.HealthOf( attacker ) is { Health: > 0 } )
		{
			if ( _mood != Mood.Charging ) _sinceChargeStart = 0;
			_chargeTarget = attacker;
			_mood = Mood.Charging;
			_sincePath = 1;
			return;
		}
		Frighten( attacker.IsValid() && attacker != GameObject ? attacker.WorldPosition : damage.DamageInfo.Origin );
	}

	void OnShotHeard( Vector3 origin )
	{
		if ( Animal is { Health: > 0 } ) Frighten( origin );
	}

	protected override void OnDestroy() => _gunfireListener?.UnsubscribeAll();
}
