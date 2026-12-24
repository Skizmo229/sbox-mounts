namespace Source1;

/// <summary>Source's "Movement Max Velocity": keeps every particle of the effect at or below a top speed.</summary>
[Title( "Source Particle Max Velocity" )]
[Category( "Source 1" )]
public sealed class SourceParticleMaxVelocity : ParticleController
{
	/// <summary>The top speed, in inches a second.</summary>
	[Property] public float Maximum { get; set; }

	protected override void OnParticleStep( Particle particle, float life )
	{
		var speed = particle.Velocity.Length;
		if ( speed > Maximum && speed > 0 ) particle.Velocity *= Maximum / speed;
	}
}
