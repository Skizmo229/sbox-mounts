namespace Source1;

/// <summary>
/// Draws sprites that add their light as translucent ones, so that the engine sorts them among smoke. Barely opaque and as much brighter,
/// such a sprite adds the same light and takes next to nothing from what is behind it. The brightness isn't limited, unlike the opacity,
/// which has 255 steps: the fading goes to the brightness too.
/// </summary>
[Category( "Source 1" )]
public sealed class SourceParticleSortedGlow : ParticleController
{
	// Two steps, and a little so that it never rounds down to one.
	const float Opacity = 2.01f / 255;

	protected override void OnAfterStep( float delta )
	{
		foreach ( var p in ParticleEffect.Particles )
		{
			// The particle's own alpha stays as it is, as fades leave it alone between the times they work at.
			var alpha = (p.Alpha * p.Color.a).Clamp( 0, 1 );
			if ( alpha > 0 ) p.Color = (p.Color * (alpha / Opacity)).WithAlpha( Opacity / p.Alpha );
		}
	}
}
