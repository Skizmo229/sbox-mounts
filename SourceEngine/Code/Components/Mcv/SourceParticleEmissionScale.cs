namespace Source1;

/// <summary>
/// Source's "emission count scale control point": an emitter's rate is scaled by the x of a control point, which the code that plays the
/// system sets through <see cref="Apply"/>.
/// </summary>
[Title( "Source Particle Emission Scale" )]
[Category( "Source 1" )]
[Icon( "tune" )]
public sealed class SourceParticleEmissionScale : Component
{
	[Property] public ParticleEmitter Emitter { get; set; }
	[Property] public int ControlPoint { get; set; }
	/// <summary>The rate at a scale of 1.</summary>
	[Property] public float Rate { get; set; }

	public void Apply( float scale )
	{
		if ( Emitter.IsValid() ) Emitter.Rate = Rate * System.MathF.Max( 0, scale );
	}
}
