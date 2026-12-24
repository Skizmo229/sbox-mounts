namespace Source1.Mcv;

/// <summary>
/// The parts of the gameplay that the mount offers on top of the game's maps, models and sounds. Each part has a folder of its name beside
/// this file and another one in Gameplay/Mcv. A part that is switched off here offers nothing in the spawn menu or on maps. The mount also
/// builds without a part's two folders, if the parts that build on it are deleted too: soldiers carry the weapons, the objects are for
/// soldiers, and the aircraft have the vehicles' guns.
/// </summary>
internal static class Gameplay
{
	// The switches. Turning a part off here also turns off the parts below that build on it.
	const bool HasWeapons = true, HasNpcs = true, HasObjects = true, HasVehicles = true, HasAircraft = true;

	/// <summary>Everything to carry: guns, launchers, grenades, melee weapons, mines and supplies.</summary>
	internal static bool Weapons { get; } = HasWeapons;
	/// <summary>Soldiers, zombies and animals.</summary>
	internal static bool Npcs { get; } = HasWeapons && HasNpcs;
	/// <summary>Flags, crates, and lockers with the uniforms for players.</summary>
	internal static bool Objects { get; } = HasWeapons && HasNpcs && HasObjects;
	/// <summary>Everything to drive, tow, row and man, and the guns on tripods.</summary>
	internal static bool Vehicles { get; } = HasVehicles;
	/// <summary>The models and guns of aircraft. An addon makes them fly.</summary>
	internal static bool Aircraft { get; } = HasVehicles && HasAircraft;
}
