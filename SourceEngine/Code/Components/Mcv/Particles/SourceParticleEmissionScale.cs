namespace Source1;

/// <summary>Source's "emission count scale control point": the X of a control point scales an emitter's rate.</summary>
[Title( "Source Particle Emission Scale" )]
[Category( "Source 1" )]
[Icon( "tune" )]
public sealed class SourceParticleEmissionScale : Component
{
	/// <summary>The emitter to scale.</summary>
	[Property] public ParticleEmitter Emitter { get; set; }
	/// <summary>The control point that holds the scale. Whatever plays the system hands it on to <see cref="SetScale"/>.</summary>
	[Property] public int ControlPoint { get; set; }
	/// <summary>Particles per second at a scale of 1.</summary>
	[Property] public float Rate { get; set; }

	public void SetScale( float scale )
	{
		if ( Emitter.IsValid() ) Emitter.Rate = Rate * System.MathF.Max( 0, scale );
	}
}
