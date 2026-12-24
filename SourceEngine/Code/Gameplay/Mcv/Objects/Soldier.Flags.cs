using System;
using Sandbox.Npcs;
using Sandbox.Npcs.Schedules;
using Sandbox.Npcs.Tasks;
using FlagSide = Source1.Mcv.Teams.FlagSide;

namespace Source1.Mcv;

// What a soldier does with the flags of conquest, as the game's own bots do. With no enemy in sight and nobody to look after, they run to a
// flag that isn't their side's, stand beside it until it is, and go on to the next.
partial class Soldier
{
	/// <summary>
	/// Whether the soldier runs to flags that aren't their side's and takes them, when there is nobody to fight or to help.
	/// </summary>
	[Property, ClientEditable] public bool CapturesFlags { get; set; } = true;

	// Seconds between two looks for a flag, and seconds that a flag is left alone after the soldier found no way to it.
	const float SeekInterval = 1, AvoidTime = 20;
	/// <summary>
	/// How much farther a soldier goes to a flag that nobody is taking yet, rather than join others at a nearer one. In inches.
	/// </summary>
	const float CrowdDistance = 1500;

	TimeUntil _nextSeek;
	/// <summary>The flags that the soldier found no way to, with the time that they are left alone for.</summary>
	readonly Dictionary<CaptureFlag, TimeUntil> _avoided = [];

	/// <summary>The flag that the soldier is going to or stands beside, or null.</summary>
	internal CaptureFlag Goal { get; private set; }
	/// <summary>The place beside that flag where the soldier wants to stand.</summary>
	internal Vector3 GoalSpot { get; private set; }

	/// <summary>
	/// Whether a flag needs the soldier. That is a flag of nobody or of an enemy, or a flag of the
	/// soldier's side that someone is taking away.
	/// </summary>
	bool Wants( CaptureFlag flag ) => flag.IsValid() && flag.InPlay
		&& (!Teams.AtPeace( flag.Owner, Team )
			|| flag.Owner == Team && flag.State is CaptureFlag.States.Neutralizing or CaptureFlag.States.Capturing);

	/// <summary>
	/// Whether the soldier can go on with the flag: it still needs them, and there is no leader, patient or enemy to see to.
	/// </summary>
	internal bool StillCaptures => CapturesFlags && Health > 0 && Wants( Goal )
		&& !Leader.IsValid() && !Patient.IsValid() && !Senses.FindBestTarget().IsValid();

	/// <summary>
	/// Finds the nearest flag that needs the soldier. A flag that enough others of their side are taking already counts as farther away, so
	/// that a squad spreads out if there are several flags.
	/// </summary>
	bool FindFlag()
	{
		Goal = null;
		if ( !CapturesFlags || Team == FlagSide.Neutral || Movement is null || Leader.IsValid() ) return false;
		var others = Scene.GetAllComponents<Soldier>()
			.Where( other => other != this && other.Health > 0 && other.Goal.IsValid() && other.Team == Team ).ToArray();
		var flags = Scene.GetAllComponents<CaptureFlag>()
			.Where( flag => Wants( flag ) && !(_avoided.TryGetValue( flag, out var end ) && !end) )
			.OrderBy( flag => flag.WorldPosition.Distance( WorldPosition )
				+ CrowdDistance * Math.Max( others.Count( other => other.Goal == flag ) + 1 - flag.PeopleNeeded, 0 ) );
		foreach ( var flag in flags )
		{
			var taken = others.Where( other => other.Goal == flag ).Select( other => other.GoalSpot );
			if ( flag.FindSpot( Movement.ProjectPoint, [.. taken] ) is { } spot )
			{
				(Goal, GoalSpot) = (flag, spot);
				return true;
			}
			_avoided[flag] = AvoidTime;
		}
		return false;
	}

	/// <summary>
	/// Once a second, sends a soldier who is only passing the time to a flag, without waiting for them to finish their walk.
	/// </summary>
	partial void SeekFlag()
	{
		if ( !_nextSeek || !CapturesFlags ) return;
		_nextSeek = SeekInterval;
		if ( ActiveSchedule is not (CombatPatrolSchedule or CombatIdleSchedule or IdleSchedule)
			|| Leader.IsValid() || Senses.FindBestTarget().IsValid() ) return;
		// This only finds out whether there is a flag. SelectCapture then chooses it, when the soldier selects a new schedule.
		var needed = FindFlag();
		Goal = null;
		if ( needed ) EndCurrentSchedule();
	}

	partial void SelectCapture( ref BaseSchedule schedule )
	{
		if ( StillCaptures || FindFlag() ) schedule = GetSchedule<CaptureSchedule>();
	}

	/// <summary>Since the soldier was last moved by <see cref="Squeeze"/>.</summary>
	TimeSince _squeezed = 100;

	/// <summary>
	/// Frees a soldier who is stuck between things that the navigation mesh sees a way through. They are moved a few steps on
	/// along that way, to the first place where they can stand and that they can see from here. This isn't tried again for a
	/// while, because there may be no way at all.
	/// </summary>
	internal bool Squeeze( Vector3 spot )
	{
		// In inches: how far apart the places to try are, the nearest and the farthest of them along the way, and how far up and down the
		// floor is looked for. "again" is in seconds.
		const float step = 16, least = 48, most = 192, again = 10, rise = 18;
		if ( _squeezed < again ) return false;
		var body = BBox.FromHeightAndRadius( 70, 15 );
		var (at, gone) = (WorldPosition, 0f);
		foreach ( var corner in Scene.NavMesh.CalculatePath( new() { Start = at, Target = spot } ).Points )
			while ( at.Distance( corner.Position ) > step )
			{
				at += (corner.Position - at).Normal * step;
				gone += step;
				if ( gone > most ) return false;
				if ( gone < least ) continue;
				var floor = Scene.Trace.Box( body, at + Vector3.Up * rise, at + Vector3.Down * rise )
					.IgnoreGameObjectHierarchy( GameObject ).WithoutTags( "trigger", "projectile", "ragdoll" ).Run();
				if ( floor.StartedSolid || !floor.Hit ) continue;
				var sight = Scene.Trace.Ray( EyePosition, floor.EndPosition + Vector3.Up * 60 ).IgnoreGameObjectHierarchy( GameObject )
					.WithoutTags( "trigger", "projectile", "ragdoll" ).Run();
				if ( sight.Hit ) continue;
				_squeezed = 0;
				WorldPosition = floor.EndPosition;
				GetComponent<NavMeshAgent>()?.SetAgentPosition( floor.EndPosition );
				return true;
			}
		return false;
	}

	/// <summary>Lets go of the flag. If the soldier found no way to it, they leave it alone for a while.</summary>
	internal void EndCapture( bool noWay )
	{
		if ( noWay && Goal.IsValid() ) _avoided[Goal] = AvoidTime;
		Goal = null;
	}
}

/// <summary>A soldier runs to a place beside a flag, and stays there until the flag is their side's.</summary>
public sealed class CaptureSchedule : BaseSchedule
{
	Soldier Soldier => Npc as Soldier;
	/// <summary>Whether the soldier couldn't get to the flag.</summary>
	internal bool NoWay { get; set; }

	protected override void OnStart()
	{
		NoWay = false;
		if ( Soldier is not { Goal: { } flag } soldier ) return;
		var distance = soldier.WorldPosition.WithZ( 0 ).Distance( soldier.GoalSpot.WithZ( 0 ) );
		if ( !flag.Holds( soldier.GameObject ) || distance > 64 )
			AddTask( new RunToFlagTask( this, soldier.GoalSpot ) { Speed = soldier.Movement.RunSpeed } );
		AddTask( new HoldFlagTask() );
	}

	protected override void OnEnd()
	{
		Npc.Movement?.Stop();
		Soldier?.EndCapture( NoWay );
	}

	protected override bool ShouldCancel() => Soldier?.StillCaptures != true;
}

/// <summary>
/// A soldier runs to a flag. If they get stuck, they may be moved past the obstacle (<see cref="Soldier.Squeeze"/>). If that fails too, the
/// schedule is told that there is no way.
/// </summary>
public sealed class RunToFlagTask : MoveToTask
{
	readonly CaptureSchedule _schedule;
	readonly Vector3 _spot;
	// Where the soldier last got ahead, and since when they haven't.
	Vector3 _last;
	TimeSince _moved;

	public RunToFlagTask( CaptureSchedule schedule, Vector3 spot ) : base( spot, 24 ) => (_schedule, _spot) = (schedule, spot);

	protected override TaskResult OnUpdate()
	{
		var result = base.OnUpdate();
		if ( Npc.WorldPosition.Distance( _last ) > 24 ) (_last, _moved) = (Npc.WorldPosition, 0);
		// The task fails, and the soldier then starts out for the flag again from where they were moved to.
		if ( result == TaskResult.Failed && _moved > 0.8f && Npc is Soldier soldier && soldier.Squeeze( _spot ) ) return result;
		if ( result == TaskResult.Failed
			|| result == TaskResult.Success && (Npc as Soldier)?.Goal is { } flag && !flag.Holds( Npc.GameObject ) ) _schedule.NoWay = true;
		return result;
	}
}

/// <summary>A soldier stands beside a flag and looks around for anyone who comes to take it back.</summary>
public sealed class HoldFlagTask : BaseTask
{
	TimeUntil _nextLook;
	// The direction that the soldier looks in, in degrees.
	float _yaw;

	Soldier Soldier => Npc as Soldier;

	protected override void OnStart() => Npc.Movement?.Stop();

	protected override TaskResult OnUpdate()
	{
		var soldier = Soldier;
		if ( !soldier.Goal.IsValid() || !soldier.Goal.Holds( soldier.GameObject ) ) return TaskResult.Failed;
		if ( _nextLook )
		{
			_nextLook = Game.Random.Float( 1.5f, 3 );
			// The soldier looks away from the flag, up to 110 degrees to either side, because someone may be hiding close by.
			var outward = (soldier.WorldPosition - soldier.Goal.WorldPosition).WithZ( 0 );
			_yaw = (outward.Length > 1 ? Rotation.LookAt( outward ).Yaw() : soldier.WorldRotation.Yaw()) + Game.Random.Float( -110, 110 );
		}
		soldier.WorldRotation = Rotation.Slerp( soldier.WorldRotation, Rotation.FromYaw( _yaw ), Math.Min( Time.Delta * 4, 1 ) );
		return TaskResult.Running;
	}
}
