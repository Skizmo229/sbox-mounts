namespace Source1;

/// <summary>CS:GO's branch caps how many of a costly system play at once. Past that, its cheaper replacement plays instead.</summary>
public sealed class SourceParticleLimit : Component
{
	[Property] public string System { get; set; }
	[Property] public int Count { get; set; }
	[Property] public string Replacement { get; set; }
}
