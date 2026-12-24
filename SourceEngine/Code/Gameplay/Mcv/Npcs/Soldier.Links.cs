using System;
using Sandbox.Npcs.Schedules;
using FlagSide = Source1.Mcv.Teams.FlagSide;

namespace Source1.Mcv;

// What the other parts of the game's gameplay know of a soldier, and what a soldier does with them when they're there.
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

	/// <summary>Has someone who was only passing the time go to a flag.</summary>
	partial void SeekFlag();
	/// <summary>What to do about a flag that needs them, if there is one.</summary>
	partial void SelectCapture( ref BaseSchedule schedule );
}
