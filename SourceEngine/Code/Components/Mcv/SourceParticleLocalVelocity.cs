namespace Source1;

/// <summary>
/// Gives a new particle a random velocity along this component's axes, as <see cref="SourceParticleInitialVelocity"/> does. It is a step of
/// <see cref="SourceParticleInitialization"/>, so that the steps after it can read which way the particle flies.
/// </summary>
[Title( "Source Particle Local Velocity" )]
[Category( "Source 1" )]
[Icon( "call_made" )]
public sealed class SourceParticleLocalVelocity : SourceParticleInitializer
{
	/// <summary>The range of the velocity along this component's axes, in inches a second.</summary>
	[Property] public ParticleVector3 Velocity { get; set; }

	internal override void Initialize( Particle particle )
	{
		var velocity = Velocity.Evaluate( 0, particle.Rand( 4721 ), particle.Rand( 4722 ), particle.Rand( 4723 ) );
		particle.Velocity += WorldRotation * velocity;
	}
}
