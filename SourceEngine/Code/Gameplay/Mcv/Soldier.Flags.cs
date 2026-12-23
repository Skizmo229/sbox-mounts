using System;
using Sandbox.Npcs;
using Sandbox.Npcs.Schedules;
using Sandbox.Npcs.Tasks;
using FlagSide = Source1.Mcv.CaptureFlag.FlagSide;

namespace Source1.Mcv;

// What a soldier does with the flags of conquest, as the game's own bots do: with no enemy about and no one to see to, they run to
// one that isn't their side's, stand beside it until it is, and go on to the next.
partial class Soldier
{
	/// <summary>Runs to the flags that aren't their side's and takes them, whenever there is no one to fight or to help.</summary>
	[Property, ClientEditable] public bool CapturesFlags { get; set; } = true;

	const float SeekInterval = 1, AvoidTime = 20;
	/// <summary>How much farther someone goes to a flag that no one is on their way to, rather than join another.</summary>
	const float CrowdDistance = 1500;

	TimeUntil _nextSeek;
	readonly Dictionary<CaptureFlag, TimeUntil> _avoided = [];

	/// <summary>The flag they are going to or stand beside, and where.</summary>
	internal CaptureFlag Goal { get; private set; }
	internal Vector3 GoalSpot { get; private set; }

	/// <summary>Whom they fight for. Someone made friendly or hostile against their army's nature has gone over to the other side.</summary>
	internal FlagSide Team => Army is not { } army ? FlagSide.Neutral : Friendly == army.Friendly ? army.Flag : Friendly ? FlagSide.US : FlagSide.VC;

	bool TakesSides => Army is not null && Faction is Factions.Ally or Factions.Enemy;

	/// <summary>
	/// Soldiers fight those of the other sides, unless the two are at peace, and leave their own alone. Factions alone would have the
	/// Germans get along with the Viet Cong. What someone did to them has a priority, and goes before that. Anyone else who is out to
	/// get them they fight on sight, where their faction would wait for the first hit: the Viet Cong's takes no notice of monsters.
	/// </summary>
	public override Relationship GetRelationship( GameObject target )
	{
		var relation = base.GetRelationship( target );
		if ( relation.Priority > 0 || !TakesSides || !target.IsValid() || target == GameObject ) return relation;
		// A player in uniform is a soldier of that army to them.
		if ( PlayerSoldier.Of( target )?.Army is { } army )
			return new( army.Flag == Team ? Disposition.Friendly : CaptureFlag.AtPeace( army.Flag, Team ) ? Disposition.Neutral : Disposition.Hostile );
		if ( target.GetComponent<Soldier>() is not { TakesSides: true } other )
			return relation.Disposition != Disposition.Hostile && IsAfterUs( target ) ? new( Disposition.Hostile ) : relation;
		if ( !CaptureFlag.AtPeace( other.Team, Team ) ) return new( Disposition.Hostile );
		return relation.Disposition == Disposition.Hostile ? new( Disposition.Neutral ) : relation;
	}

	/// <summary>An animal that was hit counts whoever did it as an enemy too, but most only run away.</summary>
	bool IsAfterUs( GameObject target ) => target.GetComponentInParent<BaseNpc>() is { } npc && npc is not Soldier and not Animal { Charges: false }
		&& npc.GetDisposition( GameObject ) == Disposition.Hostile;

	/// <summary>Whether a flag needs them: no one's or an enemy's, or one of their side's that someone is taking away.</summary>
	bool Wants( CaptureFlag flag ) => flag.IsValid() && flag.InPlay && (!CaptureFlag.AtPeace( flag.Owner, Team ) || flag.Owner == Team && flag.State is CaptureFlag.States.Neutralizing or CaptureFlag.States.Capturing);

	internal bool StillCaptures => CapturesFlags && Health > 0 && Wants( Goal ) && !Leader.IsValid() && !Patient.IsValid() && !Senses.FindBestTarget().IsValid();

	/// <summary>
	/// The nearest flag that needs them. One that enough others of their side are seeing to counts as farther away, so a squad
	/// spreads out where there are several.
	/// </summary>
	bool FindFlag()
	{
		Goal = null;
		if ( !CapturesFlags || Team == FlagSide.Neutral || Movement is null || Leader.IsValid() ) return false;
		var others = Scene.GetAllComponents<Soldier>().Where( other => other != this && other.Health > 0 && other.Goal.IsValid() && other.Team == Team ).ToArray();
		var flags = Scene.GetAllComponents<CaptureFlag>().Where( flag => Wants( flag ) && !(_avoided.TryGetValue( flag, out var end ) && !end) )
			.OrderBy( flag => flag.WorldPosition.Distance( WorldPosition ) + CrowdDistance * Math.Max( others.Count( other => other.Goal == flag ) + 1 - flag.PeopleNeeded, 0 ) );
		foreach ( var flag in flags )
		{
			if ( flag.FindSpot( Movement.ProjectPoint, [.. others.Where( other => other.Goal == flag ).Select( other => other.GoalSpot )] ) is { } spot )
			{
				(Goal, GoalSpot) = (flag, spot);
				return true;
			}
			_avoided[flag] = AvoidTime;
		}
		return false;
	}

	/// <summary>Has someone who was only passing the time go to a flag, without waiting for them to finish their walk.</summary>
	void SeekFlag()
	{
		if ( !_nextSeek || !CapturesFlags ) return;
		_nextSeek = SeekInterval;
		if ( ActiveSchedule is not (CombatPatrolSchedule or CombatIdleSchedule or IdleSchedule) || Leader.IsValid() || Senses.FindBestTarget().IsValid() ) return;
		var needed = FindFlag();
		Goal = null;
		if ( needed ) EndCurrentSchedule();
	}

	TimeSince _squeezed = 100;

	/// <summary>
	/// Puts someone who is caught between things that the nav mesh sees a way through a few steps on along it, to where they can stand
	/// and can see from here. Not again right away: there may be no way at all.
	/// </summary>
	internal bool Squeeze( Vector3 spot )
	{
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
				var floor = Scene.Trace.Box( body, at + Vector3.Up * rise, at + Vector3.Down * rise ).IgnoreGameObjectHierarchy( GameObject ).WithoutTags( "trigger", "projectile", "ragdoll" ).Run();
				if ( floor.StartedSolid || !floor.Hit || Scene.Trace.Ray( EyePosition, floor.EndPosition + Vector3.Up * 60 ).IgnoreGameObjectHierarchy( GameObject ).WithoutTags( "trigger", "projectile", "ragdoll" ).Run().Hit ) continue;
				_squeezed = 0;
				WorldPosition = floor.EndPosition;
				GetComponent<NavMeshAgent>()?.SetAgentPosition( floor.EndPosition );
				return true;
			}
		return false;
	}

	/// <summary>Lets go of a flag. One they found no way to is left alone for a while.</summary>
	internal void EndCapture( bool noWay )
	{
		if ( noWay && Goal.IsValid() ) _avoided[Goal] = AvoidTime;
		Goal = null;
	}
}

/// <summary>Runs to a spot beside a flag and holds it until the flag is their side's.</summary>
public sealed class CaptureSchedule : BaseSchedule
{
	Soldier Soldier => Npc as Soldier;
	/// <summary>They couldn't get there.</summary>
	internal bool NoWay { get; set; }

	protected override void OnStart()
	{
		NoWay = false;
		if ( Soldier is not { Goal: { } flag } soldier ) return;
		if ( !flag.Holds( soldier.GameObject ) || soldier.WorldPosition.WithZ( 0 ).Distance( soldier.GoalSpot.WithZ( 0 ) ) > 64 )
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

/// <summary>The way to a flag, which there may not be.</summary>
public sealed class RunToFlagTask : MoveToTask
{
	readonly CaptureSchedule _schedule;
	readonly Vector3 _spot;
	Vector3 _last;
	TimeSince _moved;

	public RunToFlagTask( CaptureSchedule schedule, Vector3 spot ) : base( spot, 24 ) => (_schedule, _spot) = (schedule, spot);

	protected override TaskResult OnUpdate()
	{
		var result = base.OnUpdate();
		if ( Npc.WorldPosition.Distance( _last ) > 24 ) (_last, _moved) = (Npc.WorldPosition, 0);
		// They start out for it again from there.
		if ( result == TaskResult.Failed && _moved > 0.8f && Npc is Soldier soldier && soldier.Squeeze( _spot ) ) return result;
		if ( result == TaskResult.Failed || result == TaskResult.Success && (Npc as Soldier)?.Goal is { } flag && !flag.Holds( Npc.GameObject ) ) _schedule.NoWay = true;
		return result;
	}
}

/// <summary>Stands beside a flag, looking out for whoever comes to take it back.</summary>
public sealed class HoldFlagTask : BaseTask
{
	TimeUntil _nextLook;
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
			// Mostly away from the flag, and all the way round now and then: someone may be hiding right behind them.
			var outward = (soldier.WorldPosition - soldier.Goal.WorldPosition).WithZ( 0 );
			_yaw = (outward.Length > 1 ? Rotation.LookAt( outward ).Yaw() : soldier.WorldRotation.Yaw()) + Game.Random.Float( -110, 110 );
		}
		soldier.WorldRotation = Rotation.Slerp( soldier.WorldRotation, Rotation.FromYaw( _yaw ), Math.Min( Time.Delta * 4, 1 ) );
		return TaskResult.Running;
	}
}
