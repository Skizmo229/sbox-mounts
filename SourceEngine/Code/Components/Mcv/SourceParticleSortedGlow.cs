namespace Source1;

/// <summary>
/// Draws glowing (additive) sprites as translucent ones, so that the engine sorts them among smoke. Each sprite gets a tiny opacity and is
/// made brighter by as much, so it adds the same light and hides next to nothing of what is behind it. A sprite's fading goes into its
/// brightness too, because opacity only has 255 steps while brightness has no such limit.
/// </summary>
[Category( "Source 1" )]
public sealed class SourceParticleSortedGlow : ParticleController
{
	/// <summary>The opacity of every sprite: two of the 255 steps, and a little more so that it never rounds down to one step.</summary>
	const float Opacity = 2.01f / 255;

	protected override void OnAfterStep( float delta )
	{
		foreach ( var p in ParticleEffect.Particles )
		{
			// The color's alpha makes up for the particle's own alpha, which has to stay as it is: a fade only sets it while the fade runs.
			var alpha = (p.Alpha * p.Color.a).Clamp( 0, 1 );
			if ( alpha > 0 ) p.Color = (p.Color * (alpha / Opacity)).WithAlpha( Opacity / p.Alpha );
		}
	}
}
