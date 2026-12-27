namespace Source1;

/// <summary>
/// Draws additive sprites as translucent ones, so that the engine sorts them among smoke. Each sprite gets a tiny opacity and is brightened
/// by the same factor, so it adds the same light and hides almost nothing. Fades are in the brightness too: opacity has only 255 steps.
/// </summary>
[Category( "Source 1" )]
public sealed class SourceParticleSortedGlow : ParticleController
{
	/// <summary>Two of 255 steps, and a bit more so that it never rounds down to one.</summary>
	const float SpriteOpacity = 2.01f / 255;

	protected override void OnAfterStep( float delta )
	{
		foreach ( var p in ParticleEffect.Particles )
		{
			// The particle's own alpha has to stay as it is, because a fade only writes it while the fade runs
			var alpha = (p.Alpha * p.Color.a).Clamp( 0, 1 );
			if ( alpha > 0 ) p.Color = (p.Color * (alpha / SpriteOpacity)).WithAlpha( SpriteOpacity / p.Alpha );
		}
	}
}
