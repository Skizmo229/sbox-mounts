namespace Source1;

/// <summary>Source's "Movement Max Velocity": limits the speed of the effect's particles.</summary>
[Title( "Source Particle Max Velocity" )]
[Category( "Source 1" )]
public sealed class SourceParticleMaxVelocity : ParticleController
{
	/// <summary>In inches per second.</summary>
	[Property] public float MaxSpeed { get; set; }

	protected override void OnParticleStep( Particle particle, float life )
	{
		var speed = particle.Velocity.Length;
		if ( speed > MaxSpeed && speed > 0 ) particle.Velocity *= MaxSpeed / speed;
	}
}
