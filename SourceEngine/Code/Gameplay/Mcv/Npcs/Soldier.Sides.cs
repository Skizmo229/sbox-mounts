using Sandbox.Npcs;
using FlagSide = Source1.Mcv.Teams.FlagSide;

namespace Source1.Mcv;

// Whom a soldier fights, and whom they leave alone.
partial class Soldier
{
	/// <summary>
	/// The side that the soldier fights for: their army's. A soldier who was made friendly or hostile against their army's nature has gone
	/// over to the US or the Viet Cong.
	/// </summary>
	internal FlagSide Team
	{
		get
		{
			if ( Army is not { } army ) return FlagSide.Neutral;
			if ( Friendly == army.Friendly ) return army.Flag;
			return Friendly ? FlagSide.US : FlagSide.VC;
		}
	}

	/// <summary>
	/// Whether the soldier fights for a side. One without an army, or whose faction is neither Ally nor Enemy, goes by the faction alone.
	/// </summary>
	bool TakesSides => Army is not null && Faction is Factions.Ally or Factions.Enemy;

	/// <summary>
	/// Soldiers fight those of the other sides, unless the two sides are at peace, and leave their own side alone. The factions alone would
	/// have the Germans get along with the Viet Cong. A relationship with a priority, which comes from what someone did to the soldier,
	/// goes before the sides. Soldiers fight anyone else who is hostile to them on sight. The faction alone would wait for the first hit:
	/// that of the Viet Cong ignores monsters.
	/// </summary>
	public override Relationship GetRelationship( GameObject target )
	{
		var relation = base.GetRelationship( target );
		if ( relation.Priority > 0 || !TakesSides || !target.IsValid() || target == GameObject ) return relation;
		if ( target.GetComponent<PlayerController>() is { } player ) return RegardOf( player, relation );
		if ( target.GetComponent<Soldier>() is not { TakesSides: true } other )
			return relation.Disposition != Disposition.Hostile && IsHostileToUs( target ) ? new( Disposition.Hostile ) : relation;
		if ( !Teams.AtPeace( other.Team, Team ) ) return new( Disposition.Hostile );
		return relation.Disposition == Disposition.Hostile ? new( Disposition.Neutral ) : relation;
	}

	/// <summary>
	/// How the soldier regards a player. One with a uniform or a loadout is a soldier of that army to them. Soldiers leave any other
	/// player alone, except that they look after the one they follow, and that a soldier whom someone made friendly or hostile against
	/// their army's nature stays that way to all players.
	/// </summary>
	/// <param name="byFaction">What the soldier's faction makes of players.</param>
	Relationship RegardOf( PlayerController player, Relationship byFaction )
	{
		var side = Teams.OfPlayer( player );
		if ( side == FlagSide.Neutral )
		{
			if ( Leader == player.GameObject ) return new( Disposition.Friendly );
			return Friendly == Army.Friendly ? new( Disposition.Neutral ) : byFaction;
		}
		if ( side == Team ) return new( Disposition.Friendly );
		return new( Teams.AtPeace( side, Team ) ? Disposition.Neutral : Disposition.Hostile );
	}

	/// <summary>
	/// Whether an NPC other than a soldier is out to get this one. An animal that was hit sees whoever did it as an enemy, but it doesn't
	/// count unless it's a kind that attacks: most only run away.
	/// </summary>
	bool IsHostileToUs( GameObject target ) => target.GetComponentInParent<BaseNpc>() is { } npc
		&& npc is not Soldier and not Animal { Charges: false }
		&& npc.GetDisposition( GameObject ) == Disposition.Hostile;
}
