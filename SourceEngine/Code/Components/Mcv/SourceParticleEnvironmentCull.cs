namespace Source1;

/// <summary>
/// Culls a new particle by a ray against the map's particle precipitation volumes or their blockers, as CS:GO's ray trace environments:
/// rain that would start beside the volumes or under a blocker, or a drop's life ended where it would fall into a blocker.
/// </summary>
[Title( "Source Particle Environment Cull" )]
[Category( "Source 1" )]
[Icon( "filter_alt" )]
public sealed class SourceParticleEnvironmentCull : SourceParticleInitializer
{
	/// <summary>Test against func_precipitation_blocker volumes, not the precipitation volumes.</summary>
	[Property] public bool Blockers { get; set; }
	[Property] public Vector3 Direction { get; set; } = Vector3.Up;
	/// <summary>Cull only when the face met points this way. Zero culls on any face met. Unused when culling on a miss.</summary>
	[Property] public Vector3 Normal { get; set; }
	[Property] public bool UseVelocity { get; set; }
	[Property] public bool CullOnMiss { get; set; }
	/// <summary>Instead of culling, the particle dies when its flight meets the face.</summary>
	[Property] public bool AdjustLifespan { get; set; }
	[Property] public SourceParticleLifetimes Lifetimes { get; set; }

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
