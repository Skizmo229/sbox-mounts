using System;
using Sandbox.Npcs;
using Sandbox.Npcs.Schedules;
using Sandbox.Npcs.Tasks;

namespace Source1.Mcv;

// What a soldier does with the box of their class, as the game's own bots do. Once they have seen no enemy for a while, a medic treats the
// wounded and a gunner supplies whoever is short of ammunition.
partial class Soldier
{
	// In seconds: how long no enemy must have been seen, how often they look for someone in need, how long until a used box is back, and
	// how often a wounded soldier calls for a medic.
	const float CalmTime = 6, CareInterval = 2.5f, BoxTime = 30, CallInterval = 20;
	// In inches: how far away they notice someone in need, and how near a medic must be for a call.
	const float CareSight = 2048, CallRange = 1500;
	/// <summary>Someone with less than this share of their health counts as wounded.</summary>
	const float WoundedShare = 0.4f;
	/// <summary>How near a soldier comes to someone to throw them a box, in inches.</summary>
	internal const float CareRange = 150;

	/// <summary>The medical or ammunition box, or null for a class without one.</summary>
	Supplies _box;
	/// <summary>
	/// How many boxes the soldier has left to throw. While there are less than the most, one comes back
	/// every <see cref="BoxTime"/> seconds.
	/// </summary>
	int _boxes = Supplies.Most;
	TimeUntil _nextBox, _nextCare = 3, _nextCall;
	TimeSince _thanked = 10;
	/// <summary>The script names of the grenades that the soldier spawned with.</summary>
	string[] _grenadeNames = [];

	/// <summary>The person whom the soldier is looking after, who can be the soldier themselves.</summary>
	internal GameObject Patient { get; private set; }

	/// <summary>Whether boxes have this grenade. None has petrol bombs.</summary>
	static bool ComesInBoxes( string grenade ) => !grenade.Equals( "weapon_molotov", StringComparison.OrdinalIgnoreCase );
	internal bool LacksGrenades => Health > 0
		&& _grenadeNames.Count( ComesInBoxes ) > _grenades.Count( item => item.IsValid() && ComesInBoxes( NameOf( item ) ) );

	/// <summary>
	/// Gives back the grenades that the soldier has thrown, except for the petrol bombs, which no box has. False if none are missing.
	/// </summary>
	internal bool Restock()
	{
		if ( !LacksGrenades || !Inventory.IsValid() ) return false;
		_grenades.RemoveAll( item => !item.IsValid() );
		var held = Weapon;
		var missing = _grenadeNames.Where( ComesInBoxes ).ToList();
		foreach ( var item in _grenades ) missing.Remove( NameOf( item ) );
		foreach ( var name in missing )
			if ( Give( name ) is GrenadeWeapon grenade ) _grenades.Add( grenade );
		if ( held.IsValid() && Weapon != held ) Inventory.Switch( held );
		return true;
	}

	/// <summary>Says thanks, unless the soldier did so in the last five seconds.</summary>
	internal void Thank()
	{
		if ( _thanked < 5 || Health <= 0 ) return;
		_thanked = 0;
		NpcVoice.PlaySoundScript( this, $"{Voice}.ResponseThanks0{Game.Random.Int( 1, 2 )}" );
	}

	/// <summary>
	/// Whether someone is on the soldier's side. NPCs regard others of their own side as neutral, so a neutral
	/// soldier counts if the sides are the same.
	/// </summary>
	bool IsFriend( GameObject person ) => GetDisposition( person ) is var regard && (regard == Disposition.Friendly
		|| regard == Disposition.Neutral && person.GetComponent<Soldier>()?.Team == Team);

	/// <summary>Whether no enemy has been seen for a while.</summary>
	bool IsCalm => _sawEnemy > CalmTime && !Senses.FindBestTarget().IsValid();

	/// <summary>Now and then looks for someone to treat or supply. A wounded soldier calls for a medic, if one is near.</summary>
	void Care()
	{
		if ( _boxes >= Supplies.Most ) _nextBox = BoxTime;
		else if ( _nextBox )
		{
			_boxes++;
			_nextBox = BoxTime;
		}

		if ( !_nextCare || Patient.IsValid() ) return;
		_nextCare = CareInterval;
		if ( _nextCall && Aid.IsHurt( GameObject, WoundedShare ) && Scene.GetAllComponents<Soldier>().Any( CanTreatMe ) )
		{
			_nextCall = CallInterval;
			NpcVoice.PlaySoundScript( this, $"{Voice}.NeedMedic0{Game.Random.Int( 1, 3 )}" );
		}

		if ( !_box.IsValid() || _boxes == 0 || !IsCalm || Action is not null
			|| ActiveSchedule is { Priority: >= SchedulePriorities.Alert } and not CombatSearchSchedule ) return;
		Patient = FindPatient();
		if ( Patient.IsValid() ) EndCurrentSchedule();

		bool CanTreatMe( Soldier other ) => other != this && other.Health > 0 && other._box is { IsValid: true, Heals: true }
			&& other.WorldPosition.Distance( WorldPosition ) < CallRange && other.IsFriend( GameObject );
	}

	/// <summary>
	/// The nearest person on the soldier's side who needs the box and is in sight, or else the soldier,
	/// if it can heal them. Null for nobody.
	/// </summary>
	GameObject FindPatient()
	{
		bool Needs( GameObject person )
		{
			if ( _box.Heals ) return Aid.IsHurt( person, WoundedShare );
			// For soldiers the box only has grenades. Players get rounds from it, and need them when they are down to less than half.
			return person.GetComponent<Soldier>() is not null ? Aid.NeedsRounds( person, true ) : Aid.IsLow( person );
		}

		var patient = Aid.People( Scene )
			.Where( person => person != GameObject && person.WorldPosition.Distance( WorldPosition ) < CareSight
				&& IsFriend( person ) && Needs( person ) && Sees( person ) )
			.OrderBy( person => person.WorldPosition.DistanceSquared( WorldPosition ) ).FirstOrDefault();
		return patient ?? (_box.Heals && Aid.IsHurt( GameObject ) ? GameObject : null);
	}

	/// <summary>Whether nothing solid is between the soldier's eyes and a person's middle.</summary>
	internal bool Sees( GameObject person ) => person == GameObject
		|| !Scene.Trace.Ray( EyePosition, Body( person ).Center ).IgnoreGameObjectHierarchy( GameObject )
			.IgnoreGameObjectHierarchy( person ).WithoutTags( "trigger", "player", "npc", "ragdoll", "projectile", "playerclip" ).Run().Hit;

	/// <summary>Whether the soldier can go on looking after the patient: both are alive, and no enemy is in sight.</summary>
	internal bool StillCares => Patient.IsValid() && Health > 0 && !Senses.FindBestTarget().IsValid()
		&& Npcs.HealthOf( Patient ) is { Health: > 0 };

	/// <summary>Takes the box into the hands.</summary>
	internal void TakeBox() => Take( _box );

	/// <summary>Throws the box to the patient. A medic who is their own patient uses it on themselves.</summary>
	internal void UseBox()
	{
		if ( !_box.IsValid() || Weapon != _box || _boxes == 0 || !Patient.IsValid() ) return;
		if ( Patient == GameObject )
		{
			if ( !Aid.Heal( GameObject, Aid.Kit ) ) return;
			Aid.PlaySound( "HealthKit.Use", EyePosition );
		}
		else
		{
			// In inches a second.
			const float pace = 350;
			var middle = Body( Patient ).Center;
			var from = EyePosition + (middle - EyePosition).Normal * 26 + Vector3.Down * 6;
			var time = Math.Max( from.Distance( middle ) / pace, 0.2f );
			_box.Throw( GameObject, from, (middle - from) / time - Scene.PhysicsWorld.Gravity * 0.5f * time );
		}
		_box.Show();
		_boxes--;
	}

	/// <summary>Forgets the patient and takes the main weapon again.</summary>
	internal void EndCare()
	{
		Patient = null;
		Take( _main );
	}
}

/// <summary>A soldier walks up to someone in need, faces them, takes out a box and throws it to them.</summary>
public sealed class CareSchedule : BaseSchedule
{
	public override int Priority => SchedulePriorities.Alert;
	Soldier Soldier => Npc as Soldier;

	protected override void OnStart()
	{
		if ( Soldier is not { Patient: { } patient } soldier ) return;
		if ( patient != soldier.GameObject )
		{
			if ( soldier.WorldPosition.Distance( patient.WorldPosition ) > Soldier.CareRange || !soldier.Sees( patient ) )
				AddTask( new MoveToTask( patient, Soldier.CareRange * 0.8f ) { FaceTarget = patient } );
			AddTask( new LookAtTask( patient ) );
		}
		AddTask( new CareTask() );
	}

	protected override void OnEnd()
	{
		Npc.Animation.ClearLookTarget();
		Npc.Movement?.Stop();
		Soldier?.EndCare();
	}

	protected override bool ShouldCancel() => Soldier?.StillCares != true;
}

/// <summary>A soldier takes out the box, throws it, and waits until the arm is back.</summary>
public sealed class CareTask : BaseTask
{
	// In seconds.
	const float DrawTime = 0.6f, ThrowTime = 0.8f;
	TimeSince _started;
	bool _thrown;
	Soldier Soldier => Npc as Soldier;

	protected override void OnStart()
	{
		_started = 0;
		Npc.Movement?.Stop();
		Soldier.TakeBox();
	}

	protected override TaskResult OnUpdate()
	{
		var soldier = Soldier;
		if ( soldier.Patient != soldier.GameObject && soldier.Patient.IsValid() )
		{
			var toPatient = (soldier.Patient.WorldPosition - soldier.WorldPosition).WithZ( 0 );
			soldier.WorldRotation = Rotation.Lerp( soldier.WorldRotation, Rotation.LookAt( toPatient ), Time.Delta * 8 );
		}
		if ( !_thrown && _started > DrawTime )
		{
			// The patient has walked away or out of sight.
			if ( !soldier.Sees( soldier.Patient )
				|| soldier.WorldPosition.Distance( soldier.Patient.WorldPosition ) > Soldier.CareRange * 1.5f ) return TaskResult.Failed;
			_thrown = true;
			soldier.UseBox();
		}
		return _started > DrawTime + ThrowTime ? TaskResult.Success : TaskResult.Running;
	}
}
