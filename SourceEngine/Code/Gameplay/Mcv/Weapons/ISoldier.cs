namespace Source1.Mcv;

/// <summary>
/// A soldier as weapons and supply boxes see one. NPCs without this interface use weapons the way the shared code has every NPC use them.
/// </summary>
internal interface ISoldier
{
	Vector3 EyePosition { get; }
	GameObject MeleeTarget { get; }
	/// <summary>Plays a melee attack on the soldier's body.</summary>
	void PlaySwing();

	/// <summary>Where the grenade in the soldier's hand should land. Null while they aren't throwing one.</summary>
	Vector3? ThrowTarget { get; }
	Vector3 ComputeThrowVelocity( Vector3 from, Vector3 target );
	/// <summary>Whether nothing is close in front of the soldier in the direction of the throw.</summary>
	bool HasRoomToThrow();

	bool IsMedic { get; }
	bool LacksGrenades { get; }
	/// <summary>Gives back the grenades that the soldier has thrown. False if none are missing.</summary>
	bool RestockGrenades();
	void SayThanks();
}
