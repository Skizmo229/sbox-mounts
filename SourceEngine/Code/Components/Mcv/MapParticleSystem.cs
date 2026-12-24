namespace Source1;

/// <summary>Source's info_particle_system: an effect that stands in the map, which the map's logic can start and stop.</summary>
public sealed class MapParticleSystem : Component, IMapInput
{
	/// <summary>The mount that has the effect, such as mcv.</summary>
	[Property] public string Mount { get; set; }
	/// <summary>Name of the particle system.</summary>
	[Property] public string Effect { get; set; }
	/// <summary>Whether the effect plays from the start of the map.</summary>
	[Property] public bool StartOn { get; set; }

	GameObject playing;
	/// <summary>Whether <see cref="playing"/> was turned off and only its last particles are still there.</summary>
	bool stopped;

	protected override void OnStart()
	{
		if ( StartOn ) TurnOn();
	}

	protected override void OnDestroy() => playing?.Destroy();

	public void TurnOn()
	{
		if ( Application.IsDedicatedServer || playing.IsValid() && !stopped ) return;
		playing?.Destroy();
		playing = MountedEffects.Attach( Effect, GameObject, Mount );
		stopped = false;
	}

	/// <summary>Stops the effect from making new particles. Those already there live out their time.</summary>
	public void TurnOff()
	{
		stopped = true;
		if ( !playing.IsValid() ) return;
		foreach ( var emitter in playing.GetComponentsInChildren<ParticleEmitter>( true ) ) emitter.Enabled = false;
	}

	Doo.Block IMapInput.BuildInput( string input, string parameter, bool hasUser ) => input.ToLowerInvariant() switch
	{
		"start" => this.Call( nameof( TurnOn ) ),
		"stop" => this.Call( nameof( TurnOff ) ),
		_ => null
	};
}
