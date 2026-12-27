namespace Source1;

/// <summary>
/// Source's "Cull relative to Ray Trace Environment": traces each new particle against the map's precipitation volumes or blockers. This
/// culls rain that starts beside a volume or under a blocker, or ends a raindrop at a blocker.
/// </summary>
[Title( "Source Particle Environment Cull" )]
[Category( "Source 1" )]
[Icon( "filter_alt" )]
public sealed class SourceParticleEnvironmentCull : SourceParticleInitializer
{
	/// <summary>Tests the blockers instead of the volumes.</summary>
	[Property] public bool UseBlockers { get; set; }
	/// <summary>Direction of the ray.</summary>
	[Property] public Vector3 Direction { get; set; } = Vector3.Up;
	/// <summary>Culls only at faces that point this way. Zero allows any face. Only for culling on a hit.</summary>
	[Property] public Vector3 CullNormal { get; set; }
	/// <summary>Casts the ray along the particle's velocity.</summary>
	[Property] public bool UseVelocity { get; set; }
	/// <summary>Culls the particle when the ray hits nothing.</summary>
	[Property] public bool CullOnMiss { get; set; }
	/// <summary>Ends the particle where it meets the face, instead of culling it at the start.</summary>
	[Property] public bool AdjustLifespan { get; set; }
	/// <summary>Ends the particles.</summary>
	[Property] public SourceParticleLifetimes Lifetimes { get; set; }

	const float MaxRayLength = 16384;

	internal override void Initialize( Particle particle )
	{
		var direction = UseVelocity ? particle.Velocity : Direction;
		var speed = direction.Length;
		if ( speed <= 0 ) return;
		direction /= speed;
		var length = AdjustLifespan && UseVelocity ? speed * (particle.DeathTime - particle.BornTime) : MaxRayLength;
		if ( !Lifetimes.IsValid() ) return;
		if ( PrecipitationVolumes.FindHit( Scene, UseBlockers, particle.Position, direction, length ) is not { } hit )
		{
			if ( CullOnMiss ) Lifetimes.Cull( particle );
		}
		else if ( AdjustLifespan )
		{
			if ( UseVelocity ) Lifetimes.SetEndTime( particle, particle.BornTime + hit.Distance / speed );
		}
		else if ( !CullOnMiss && (CullNormal == Vector3.Zero || hit.Normal.Dot( CullNormal ) > 0) )
		{
			Lifetimes.Cull( particle );
		}
	}
}
