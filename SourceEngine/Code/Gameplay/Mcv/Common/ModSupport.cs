namespace Source1.Mcv;

/// <summary>
/// Tells addons what they can expect of this mount. Mods.md, one folder up, lists what each version brought. An addon should first look for
/// this type by its name, because older versions of the mount don't have it.
/// </summary>
// This class is a component because the scripts of an addon don't see any other kind of class.
[Hide]
public sealed class ModSupport : Component
{
	/// <summary>Goes up by one with every addition to the list in Mods.md. Nothing on that list is ever renamed or taken away.</summary>
	public static int Version => 1;
}
