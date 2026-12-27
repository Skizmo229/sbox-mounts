using System;
using Sandbox.Npcs;
using Sandbox.Npcs.Schedules;
using Sandbox.Npcs.Tasks;

namespace Source1.Mcv;

/// <summary>A soldier runs to a place beside a flag, and stays there until the flag is their side's.</summary>
public sealed class CaptureFlagSchedule : BaseSchedule
{
	Soldier Soldier => Npc as Soldier;
	/// <summary>Set by <see cref="RunToFlagTask"/> if the soldier couldn't get to the flag.</summary>
	internal bool IsFlagUnreachable { get; set; }

	protected override void OnStart()
	{
		IsFlagUnreachable = false;
		if ( Soldier is not { TargetFlag: { } flag } soldier ) return;
		var distance = soldier.WorldPosition.WithZ( 0 ).Distance( soldier.TargetFlagSpot.WithZ( 0 ) );
		if ( !flag.IsInArea( soldier.GameObject ) || distance > 64 )
			AddTask( new RunToFlagTask( this, soldier.TargetFlagSpot ) { Speed = soldier.Movement.RunSpeed } );
		AddTask( new HoldFlagTask() );
	}

	protected override void OnEnd()
	{
		Npc.Movement?.Stop();
		Soldier?.EndCapture( IsFlagUnreachable );
	}

	protected override bool ShouldCancel() => Soldier?.CanContinueCapture != true;
}

/// <summary>
/// A soldier runs to a flag. If they get stuck, they may be moved past the obstacle. If that fails too, the flag counts as unreachable.
/// </summary>
public sealed class RunToFlagTask : MoveToTask
{
	readonly CaptureFlagSchedule _schedule;
	readonly Vector3 _spot;
	/// <summary>Where the soldier last got ahead.</summary>
	Vector3 _lastProgressPosition;
	TimeSince _sinceProgress;

	public RunToFlagTask( CaptureFlagSchedule schedule, Vector3 spot ) : base( spot, 24 ) => (_schedule, _spot) = (schedule, spot);

	protected override TaskResult OnUpdate()
	{
		var result = base.OnUpdate();
		if ( Npc.WorldPosition.Distance( _lastProgressPosition ) > 24 ) (_lastProgressPosition, _sinceProgress) = (Npc.WorldPosition, 0);
		// The task fails, and the soldier then starts out for the flag again from where they were moved to.
		if ( result == TaskResult.Failed && _sinceProgress > 0.8f && Npc is Soldier soldier && soldier.TryFreeFromObstacle( _spot ) )
			return result;
		if ( result == TaskResult.Failed
			|| result == TaskResult.Success && (Npc as Soldier)?.TargetFlag is { } flag && !flag.IsInArea( Npc.GameObject ) )
			_schedule.IsFlagUnreachable = true;
		return result;
	}
}

/// <summary>A soldier stands beside a flag and looks around for anyone who comes to take it back.</summary>
public sealed class HoldFlagTask : BaseTask
{
	TimeUntil _nextLook;
	float _lookYaw;

	Soldier Soldier => Npc as Soldier;

	protected override void OnStart() => Npc.Movement?.Stop();

	protected override TaskResult OnUpdate()
	{
		var soldier = Soldier;
		if ( !soldier.TargetFlag.IsValid() || !soldier.TargetFlag.IsInArea( soldier.GameObject ) ) return TaskResult.Failed;
		if ( _nextLook )
		{
			_nextLook = Game.Random.Float( 1.5f, 3 );
			// Away from the flag, up to 110 degrees to either side, because someone may be hiding close by.
			var outward = (soldier.WorldPosition - soldier.TargetFlag.WorldPosition).WithZ( 0 );
			_lookYaw = (outward.Length > 1 ? Rotation.LookAt( outward ).Yaw() : soldier.WorldRotation.Yaw())
				+ Game.Random.Float( -110, 110 );
		}
		soldier.WorldRotation = Rotation.Slerp( soldier.WorldRotation, Rotation.FromYaw( _lookYaw ), Math.Min( Time.Delta * 4, 1 ) );
		return TaskResult.Running;
	}
}
