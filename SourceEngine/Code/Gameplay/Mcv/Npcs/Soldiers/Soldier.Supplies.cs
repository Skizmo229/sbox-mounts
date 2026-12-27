using System;
using Sandbox.Npcs;
using Sandbox.Npcs.Schedules;

namespace Source1.Mcv;

// Once they have seen no enemy for a while, a medic treats the wounded and a gunner supplies whoever is short of ammunition, as the game's
// own bots do. Both throw a box, which comes back after some time.
partial class Soldier
{
	/// <summary>Seconds without an enemy before a soldier looks after others.</summary>
	const float CalmDelay = 6;
	const float PatientScanInterval = 2.5f;
	/// <summary>Seconds until a thrown box is back.</summary>
	const float BoxRestockTime = 30;
	/// <summary>Seconds between a wounded soldier's calls for a medic.</summary>
	const float MedicCallInterval = 20;
	/// <summary>In inches.</summary>
	const float PatientSightRange = 2048;
	/// <summary>Wounded soldiers only call if a medic is this near, in inches.</summary>
	const float MedicCallRange = 1500;
	const float WoundedHealthFraction = 0.4f;
	/// <summary>In inches.</summary>
	internal const float BoxThrowRange = 150;

	/// <summary>Null for a class without one.</summary>
	SupplyItem _box;
	int _boxesLeft = SupplyItem.MaxUses;
	TimeUntil _nextBoxRestock;
	TimeUntil _nextPatientScan = 3;
	TimeUntil _nextMedicCall;
	TimeSince _sinceThanks = 10;
	/// <summary>Script names of the grenades that the soldier spawned with.</summary>
	string[] _spawnedGrenades = [];

	/// <summary>Whom the soldier is looking after. Can be the soldier themselves.</summary>
	internal GameObject Patient { get; private set; }

	/// <summary>No supply box has petrol bombs.</summary>
	static bool IsRestockable( string grenade ) => !grenade.Equals( "weapon_molotov", StringComparison.OrdinalIgnoreCase );
	internal bool LacksGrenades => Health > 0
		&& _spawnedGrenades.Count( IsRestockable ) > _grenades.Count( item => item.IsValid() && IsRestockable( GetScriptName( item ) ) );

	/// <summary>Gives back the grenades that the soldier has thrown.</summary>
	/// <returns>False if none are missing.</returns>
	internal bool RestockGrenades()
	{
		if ( !LacksGrenades || !Inventory.IsValid() ) return false;
		_grenades.RemoveAll( item => !item.IsValid() );
		var held = Weapon;
		var missing = _spawnedGrenades.Where( IsRestockable ).ToList();
		foreach ( var item in _grenades ) missing.Remove( GetScriptName( item ) );
		foreach ( var name in missing )
			if ( GiveWeapon( name ) is GrenadeWeapon grenade ) _grenades.Add( grenade );
		if ( held.IsValid() && Weapon != held ) Inventory.Switch( held );
		return true;
	}

	internal void SayThanks()
	{
		if ( _sinceThanks < 5 || Health <= 0 ) return;
		_sinceThanks = 0;
		NpcVoice.PlaySoundScript( this, $"{Voice}.ResponseThanks0{Game.Random.Int( 1, 2 )}" );
	}

	/// <summary>NPCs regard others of their own faction as neutral, so a neutral soldier of the same side is a friend too.</summary>
	bool IsFriend( GameObject person ) => GetDisposition( person ) is var disposition && (disposition == Disposition.Friendly
		|| disposition == Disposition.Neutral && person.GetComponent<Soldier>()?.Team == Team);

	bool IsCalm => _sinceEnemySeen > CalmDelay && !Senses.FindBestTarget().IsValid();

	/// <summary>Gets used boxes back, calls for a medic, and looks for someone to treat or supply.</summary>
	void UpdateCare()
	{
		if ( _boxesLeft >= SupplyItem.MaxUses ) _nextBoxRestock = BoxRestockTime;
		else if ( _nextBoxRestock )
		{
			_boxesLeft++;
			_nextBoxRestock = BoxRestockTime;
		}

		if ( !_nextPatientScan || Patient.IsValid() ) return;
		_nextPatientScan = PatientScanInterval;
		if ( _nextMedicCall && SupplyRules.IsHurt( GameObject, WoundedHealthFraction )
			&& Scene.GetAllComponents<Soldier>().Any( CanTreatMe ) )
		{
			_nextMedicCall = MedicCallInterval;
			NpcVoice.PlaySoundScript( this, $"{Voice}.NeedMedic0{Game.Random.Int( 1, 3 )}" );
		}

		if ( !_box.IsValid() || _boxesLeft == 0 || !IsCalm || Action is not null
			|| ActiveSchedule is { Priority: >= SchedulePriorities.Alert } and not CombatSearchSchedule ) return;
		Patient = FindPatient();
		if ( Patient.IsValid() ) EndCurrentSchedule();

		bool CanTreatMe( Soldier other ) => other != this && other.Health > 0 && other._box is { IsValid: true, Heals: true }
			&& other.WorldPosition.Distance( WorldPosition ) < MedicCallRange && other.IsFriend( GameObject );
	}

	/// <summary>The nearest friend in sight who needs the box, or else the soldier, if it can heal them. Null for nobody.</summary>
	GameObject FindPatient()
	{
		bool NeedsBox( GameObject person )
		{
			if ( _box.Heals ) return SupplyRules.IsHurt( person, WoundedHealthFraction );
			// Soldiers only get grenades from the box. Players get rounds, and need them once they are down to less than half.
			return person.GetComponent<Soldier>() is not null ? SupplyRules.NeedsRounds( person, true ) : SupplyRules.IsLowOnAmmo( person );
		}

		var patient = SupplyRules.FindPeople( Scene )
			.Where( person => person != GameObject && person.WorldPosition.Distance( WorldPosition ) < PatientSightRange
				&& IsFriend( person ) && NeedsBox( person ) && HasLineOfSight( person ) )
			.OrderBy( person => person.WorldPosition.DistanceSquared( WorldPosition ) ).FirstOrDefault();
		return patient ?? (_box.Heals && SupplyRules.IsHurt( GameObject ) ? GameObject : null);
	}

	/// <summary>Whether nothing solid is between the soldier's eyes and the middle of a person.</summary>
	internal bool HasLineOfSight( GameObject person ) => person == GameObject
		|| !Scene.Trace.Ray( EyePosition, Body( person ).Center ).IgnoreGameObjectHierarchy( GameObject )
			.IgnoreGameObjectHierarchy( person ).WithoutTags( "trigger", "player", "npc", "ragdoll", "projectile", "playerclip" ).Run().Hit;

	internal bool CanContinueCare => Patient.IsValid() && Health > 0 && !Senses.FindBestTarget().IsValid()
		&& Npcs.HealthOf( Patient ) is { Health: > 0 };

	internal void SwitchToBox() => SwitchTo( _box );

	/// <summary>Throws the box to the patient. Medics who are their own patient heal themselves.</summary>
	internal void ThrowBox()
	{
		if ( !_box.IsValid() || Weapon != _box || _boxesLeft == 0 || !Patient.IsValid() ) return;
		if ( Patient == GameObject )
		{
			if ( !SupplyRules.Heal( GameObject, SupplyRules.KitHealth ) ) return;
			SupplyRules.PlaySound( "HealthKit.Use", EyePosition );
		}
		else
		{
			// In inches per second.
			const float speed = 350;
			var target = Body( Patient ).Center;
			var from = EyePosition + (target - EyePosition).Normal * 26 + Vector3.Down * 6;
			var time = Math.Max( from.Distance( target ) / speed, 0.2f );
			_box.Throw( GameObject, from, (target - from) / time - Scene.PhysicsWorld.Gravity * 0.5f * time );
		}
		_box.PlayUseGesture();
		_boxesLeft--;
	}

	internal void EndCare()
	{
		Patient = null;
		SwitchTo( _primary );
	}
}
