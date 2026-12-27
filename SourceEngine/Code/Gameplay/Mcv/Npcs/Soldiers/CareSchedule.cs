using Sandbox.Npcs.Schedules;
using Sandbox.Npcs.Tasks;

namespace Source1.Mcv;

/// <summary>A soldier walks up to <see cref="Soldier.Patient"/>, faces them and throws them a supply box.</summary>
public sealed class CareSchedule : BaseSchedule
{
	public override int Priority => SchedulePriorities.Alert;
	Soldier Soldier => Npc as Soldier;

	protected override void OnStart()
	{
		if ( Soldier is not { Patient: { } patient } soldier ) return;
		if ( patient != soldier.GameObject )
		{
			if ( soldier.WorldPosition.Distance( patient.WorldPosition ) > Soldier.BoxThrowRange || !soldier.HasLineOfSight( patient ) )
				AddTask( new MoveToTask( patient, Soldier.BoxThrowRange * 0.8f ) { FaceTarget = patient } );
			AddTask( new LookAtTask( patient ) );
		}
		AddTask( new ThrowBoxTask() );
	}

	protected override void OnEnd()
	{
		Npc.Animation.ClearLookTarget();
		Npc.Movement?.Stop();
		Soldier?.EndCare();
	}

	protected override bool ShouldCancel() => Soldier?.CanContinueCare != true;
}

/// <summary>A soldier takes out the supply box, throws it, and waits until the arm is back.</summary>
public sealed class ThrowBoxTask : BaseTask
{
	const float DrawDuration = 0.6f;
	const float ThrowDuration = 0.8f;
	TimeSince _sinceStart;
	bool _hasThrown;
	Soldier Soldier => Npc as Soldier;

	protected override void OnStart()
	{
		_sinceStart = 0;
		Npc.Movement?.Stop();
		Soldier.SwitchToBox();
	}

	protected override TaskResult OnUpdate()
	{
		var soldier = Soldier;
		if ( soldier.Patient != soldier.GameObject && soldier.Patient.IsValid() )
		{
			var toPatient = (soldier.Patient.WorldPosition - soldier.WorldPosition).WithZ( 0 );
			soldier.WorldRotation = Rotation.Lerp( soldier.WorldRotation, Rotation.LookAt( toPatient ), Time.Delta * 8 );
		}
		if ( !_hasThrown && _sinceStart > DrawDuration )
		{
			// The patient may have walked away or out of sight.
			var isInReach = soldier.HasLineOfSight( soldier.Patient )
				&& soldier.WorldPosition.Distance( soldier.Patient.WorldPosition ) <= Soldier.BoxThrowRange * 1.5f;
			if ( !isInReach ) return TaskResult.Failed;
			_hasThrown = true;
			soldier.ThrowBox();
		}
		return _sinceStart > DrawDuration + ThrowDuration ? TaskResult.Success : TaskResult.Running;
	}
}
