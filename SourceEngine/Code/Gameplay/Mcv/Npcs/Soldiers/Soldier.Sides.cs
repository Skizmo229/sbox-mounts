using Sandbox.Npcs;
using FlagSide = Source1.Mcv.Teams.FlagSide;

namespace Source1.Mcv;

// Whom a soldier fights.
partial class Soldier
{
	/// <summary>
	/// The army's side. A soldier whose <see cref="CombatNpc.Friendly"/> was changed from the army's default has gone over to the US or the
	/// Viet Cong.
	/// </summary>
	internal FlagSide Team
	{
		get
		{
			if ( Army is not { } army ) return FlagSide.Neutral;
			if ( Friendly == army.Friendly ) return army.Team;
			return Friendly ? FlagSide.US : FlagSide.VC;
		}
	}

	/// <summary>If false, the soldier goes by their faction alone, as any other NPC.</summary>
	bool FightsForTeam => Army is not null && Faction is Factions.Ally or Factions.Enemy;

	/// <summary>
	/// Soldiers fight those of other sides, unless the sides are at peace, and any other NPC who is hostile to them. Factions alone would
	/// have the Germans get along with the Viet Cong, and the Viet Cong ignore monsters until they are hit.
	/// </summary>
	public override Relationship GetRelationship( GameObject target )
	{
		var relation = base.GetRelationship( target );
		// A priority comes from what the target did to the soldier, and goes before the sides.
		if ( relation.Priority > 0 || !FightsForTeam || !target.IsValid() || target == GameObject ) return relation;
		if ( target.GetComponent<PlayerController>() is { } player ) return GetPlayerRelationship( player, relation );
		if ( target.GetComponent<Soldier>() is not { FightsForTeam: true } other )
			return relation.Disposition != Disposition.Hostile && IsHostileNpc( target ) ? new( Disposition.Hostile ) : relation;
		if ( !Teams.AreAtPeace( other.Team, Team ) ) return new( Disposition.Hostile );
		return relation.Disposition == Disposition.Hostile ? new( Disposition.Neutral ) : relation;
	}

	/// <summary>
	/// A player with a uniform or a loadout counts as a soldier of that army. Soldiers leave other players alone, but befriend the one that
	/// they follow. If <see cref="CombatNpc.Friendly"/> was changed, the faction decides about those players.
	/// </summary>
	Relationship GetPlayerRelationship( PlayerController player, Relationship factionRelationship )
	{
		var side = Teams.GetPlayerTeam( player );
		if ( side == FlagSide.Neutral )
		{
			if ( Leader == player.GameObject ) return new( Disposition.Friendly );
			return Friendly == Army.Friendly ? new( Disposition.Neutral ) : factionRelationship;
		}
		if ( side == Team ) return new( Disposition.Friendly );
		return new( Teams.AreAtPeace( side, Team ) ? Disposition.Neutral : Disposition.Hostile );
	}

	/// <summary>
	/// Whether an NPC other than a soldier is hostile to this one. Animals become hostile when they are hit, but most only run away.
	/// </summary>
	bool IsHostileNpc( GameObject target ) => target.GetComponentInParent<BaseNpc>() is { } npc
		&& npc is not Soldier and not Animal { ChargesAttackers: false }
		&& npc.GetDisposition( GameObject ) == Disposition.Hostile;
}
