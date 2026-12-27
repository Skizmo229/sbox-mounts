namespace Source1;

/// <summary>
/// Emits for an emitter with less than one particle per second, such as the embers on MCV's map Depot. s&amp;box drops the fraction of a
/// rate, so such an emitter makes none by itself.
/// </summary>
[Title( "Source Particle Slow Emission" )]
[Category( "Source 1" )]
[Icon( "hourglass_bottom" )]
public sealed class SourceParticleSlowEmission : Component
{
	/// <summary>Its rate is read each time, so <see cref="SourceParticleEmissionScale"/> works here too.</summary>
	[Property] public ParticleEmitter Emitter { get; set; }
	/// <summary>Seconds until the first particle.</summary>
	[Property] public float StartDelay { get; set; }
	/// <summary>Seconds of emission. 0 is forever.</summary>
	[Property] public float Duration { get; set; }

	float _elapsed;
	/// <summary>On the clock of <see cref="_elapsed"/>.</summary>
	float _nextEmission;

	protected override void OnEnabled() => (_elapsed, _nextEmission) = (0, StartDelay);

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer ) return;
		_elapsed += Time.Delta;
		if ( _elapsed < _nextEmission || Duration > 0 && _elapsed > StartDelay + Duration || !Emitter.IsValid() || !Emitter.Active ) return;
		var rate = Emitter.Rate.Evaluate( 0, 0 );
		// From one per second on, the emitter makes the particles itself
		if ( rate is <= 0 or >= 1 ) return;
		_nextEmission = _elapsed + 1 / rate;
		if ( Emitter.Components.GetInAncestorsOrSelf<ParticleEffect>() is { IsFull: false } effect ) Emitter.Emit( effect );
	}
}
