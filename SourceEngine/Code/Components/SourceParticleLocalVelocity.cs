namespace Source1;

/// <summary>
/// <see cref="SourceParticleInitialVelocity"/>'s random velocity along this component's axes as a step among the others, for steps after
/// it that read the particle's flight.
/// </summary>
[Title( "Source Particle Local Velocity" )]
[Category( "Source 1" )]
[Icon( "call_made" )]
public sealed class SourceParticleLocalVelocity : SourceParticleInitializer
{
	[Property] public ParticleVector3 Velocity { get; set; }

	internal override void Initialize( Particle particle )
	{
		var velocity = Velocity.Evaluate( 0, particle.Rand( 4721 ), particle.Rand( 4722 ), particle.Rand( 4723 ) );
		particle.Velocity += WorldRotation * velocity;
	}
}
