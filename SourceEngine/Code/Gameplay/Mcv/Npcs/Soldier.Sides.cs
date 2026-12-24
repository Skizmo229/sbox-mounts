using Sandbox.Npcs;
using FlagSide = Source1.Mcv.Teams.FlagSide;

namespace Source1.Mcv;

// Whom a soldier fights, and whom they leave alone.
partial class Soldier
{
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
		if ( IUniform.Of( target ) is ITeamMember { Team: { } theirs } )
			return new( theirs == Team ? Disposition.Friendly : Teams.AtPeace( theirs, Team ) ? Disposition.Neutral : Disposition.Hostile );
		if ( target.GetComponent<Soldier>() is not { TakesSides: true } other )
			return relation.Disposition != Disposition.Hostile && IsAfterUs( target ) ? new( Disposition.Hostile ) : relation;
		if ( !Teams.AtPeace( other.Team, Team ) ) return new( Disposition.Hostile );
		return relation.Disposition == Disposition.Hostile ? new( Disposition.Neutral ) : relation;
	}

	/// <summary>An animal that was hit counts whoever did it as an enemy too, but most only run away.</summary>
	bool IsAfterUs( GameObject target ) => target.GetComponentInParent<BaseNpc>() is { } npc && npc is not Soldier and not Animal { Charges: false }
		&& npc.GetDisposition( GameObject ) == Disposition.Hostile;
}
