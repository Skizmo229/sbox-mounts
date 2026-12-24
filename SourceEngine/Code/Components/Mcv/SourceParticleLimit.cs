namespace Source1;

/// <summary>
/// Marks a costly particle system of which CS:GO's branch of Source plays only so many at once. While that many are playing,
/// <see cref="MountedEffects"/> plays a cheaper system instead.
/// </summary>
public sealed class SourceParticleLimit : Component
{
	/// <summary>Name of the particle system that this object plays.</summary>
	[Property] public string System { get; set; }
	/// <summary>How many of the system can play at once.</summary>
	[Property] public int Count { get; set; }
	/// <summary>Name of the cheaper particle system.</summary>
	[Property] public string Replacement { get; set; }
}
