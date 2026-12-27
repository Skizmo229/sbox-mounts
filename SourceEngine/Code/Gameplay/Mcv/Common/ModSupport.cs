namespace Source1.Mcv;

/// <summary>
/// Tells addons what this mount offers them. Mods.md, one folder up, lists what each version brought. Older mounts don't have this type, so
/// an addon should look for it by name first. It is a component because the scripts of an addon see no other classes.
/// </summary>
[Hide]
public sealed class ModSupport : Component
{
	/// <summary>Goes up by one with every addition to the list in Mods.md. Nothing on that list is ever renamed or taken away.</summary>
	public static int Version => 1;
}
