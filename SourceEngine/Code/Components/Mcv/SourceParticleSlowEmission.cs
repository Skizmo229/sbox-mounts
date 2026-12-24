namespace Source1;

/// <summary>
/// Makes the particles of an emitter slower than one a second. s&box drops the fraction of an emitter's rate, so from such a one nothing
/// ever comes: Depot's embers, one every two seconds, among others.
/// </summary>
[Title( "Source Particle Slow Emission" )]
[Category( "Source 1" )]
[Icon( "hourglass_bottom" )]
public sealed class SourceParticleSlowEmission : Component
{
	/// <summary>Its own rate is the one that counts, so that what changes that one works here too.</summary>
	[Property] public ParticleEmitter Emitter { get; set; }
	/// <summary>When the first one comes, in seconds from the start.</summary>
	[Property] public float Start { get; set; }
	/// <summary>How long it goes on after that. 0 is for ever.</summary>
	[Property] public float Duration { get; set; }

	float _time, _next;

	protected override void OnEnabled() => (_time, _next) = (0, Start);

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer ) return;
		_time += Time.Delta;
		if ( _time < _next || Duration > 0 && _time > Start + Duration || !Emitter.IsValid() || !Emitter.Active ) return;
		var rate = Emitter.Rate.Evaluate( 0, 0 );
		if ( rate is <= 0 or >= 1 ) return;
		_next = _time + 1 / rate;
		if ( Emitter.Components.GetInAncestorsOrSelf<ParticleEffect>() is { IsFull: false } effect ) Emitter.Emit( effect );
	}
}
