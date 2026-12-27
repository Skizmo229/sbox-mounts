namespace Source1.Mcv;

/// <summary>
/// The parts of the gameplay that the mount offers on top of the game's maps, models and sounds. Each has a folder of its name here and in
/// Gameplay/Mcv. A part that is off adds nothing to the spawn menu or to maps. The mount also builds without a part's two folders, if those
/// of the parts that build on it are gone too: soldiers carry the weapons, the objects are for soldiers, and aircraft have vehicles' guns.
/// </summary>
internal static class Gameplay
{
	// The switches. Turning a part off here also turns off the parts below that build on it.
	const bool HasWeapons = true;
	const bool HasNpcs = true;
	const bool HasObjects = true;
	const bool HasVehicles = true;
	const bool HasAircraft = true;

	/// <summary>Everything to carry: guns, launchers, grenades, melee weapons, mines and supplies.</summary>
	internal static bool Weapons { get; } = HasWeapons;
	/// <summary>Soldiers, zombies and animals.</summary>
	internal static bool Npcs { get; } = HasWeapons && HasNpcs;
	/// <summary>Flags, crates, and lockers with uniforms for players.</summary>
	internal static bool Objects { get; } = HasWeapons && HasNpcs && HasObjects;
	/// <summary>Everything to drive, tow, row and man, and the guns on tripods.</summary>
	internal static bool Vehicles { get; } = HasVehicles;
	/// <summary>The models and guns of aircraft. An addon makes them fly.</summary>
	internal static bool Aircraft { get; } = HasVehicles && HasAircraft;
}
