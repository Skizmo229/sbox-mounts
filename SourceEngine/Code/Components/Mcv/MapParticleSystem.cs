namespace Source1;

/// <summary>Source's info_particle_system: an effect that stands in the map, which the map's logic can start and stop.</summary>
public sealed class MapParticleSystem : Component, IMapInput
{
	[Property] public string Mount { get; set; }
	[Property] public string Effect { get; set; }
	[Property] public bool StartOn { get; set; }

	GameObject playing;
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

	/// <summary>Makes no new particles. Those already there live out their time.</summary>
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
