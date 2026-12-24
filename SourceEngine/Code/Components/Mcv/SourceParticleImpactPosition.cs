namespace Source1;

/// <summary>
/// Source's "Position from Parent Cache": a new particle starts at one of the points where the parent system's particles met the world.
/// While there is no such point, the particle is culled.
/// </summary>
[Title( "Source Particle Impact Position" )]
[Category( "Source 1" )]
[Icon( "water_drop" )]
public sealed class SourceParticleImpactPosition : SourceParticleInitializer
{
	/// <summary>The parent system's component that keeps the impact points.</summary>
	[Property] public SourceParticleImpactLifetime Source { get; set; }
	/// <summary>A random offset from the impact point, in inches.</summary>
	[Property] public ParticleVector3 Offset { get; set; }
	/// <summary>The component that ends the particles.</summary>
	[Property] public SourceParticleLifetimes Lifetimes { get; set; }

	internal override void Initialize( Particle particle )
	{
		if ( !Source.IsValid() || Source.RandomImpact() is not { } impact )
		{
			if ( Lifetimes.IsValid() ) Lifetimes.Cull( particle );
			return;
		}
		var position = impact + Offset.Evaluate( 0, particle.Rand( 6131 ), particle.Rand( 6132 ), particle.Rand( 6133 ) );
		particle.StartPosition = particle.Position = position;
	}
}
