namespace Source1;

/// <summary>Source's "Movement Max Velocity": no particle moves faster than this.</summary>
[Title( "Source Particle Max Velocity" )]
[Category( "Source 1" )]
public sealed class SourceParticleMaxVelocity : ParticleController
{
	[Property] public float Maximum { get; set; }

	protected override void OnParticleStep( Particle particle, float life )
	{
		var speed = particle.Velocity.Length;
		if ( speed > Maximum && speed > 0 ) particle.Velocity *= Maximum / speed;
	}
}
