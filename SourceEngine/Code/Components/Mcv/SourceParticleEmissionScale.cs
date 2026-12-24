namespace Source1;

/// <summary>
/// Source's "emission count scale control point": the X of a control point scales how many particles an emitter makes. The code that plays
/// the system sets the scale through <see cref="Apply"/>.
/// </summary>
[Title( "Source Particle Emission Scale" )]
[Category( "Source 1" )]
[Icon( "tune" )]
public sealed class SourceParticleEmissionScale : Component
{
	/// <summary>The emitter whose rate is scaled.</summary>
	[Property] public ParticleEmitter Emitter { get; set; }
	/// <summary>Number of the control point that holds the scale.</summary>
	[Property] public int ControlPoint { get; set; }
	/// <summary>The emitter's rate at a scale of 1, in particles a second.</summary>
	[Property] public float Rate { get; set; }

	public void Apply( float scale )
	{
		if ( Emitter.IsValid() ) Emitter.Rate = Rate * System.MathF.Max( 0, scale );
	}
}
