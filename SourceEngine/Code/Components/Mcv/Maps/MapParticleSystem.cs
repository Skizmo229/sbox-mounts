namespace Source1;

/// <summary>Source's info_particle_system: an effect that a map places, and that the map's logic can start and stop.</summary>
public sealed class MapParticleSystem : Component, IMapInput
{
	/// <summary>The mount that has the effect, such as mcv.</summary>
	[Property] public string Mount { get; set; }
	/// <summary>Name of the particle system.</summary>
	[Property] public string Effect { get; set; }
	/// <summary>Whether the effect plays from the start of the map.</summary>
	[Property] public bool StartOn { get; set; }

	GameObject _playing;
	/// <summary>Whether <see cref="_playing"/> no longer emits.</summary>
	bool _isStopped;

	protected override void OnStart()
	{
		if ( StartOn ) TurnOn();
	}

	protected override void OnDestroy() => _playing?.Destroy();

	public void TurnOn()
	{
		if ( Application.IsDedicatedServer || _playing.IsValid() && !_isStopped ) return;
		_playing?.Destroy();
		_playing = MountedEffects.Attach( Effect, GameObject, Mount );
		_isStopped = false;
	}

	/// <summary>Stops the emission. Particles that are already there live out their time.</summary>
	public void TurnOff()
	{
		_isStopped = true;
		if ( _playing.IsValid() ) StopEmission( _playing );
	}

	internal static void StopEmission( GameObject effect )
	{
		foreach ( var emitter in effect.GetComponentsInChildren<ParticleEmitter>( true ) ) emitter.Enabled = false;
	}

	Doo.Block IMapInput.BuildInput( string input, string parameter, bool hasUser ) => input.ToLowerInvariant() switch
	{
		"start" => this.Call( nameof( TurnOn ) ),
		"stop" => this.Call( nameof( TurnOff ) ),
		_ => null
	};
}
