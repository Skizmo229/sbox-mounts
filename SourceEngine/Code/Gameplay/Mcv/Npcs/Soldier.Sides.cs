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
		// To a soldier, a player in uniform is a soldier of that army.
		if ( IUniform.Of( target ) is ITeamMember { Team: { } theirs } )
			return new( theirs == Team ? Disposition.Friendly : Teams.AtPeace( theirs, Team ) ? Disposition.Neutral : Disposition.Hostile );
		if ( target.GetComponent<Soldier>() is not { TakesSides: true } other )
			return relation.Disposition != Disposition.Hostile && IsHostileToUs( target ) ? new( Disposition.Hostile ) : relation;
		if ( !Teams.AtPeace( other.Team, Team ) ) return new( Disposition.Hostile );
		return relation.Disposition == Disposition.Hostile ? new( Disposition.Neutral ) : relation;
	}

	/// <summary>
	/// Whether an NPC other than a soldier is out to get this one. An animal that was hit sees whoever did it as an enemy, but it doesn't
	/// count unless it's a kind that attacks: most only run away.
	/// </summary>
	bool IsHostileToUs( GameObject target ) => target.GetComponentInParent<BaseNpc>() is { } npc
		&& npc is not Soldier and not Animal { Charges: false }
		&& npc.GetDisposition( GameObject ) == Disposition.Hostile;
}
