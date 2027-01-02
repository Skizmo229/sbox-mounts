namespace Source1;

/// <summary>
/// Source's "Movement Lock to Control Point" without "lock rotation": particles move along with the effect, but don't turn with it. The
/// engine's own ParticleEffect.LocalSpace does both.
/// </summary>
[Title( "Source Particle Position Lock" )]
[Category( "Source 1" )]
public sealed class SourceParticlePositionLock : ParticleController
{
	/// <summary>The share of the effect's movement that a particle takes part in, over its life.</summary>
	[Property] public ParticleFloat Weight { get; set; } = 1;

	Vector3? _lastPosition;
	Vector3 _movement;

	protected override void OnBeforeStep( float delta )
	{
		_movement = WorldPosition - (_lastPosition ?? WorldPosition);
		_lastPosition = WorldPosition;
	}

	protected override void OnParticleStep( Particle particle, float life )
	{
		// A particle that was made in this step is already where the effect is now.
		if ( _movement == Vector3.Zero || particle.Age <= 0 ) return;
		particle.Position += _movement * Weight.Evaluate( particle, 254 ).Clamp( 0, 1 );
	}

	protected override void OnDisabled()
	{
		base.OnDisabled();
		_lastPosition = null;
	}
}
