namespace Source1;

/// <summary>
/// Gives a particle a random velocity along this component's axes, like <see cref="SourceParticleInitialVelocity"/>, but as an initializer,
/// so that the ones after it can read the velocity.
/// </summary>
[Title( "Source Particle Local Velocity" )]
[Category( "Source 1" )]
[Icon( "call_made" )]
public sealed class SourceParticleLocalVelocity : SourceParticleInitializer
{
	/// <summary>Range on each axis, in inches per second.</summary>
	[Property] public ParticleVector3 Velocity { get; set; }

	internal override void Initialize( Particle particle )
	{
		var velocity = Velocity.Evaluate( 0, particle.Rand( 4721 ), particle.Rand( 4722 ), particle.Rand( 4723 ) );
		particle.Velocity += WorldRotation * velocity;
	}
}
