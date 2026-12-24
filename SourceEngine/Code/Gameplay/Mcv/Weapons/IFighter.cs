namespace Source1.Mcv;

/// <summary>A soldier, as the weapons in their hands and the boxes that help them know one. Whoever isn't one fights as any other NPC does.</summary>
internal interface IFighter
{
	Vector3 EyePosition { get; }
	/// <summary>Who they are going for with a blade.</summary>
	GameObject Foe { get; }
	/// <summary>Shows them swing one.</summary>
	void Swing();

	/// <summary>Where a grenade in hand is meant to land, and the throw that takes it there.</summary>
	Vector3? ThrowTarget { get; }
	Vector3 Toss( Vector3 from, Vector3 spot );
	bool HasRoomToThrow();

	bool IsMedic { get; }
	bool LacksGrenades { get; }
	/// <summary>Gives back the grenades they threw. False if they need none.</summary>
	bool Restock();
	/// <summary>Has them thank whoever helped them.</summary>
	void Thank();
}
