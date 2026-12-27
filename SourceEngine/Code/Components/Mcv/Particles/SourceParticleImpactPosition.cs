namespace Source1;

/// <summary>Source's "Position from Parent Cache": starts a particle where one of the parent's met the world, or culls it.</summary>
[Title( "Source Particle Impact Position" )]
[Category( "Source 1" )]
[Icon( "water_drop" )]
public sealed class SourceParticleImpactPosition : SourceParticleInitializer
{
	/// <summary>Has the parent system's impacts.</summary>
	[Property] public SourceParticleImpactLifetime Source { get; set; }
	/// <summary>Random offset from the impact, in inches.</summary>
	[Property] public ParticleVector3 Offset { get; set; }
	/// <summary>Ends the particles.</summary>
	[Property] public SourceParticleLifetimes Lifetimes { get; set; }

	internal override void Initialize( Particle particle )
	{
		if ( !Source.IsValid() || Source.PickImpact() is not { } impact )
		{
			if ( Lifetimes.IsValid() ) Lifetimes.Cull( particle );
			return;
		}
		var position = impact + Offset.Evaluate( 0, particle.Rand( 6131 ), particle.Rand( 6132 ), particle.Rand( 6133 ) );
		particle.StartPosition = particle.Position = position;
	}
}
