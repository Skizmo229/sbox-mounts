namespace Source1;

/// <summary>
/// Marks a costly particle system. Like CS:GO's branch of Source, <see cref="MountedEffects"/> only plays so many at once, and then a
/// cheaper system instead.
/// </summary>
public sealed class SourceParticleLimit : Component
{
	/// <summary>The system that this object plays.</summary>
	[Property] public string SystemName { get; set; }
	/// <summary>How many can play at once.</summary>
	[Property] public int MaxCount { get; set; }
	/// <summary>The cheaper system.</summary>
	[Property] public string Replacement { get; set; }
}
