namespace Source1.Mcv;

/// <summary>
/// The parts of the game's gameplay that the mount offers on top of its maps, models and sounds. Each has a folder of its name beside this file and another in
/// Gameplay/Mcv. One that is false here offers nothing in the spawn menu or on maps, and one whose two folders are deleted isn't missed either, as long as
/// whatever builds on it goes with it: soldiers carry the weapons, the objects are for soldiers, and the aircraft have the vehicles' guns.
/// </summary>
internal static class Gameplay
{
	const bool HasWeapons = true, HasNpcs = true, HasObjects = true, HasVehicles = true, HasAircraft = true;

	internal static bool Weapons { get; } = HasWeapons;
	/// <summary>Soldiers, zombies and animals.</summary>
	internal static bool Npcs { get; } = HasWeapons && HasNpcs;
	/// <summary>Flags, crates, and lockers with the uniforms for players.</summary>
	internal static bool Objects { get; } = HasWeapons && HasNpcs && HasObjects;
	/// <summary>Everything to drive, tow, row and man, the guns on tripods too.</summary>
	internal static bool Vehicles { get; } = HasVehicles;
	/// <summary>The models and guns of aircraft. What makes them fly is an addon's.</summary>
	internal static bool Aircraft { get; } = HasVehicles && HasAircraft;
}
