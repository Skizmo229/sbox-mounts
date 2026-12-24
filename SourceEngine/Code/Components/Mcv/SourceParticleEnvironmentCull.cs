namespace Source1;

/// <summary>
/// Source's "Cull relative to Ray Trace Environment": tests each new particle with a ray against the map's precipitation volumes or their
/// blockers. This removes rain that would start beside the volumes or under a blocker, or ends a raindrop where it would fall into a
/// blocker.
/// </summary>
[Title( "Source Particle Environment Cull" )]
[Category( "Source 1" )]
[Icon( "filter_alt" )]
public sealed class SourceParticleEnvironmentCull : SourceParticleInitializer
{
	/// <summary>Tests against the func_precipitation_blocker boxes instead of the precipitation volumes.</summary>
	[Property] public bool Blockers { get; set; }
	/// <summary>Direction of the ray from the particle's start.</summary>
	[Property] public Vector3 Direction { get; set; } = Vector3.Up;
	/// <summary>
	/// Culls only when the face that the ray meets points this way. At zero, any face counts. Unused with <see cref="CullOnMiss"/>.
	/// </summary>
	[Property] public Vector3 Normal { get; set; }
	/// <summary>Sends the ray the way the particle flies instead of along <see cref="Direction"/>.</summary>
	[Property] public bool UseVelocity { get; set; }
	/// <summary>Culls the particle when the ray meets nothing, instead of when it meets something.</summary>
	[Property] public bool CullOnMiss { get; set; }
	/// <summary>Ends the particle when its flight meets the face, instead of culling it at the start.</summary>
	[Property] public bool AdjustLifespan { get; set; }
	/// <summary>The component that ends the particles.</summary>
	[Property] public SourceParticleLifetimes Lifetimes { get; set; }

	/// <summary>Length of the ray in inches, unless it only goes as far as the particle flies.</summary>
	const float Length = 16384;

	internal override void Initialize( Particle particle )
	{
		var direction = UseVelocity ? particle.Velocity : Direction;
		var speed = direction.Length;
		if ( speed <= 0 ) return;
		direction /= speed;
		var length = AdjustLifespan && UseVelocity ? speed * (particle.DeathTime - particle.BornTime) : Length;
		if ( !Lifetimes.IsValid() ) return;
		if ( PrecipitationVolumes.Hit( Scene, Blockers, particle.Position, direction, length, out var distance, out var face ) )
		{
			if ( AdjustLifespan )
			{
				if ( UseVelocity ) Lifetimes.Set( particle, particle.BornTime + distance / speed );
			}
			else if ( !CullOnMiss && (Normal == Vector3.Zero || face.Dot( Normal ) > 0) )
			{
				Lifetimes.Cull( particle );
			}
		}
		else if ( CullOnMiss )
		{
			Lifetimes.Cull( particle );
		}
	}
}
