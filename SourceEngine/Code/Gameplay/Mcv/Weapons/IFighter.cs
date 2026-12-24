namespace Source1.Mcv;

/// <summary>
/// A soldier, as the weapons in their hands and the supply boxes that help them see one. An NPC that isn't an IFighter uses weapons
/// the way the shared code has every NPC use them.
/// </summary>
internal interface IFighter
{
	Vector3 EyePosition { get; }
	/// <summary>The enemy the soldier strikes at with a blade.</summary>
	GameObject Foe { get; }
	/// <summary>Plays the soldier's body animation for swinging a blade.</summary>
	void Swing();

	/// <summary>The spot a grenade in the soldier's hand is meant to land on, or null while they aren't throwing one.</summary>
	Vector3? ThrowTarget { get; }
	/// <summary>The velocity that takes a grenade from <paramref name="from"/> to <paramref name="spot"/>.</summary>
	Vector3 Toss( Vector3 from, Vector3 spot );
	/// <summary>Whether nothing and nobody is close in front of the soldier, in the grenade's way.</summary>
	bool HasRoomToThrow();

	bool IsMedic { get; }
	bool LacksGrenades { get; }
	/// <summary>Gives the soldier back the grenades they threw. False if they need none.</summary>
	bool Restock();
	/// <summary>Has the soldier thank whoever helped them.</summary>
	void Thank();
}
