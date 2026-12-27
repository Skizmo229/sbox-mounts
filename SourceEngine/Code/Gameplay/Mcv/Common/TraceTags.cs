namespace Source1.Mcv;

/// <summary>
/// Tags that traces leave out. A trace takes at most eight tags, and those of the engine's own bullets already use all of them, so only
/// pass these to traces of this mount.
/// </summary>
internal static class TraceTags
{
	/// <summary>What shots and lines of sight go through.</summary>
	internal static readonly string[] NonTarget = ["trigger", "projectile", "playerclip"];

	/// <summary>What nothing can stand or drive on: the above, and people.</summary>
	internal static readonly string[] NonGround = ["player", "npc", "trigger", "projectile", "playerclip"];
}
