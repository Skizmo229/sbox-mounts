using System;
using Sandbox.Npcs.Schedules;
using FlagSide = Source1.Mcv.Teams.FlagSide;

namespace Source1.Mcv;

// What the other parts of the mount see of a soldier, through the interfaces in Common/Links.cs, and what a soldier does with the flags
// if the objects are part of the mount.
partial class Soldier : IFighter, ITeamMember, IRidesAlong, IBlindInSmoke
{
	GameObject IFighter.Foe => Foe;
	void IFighter.Swing() => Animation.Trigger( SwingTrigger );
	Vector3? IFighter.ThrowTarget => ThrowTarget;
	Vector3 IFighter.Toss( Vector3 from, Vector3 spot ) => Toss( from, spot );
	bool IFighter.HasRoomToThrow() => HasRoomToThrow();
	bool IFighter.IsMedic => Role == "medic";
	bool IFighter.LacksGrenades => LacksGrenades;
	bool IFighter.Restock() => Restock();
	void IFighter.Thank() => Thank();

	FlagSide? ITeamMember.Team => Team is not FlagSide.Neutral and var team ? team : null;

	/// <summary>
	/// Sends a soldier with nothing better to do to a flag. Soldier.Flags.cs has the body. Without the objects this does nothing.
	/// </summary>
	partial void SeekFlag();
	/// <summary>Chooses a schedule for a flag that needs the soldier, if there is one. Soldier.Flags.cs has the body.</summary>
	partial void SelectCapture( ref BaseSchedule schedule );
}
