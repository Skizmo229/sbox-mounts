using System;
using Sandbox.Npcs;
using Sandbox.Npcs.Schedules;

namespace Source1.Mcv;

// What a soldier fights with, and how. The host decides that.
partial class Soldier
{
	// Ranges are in inches.
	const float MinThrowRange = 320;
	const float MaxThrowRange = 1100;
	const float MinLauncherRange = 500;
	const float MaxLauncherRange = 3000;
	const float MaxFlameRange = 400;
	/// <summary>With an enemy nearer than this, the soldier draws the sidearm instead of reloading.</summary>
	const float SidearmRange = 600;
	/// <summary>Distance that friends must have from the target of an explosive.</summary>
	const float BlastClearance = 350;
	const float MeleeDrawRange = 130;
	const float MeleeHolsterRange = 260;
	/// <summary>Chance to draw the melee weapon although the gun is loaded.</summary>
	const float MeleeDrawChance = 0.35f;
	/// <summary>Seconds to wait for a chance to throw the grenade in hand.</summary>
	const int GrenadeHoldTime = 6;

	/// <summary>Animation event of a melee swing, which reaches every machine.</summary>
	internal const string SwingTrigger = "melee_swing";

	TimeUntil _nextWeaponChoice;
	TimeUntil _nextThrow;
	TimeUntil _nextEquipmentUse;
	TimeUntil _nextMeleeDraw;
	TimeSince _sinceDraw;
	TimeSince _sinceEnemySeen = 100;
	/// <summary>Counts on every machine.</summary>
	internal TimeSince SinceMeleeSwing { get; private set; } = 100;

	/// <summary>Where the grenade in hand is meant to land.</summary>
	internal Vector3? ThrowTarget { get; private set; }
	/// <summary>The enemy whom the soldier attacks with the melee weapon.</summary>
	internal GameObject MeleeTarget { get; private set; }

	/// <summary>
	/// Decides what to fight with. Now and then the soldier throws a grenade or uses a launcher where no friend is near. They draw the
	/// sidearm if the primary weapon runs empty close to the enemy, and the melee weapon for an enemy who comes near.
	/// </summary>
	void ChooseWeapon()
	{
		if ( !_primary.IsValid() || !Weapon.IsValid() || Action is not null ) return;
		var enemy = Senses.FindBestTarget();
		if ( enemy.IsValid() ) _sinceEnemySeen = 0;
		else if ( Patient.IsValid() ) return;
		if ( Weapon is GrenadeWeapon && enemy.IsValid() && _sinceDraw < GrenadeHoldTime )
		{
			ThrowTarget = enemy.WorldPosition;
			return;
		}
		if ( !enemy.IsValid() )
		{
			if ( Weapon is not GrenadeWeapon || _sinceDraw > GrenadeHoldTime ) SwitchTo( _primary );
			return;
		}

		// There was no chance to throw this grenade.
		if ( Weapon is GrenadeWeapon )
		{
			SwitchTo( _primary );
			return;
		}

		var distance = WorldPosition.Distance( enemy.WorldPosition );
		if ( TryUseMelee( distance ) ) return;
		if ( Weapon == _equipment && _equipment.IsValid() ) PutAwayEquipment( distance );
		else ChooseGunOrGrenade( enemy, distance );
	}

	/// <summary>Draws the melee weapon for an enemy who comes near, and puts it away when they get too far.</summary>
	/// <returns>Whether that settles what to hold.</returns>
	bool TryUseMelee( float distance )
	{
		if ( Weapon == _meleeWeapon )
		{
			// The enemy can't be reached, maybe behind a fence or up a ladder, so the soldier shoots them instead.
			var isStuck = _sinceDraw > 4 && SinceMeleeSwing > 4;
			if ( distance <= MeleeHolsterRange && _sinceDraw < 12 && !isStuck ) return true;
			if ( isStuck ) _nextMeleeDraw = 10;
			SwitchTo( _primary );
			return true;
		}
		if ( !_meleeWeapon.IsValid() || distance >= MeleeDrawRange || !_nextMeleeDraw ) return false;
		_nextMeleeDraw = 3;
		if ( Weapon.Clip1 != 0 && !Weapon.IsReloading && Game.Random.Float() >= MeleeDrawChance ) return false;
		SwitchTo( _meleeWeapon );
		return true;
	}

	/// <summary>
	/// Goes back to the primary weapon once the launcher or flamethrower is empty, was used for a while, or is wrong for the distance.
	/// </summary>
	void PutAwayEquipment( float distance )
	{
		if ( _sinceDraw > 5 || _equipment is Launcher { Clip1: 0 } && _sinceDraw > 1 || !IsUsefulAt( _equipment, distance * 0.8f ) )
		{
			_nextEquipmentUse = Game.Random.Float( 15, 30 );
			SwitchTo( _primary );
		}
	}

	void ChooseGunOrGrenade( GameObject enemy, float distance )
	{
		if ( _nextEquipmentUse && _equipment.IsValid() && IsUsefulAt( _equipment, distance )
			&& (_equipment is FuelWeapon || IsClearOfFriends( enemy )) )
		{
			SwitchTo( _equipment );
		}
		else if ( _nextThrow && distance is > MinThrowRange and < MaxThrowRange && Movement?.IsMoving != true
			&& _grenades.FirstOrDefault( item => item.IsValid() ) is { } grenade && IsClearOfFriends( enemy ) )
		{
			_nextThrow = Game.Random.Float( 10, 25 );
			ThrowTarget = enemy.WorldPosition;
			SwitchTo( grenade );
			NpcVoice.Say( this, Voice, VoiceLine.Grenade, enemy );
		}
		else if ( Weapon == _primary && _primary.Clip1 == 0 && distance < SidearmRange && _sidearm is { IsValid: true, Clip1: > 0 } )
		{
			SwitchTo( _sidearm );
		}
		else if ( Weapon == _sidearm && (_sidearm.Clip1 == 0 || distance > SidearmRange * 1.5f) )
		{
			SwitchTo( _primary );
		}
	}

	/// <summary>Whether a launcher or flamethrower suits the distance. Soldiers don't fight with other equipment.</summary>
	static bool IsUsefulAt( BaseCombatWeapon equipment, float distance ) => equipment switch
	{
		Launcher { Round: Launcher.RoundTypes.Explosive } => distance is > MinLauncherRange and < MaxLauncherRange,
		FuelWeapon => distance < MaxFlameRange,
		_ => false
	};

	/// <summary>
	/// Adds to the base class: a patient comes first, a soldier with nothing to do goes to a flag, and one with a melee weapon in hand runs
	/// up to the enemy.
	/// </summary>
	protected override BaseSchedule SelectSchedule()
	{
		if ( Patient.IsValid() )
		{
			if ( CanContinueCare ) return GetSchedule<CareSchedule>();
			Patient = null;
		}
		var schedule = base.SelectSchedule();
		if ( schedule is CombatPatrolSchedule or CombatIdleSchedule or IdleSchedule )
		{
			BaseSchedule capture = null;
			SelectCapture( ref capture );
			if ( capture is not null ) return capture;
		}
		if ( Weapon is not Melee melee || schedule is not CombatEngageSchedule { Target: { } target } ) return schedule;
		MeleeTarget = target;
		bool InReach() => !target.IsValid() || melee.CanReach( EyePosition, target );
		if ( InReach() ) return schedule;
		var chase = GetSchedule<ChaseSchedule>();
		chase.Target = target;
		chase.Speed = Movement?.RunSpeed ?? 0;
		chase.InReach = false;
		chase.Reach = InReach;
		return chase;
	}

	/// <summary>The velocity with which a grenade lands on the target.</summary>
	internal Vector3 ComputeThrowVelocity( Vector3 from, Vector3 target )
	{
		// In inches per second.
		const float speed = 600;
		// Grenades fly under reduced gravity.
		const float gravityScale = 0.4f;
		var time = Math.Max( from.Distance( target ) / speed, 0.7f );
		return (target - from) / time + Scene.PhysicsWorld.Gravity * -0.5f * gravityScale * time;
	}

	/// <summary>Whether nothing solid is close in front of the soldier in the direction of the throw.</summary>
	internal bool HasRoomToThrow()
	{
		if ( ThrowTarget is not { } target ) return true;
		return !Scene.Trace.Sphere( 10, EyePosition, EyePosition + ComputeThrowVelocity( EyePosition, target ).Normal * 150 )
			.IgnoreGameObjectHierarchy( GameObject ).WithoutTags( "trigger", "projectile", "ragdoll", "playerclip" ).Run().Hit;
	}

	/// <summary>Whether no friend is near an enemy or in the line of fire.</summary>
	bool IsClearOfFriends( GameObject enemy )
	{
		var people = Scene.GetAllComponents<BaseNpc>().Select( npc => npc.GameObject )
			.Concat( Scene.GetAllComponents<PlayerController>().Select( player => player.GameObject ) );
		return !people.Any( IsFriendInDanger );

		bool IsFriendInDanger( GameObject person )
		{
			if ( person == GameObject || person == enemy ) return false;
			if ( !IsFriend( person ) && !(person.GetComponent<Soldier>().IsValid() && GetDisposition( person ) == Disposition.Neutral) )
				return false;
			var lineDistance = new Line( EyePosition, enemy.WorldPosition ).Distance( person.WorldPosition + Vector3.Up * 40 );
			return lineDistance < 40 || person.WorldPosition.Distance( enemy.WorldPosition ) < BlastClearance;
		}
	}
}
