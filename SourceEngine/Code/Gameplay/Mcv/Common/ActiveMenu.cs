namespace Source1.Mcv;

/// <summary>
/// The menu of a locker or crate (StationMenu, Objects) on the player's screen. While it is open, EquipmentStation (Objects) and WeaponCard
/// (Weapons) hide what they draw.
/// </summary>
internal static class ActiveMenu
{
	/// <summary>The menu that was opened last.</summary>
	internal static Component Current { get; set; }
	internal static bool IsOpen => Current.IsValid();
}
