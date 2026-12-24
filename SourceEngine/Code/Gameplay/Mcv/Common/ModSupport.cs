namespace Source1.Mcv;

/// <summary>
/// Tells addons what they can expect of this mount, by a number that Mods.md, one folder up, explains. An addon looks for this type by its name first, as a
/// mount from before it has none.
/// </summary>
// It's a component because the scripts of an addon don't see other kinds of classes.
[Hide]
public sealed class ModSupport : Component
{
	/// <summary>Goes up by one with every addition to that list. Nothing on it is renamed or taken away.</summary>
	public static int Version => 1;
}
