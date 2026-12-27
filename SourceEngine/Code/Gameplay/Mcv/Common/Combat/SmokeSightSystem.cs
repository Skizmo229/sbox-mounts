using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>
/// Makes soldiers and zombies forget whom they have just seen through smoke (<see cref="SmokeScreen"/>). The engine looks around for all
/// NPCs at the start of a frame, and a game can't add to what blocks their sight. The NPCs decide what to do later in the frame, so this
/// runs in between. They still hear people behind smoke.
/// </summary>
public sealed class SmokeSightSystem : GameObjectSystem<SmokeSightSystem>
{
	public SmokeSightSystem( Scene scene ) : base( scene ) =>
		Listen( Stage.StartUpdate, 1, ForgetHiddenTargets, "Hide people behind smoke from MCV soldiers and zombies" );

	void ForgetHiddenTargets()
	{
		if ( !Networking.IsHost || !Scene.GetAllComponents<SmokeScreen>().Any() ) return;
		foreach ( var npc in Scene.GetAllComponents<IBlindInSmoke>().OfType<BaseNpc>() )
		{
			if ( !npc.Senses.IsValid() ) continue;
			RemoveHidden( npc, npc.Senses.VisibleHostiles );
			RemoveHidden( npc, npc.Senses.VisibleThreats );
		}
	}

	/// <summary>Takes the people behind smoke out of a list of whom an NPC sees.</summary>
	void RemoveHidden( BaseNpc npc, IReadOnlyList<GameObject> seen )
	{
		if ( seen.Count > 0 && seen is List<GameObject> list )
			list.RemoveAll( person => person.IsValid()
				&& SmokeScreen.BlocksSight( Scene, npc.EyePosition, CombatNpc.Body( person ).Center ) );
	}
}
