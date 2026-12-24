namespace Source1;

/// <summary>Source's "Position from Parent Cache": a new particle starts at one of the impact points its parent's particles found.</summary>
[Title( "Source Particle Impact Position" )]
[Category( "Source 1" )]
[Icon( "water_drop" )]
public sealed class SourceParticleImpactPosition : SourceParticleInitializer
{
	[Property] public SourceParticleImpactLifetime Source { get; set; }
	[Property] public ParticleVector3 Offset { get; set; }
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
