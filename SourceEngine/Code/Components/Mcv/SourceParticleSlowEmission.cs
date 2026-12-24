namespace Source1;

/// <summary>
/// Makes the particles of an emitter whose rate is below one a second. s&amp;box drops the fraction of an emitter's rate, so such an
/// emitter never makes any particles by itself. An example are the embers on MCV's map Depot, one every two seconds.
/// </summary>
[Title( "Source Particle Slow Emission" )]
[Category( "Source 1" )]
[Icon( "hourglass_bottom" )]
public sealed class SourceParticleSlowEmission : Component
{
	/// <summary>
	/// The emitter to make particles for. Its rate is read each time, so whatever changes the rate, such as
	/// <see cref="SourceParticleEmissionScale"/>, works here too.
	/// </summary>
	[Property] public ParticleEmitter Emitter { get; set; }
	/// <summary>When the first particle comes, in seconds after the effect starts.</summary>
	[Property] public float Start { get; set; }
	/// <summary>How long particles come after that, in seconds. 0 is forever.</summary>
	[Property] public float Duration { get; set; }

	/// <summary>How long the effect has played, and when the next particle is due, in seconds.</summary>
	float _time, _next;

	protected override void OnEnabled() => (_time, _next) = (0, Start);

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer ) return;
		_time += Time.Delta;
		if ( _time < _next || Duration > 0 && _time > Start + Duration || !Emitter.IsValid() || !Emitter.Active ) return;
		var rate = Emitter.Rate.Evaluate( 0, 0 );
		// At one particle a second or more, the emitter makes the particles itself.
		if ( rate is <= 0 or >= 1 ) return;
		_next = _time + 1 / rate;
		if ( Emitter.Components.GetInAncestorsOrSelf<ParticleEffect>() is { IsFull: false } effect ) Emitter.Emit( effect );
	}
}
