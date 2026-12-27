using System;
using Sandbox.Npcs;
using Sandbox.Npcs.Schedules;
using FlagSide = Source1.Mcv.Teams.FlagSide;

namespace Source1.Mcv;

// How soldiers capture the flags of conquest, as the game's own bots do. With no enemy in sight and nobody to look after, they run to a
// flag that isn't their side's, stand beside it until it is, and go on to the next (CaptureFlagSchedule).
partial class Soldier
{
	/// <summary>Whether the soldier takes flags that aren't their side's when there is nobody to fight or to help.</summary>
	[Property, ClientEditable] public bool CapturesFlags { get; set; } = true;

	const float FlagSearchInterval = 1;
	/// <summary>How long a flag is left alone after the soldier found no way to it.</summary>
	const float UnreachableFlagTime = 20;
	/// <summary>How much farther, in inches, a soldier goes to a flag that nobody is taking than to join others at a nearer one.</summary>
	const float CrowdedFlagPenalty = 1500;

	TimeUntil _nextFlagSearch;
	/// <summary>With the time until the soldier may try again.</summary>
	readonly Dictionary<CaptureFlag, TimeUntil> _unreachableFlags = [];

	/// <summary>What the soldier is going to or stands beside, or null.</summary>
	internal CaptureFlag TargetFlag { get; private set; }
	/// <summary>Where to stand beside it.</summary>
	internal Vector3 TargetFlagSpot { get; private set; }

	/// <summary>Whether a flag is nobody's or an enemy's, or someone is taking it away from the soldier's side.</summary>
	bool ShouldCapture( CaptureFlag flag ) => flag.IsValid() && flag.CanBeCaptured
		&& (!Teams.AreAtPeace( flag.Owner, Team )
			|| flag.Owner == Team && flag.State is CaptureFlag.States.Neutralizing or CaptureFlag.States.Capturing);

	/// <summary>Whether the flag still needs the soldier, and there is no leader, patient or enemy to see to.</summary>
	internal bool CanContinueCapture => CapturesFlags && Health > 0 && ShouldCapture( TargetFlag )
		&& !Leader.IsValid() && !Patient.IsValid() && !Senses.FindBestTarget().IsValid();

	/// <summary>
	/// Finds the nearest flag that needs the soldier. Flags that enough others of their side are taking count as farther away, so that a
	/// squad spreads out.
	/// </summary>
	bool TryChooseFlag()
	{
		TargetFlag = null;
		if ( !CapturesFlags || Team == FlagSide.Neutral || Movement is null || Leader.IsValid() ) return false;
		var others = Scene.GetAllComponents<Soldier>()
			.Where( other => other != this && other.Health > 0 && other.TargetFlag.IsValid() && other.Team == Team ).ToArray();
		var flags = Scene.GetAllComponents<CaptureFlag>()
			.Where( flag => ShouldCapture( flag ) && !(_unreachableFlags.TryGetValue( flag, out var end ) && !end) )
			.OrderBy( flag => flag.WorldPosition.Distance( WorldPosition )
				+ CrowdedFlagPenalty * Math.Max( others.Count( other => other.TargetFlag == flag ) + 1 - flag.PeopleNeeded, 0 ) );
		foreach ( var flag in flags )
		{
			var taken = others.Where( other => other.TargetFlag == flag ).Select( other => other.TargetFlagSpot );
			if ( flag.FindCaptureSpot( Movement.ProjectPoint, [.. taken] ) is { } spot )
			{
				(TargetFlag, TargetFlagSpot) = (flag, spot);
				return true;
			}
			_unreachableFlags[flag] = UnreachableFlagTime;
		}
		return false;
	}

	/// <summary>Sends a soldier who is only passing the time to a flag before their walk is over. Looks once a second.</summary>
	partial void SeekFlag()
	{
		if ( !_nextFlagSearch || !CapturesFlags ) return;
		_nextFlagSearch = FlagSearchInterval;
		if ( ActiveSchedule is not (CombatPatrolSchedule or CombatIdleSchedule or IdleSchedule)
			|| Leader.IsValid() || Senses.FindBestTarget().IsValid() ) return;
		// This only finds out whether there is a flag. SelectCapture chooses it when the soldier selects a new schedule.
		var needed = TryChooseFlag();
		TargetFlag = null;
		if ( needed ) EndCurrentSchedule();
	}

	partial void SelectCapture( ref BaseSchedule schedule )
	{
		if ( CanContinueCapture || TryChooseFlag() ) schedule = GetSchedule<CaptureFlagSchedule>();
	}

	TimeSince _sinceFreed = 100;

	/// <summary>
	/// Moves a soldier who is stuck, although the navigation mesh sees a way, a few steps along that way: to the first place where they can
	/// stand and that they can see from here. Not again for a while, because there may be no way at all.
	/// </summary>
	internal bool TryFreeFromObstacle( Vector3 spot )
	{
		// In seconds.
		const float Cooldown = 10;
		// In inches: the space between the places to try, and the first and last of them along the way.
		const float Step = 16, MinDistance = 48, MaxDistance = 192;
		// How far up and down to look for the floor.
		const float FloorSearchHeight = 18;
		if ( _sinceFreed < Cooldown ) return false;
		var body = BBox.FromHeightAndRadius( 70, 15 );
		var (position, distance) = (WorldPosition, 0f);
		foreach ( var corner in Scene.NavMesh.CalculatePath( new() { Start = position, Target = spot } ).Points )
			while ( position.Distance( corner.Position ) > Step )
			{
				position += (corner.Position - position).Normal * Step;
				distance += Step;
				if ( distance > MaxDistance ) return false;
				if ( distance < MinDistance ) continue;
				var floor = Scene.Trace.Box( body, position + Vector3.Up * FloorSearchHeight, position + Vector3.Down * FloorSearchHeight )
					.IgnoreGameObjectHierarchy( GameObject ).WithoutTags( "trigger", "projectile", "ragdoll" ).Run();
				if ( floor.StartedSolid || !floor.Hit ) continue;
				var sight = Scene.Trace.Ray( EyePosition, floor.EndPosition + Vector3.Up * 60 ).IgnoreGameObjectHierarchy( GameObject )
					.WithoutTags( "trigger", "projectile", "ragdoll" ).Run();
				if ( sight.Hit ) continue;
				_sinceFreed = 0;
				WorldPosition = floor.EndPosition;
				GetComponent<NavMeshAgent>()?.SetAgentPosition( floor.EndPosition );
				return true;
			}
		return false;
	}

	/// <summary>Lets go of the flag, and leaves it alone for a while if there was no way to it.</summary>
	internal void EndCapture( bool isUnreachable )
	{
		if ( isUnreachable && TargetFlag.IsValid() ) _unreachableFlags[TargetFlag] = UnreachableFlagTime;
		TargetFlag = null;
	}
}
