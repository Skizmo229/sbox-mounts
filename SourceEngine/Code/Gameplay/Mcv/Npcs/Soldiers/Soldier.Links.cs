using System;
using Sandbox.Npcs.Schedules;
using FlagSide = Source1.Mcv.Teams.FlagSide;

namespace Source1.Mcv;

// What the other parts of the mount see of a soldier, through the interfaces in Common/PartInterfaces.cs and Weapons/ISoldier.cs, and the
// methods that the Objects part fills in.
partial class Soldier : ISoldier, ITeamMember, IVehicleFollower, IBlindInSmoke
{
	GameObject ISoldier.MeleeTarget => MeleeTarget;
	void ISoldier.PlaySwing() => Animation.Trigger( SwingTrigger );
	Vector3? ISoldier.ThrowTarget => ThrowTarget;
	Vector3 ISoldier.ComputeThrowVelocity( Vector3 from, Vector3 spot ) => ComputeThrowVelocity( from, spot );
	bool ISoldier.HasRoomToThrow() => HasRoomToThrow();
	bool ISoldier.IsMedic => Role == "medic";
	bool ISoldier.LacksGrenades => LacksGrenades;
	bool ISoldier.RestockGrenades() => RestockGrenades();
	void ISoldier.SayThanks() => SayThanks();

	FlagSide? ITeamMember.Team => Team is not FlagSide.Neutral and var team ? team : null;

	// Implemented in Soldier.Flags.cs. Without the Objects part they do nothing.

	/// <summary>Sends a soldier with nothing better to do to a flag.</summary>
	partial void SeekFlag();
	/// <summary>Sets a schedule for a flag that needs the soldier, if there is one.</summary>
	partial void SelectCapture( ref BaseSchedule schedule );
}
