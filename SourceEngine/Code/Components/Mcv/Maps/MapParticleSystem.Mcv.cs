namespace Source1;

// The map's light on an effect, for games with the switch LightsMapParticles.
partial class MapParticleSystem
{
	/// <summary>Whether <see cref="Light"/> is known. It isn't inside a wall.</summary>
	[Property] public bool IsLit { get; set; }
	/// <summary>The map's light at this place, up to 1 and not converted for the screen.</summary>
	[Property] public Color Light { get; set; } = Color.White;

	void TintByMapLight( GameObject effect )
	{
		if ( !IsLit || !effect.IsValid() ) return;
		foreach ( var tint in effect.GetComponentsInChildren<SourceParticleWorldTint>( true ) ) tint.Apply( Light );
	}
}
