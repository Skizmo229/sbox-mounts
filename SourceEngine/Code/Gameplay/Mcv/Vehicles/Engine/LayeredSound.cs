using System;

namespace Source1.Mcv;

/// <summary>
/// Plays a sound of <see cref="EngineSynthesizer"/> at any speed, by crossfading between the two nearest of its recordings, both pitched to
/// that speed. Each recording has two layers: under load and coasting.
/// </summary>
internal sealed class LayeredSound
{
	/// <summary>A sound of the Sandbox game whose mixer, range and occlusion the recordings take over.</summary>
	const string ReferenceSound = "sounds/vehicles/buggy/firstgear.sound";

	/// <summary>The recordings that are playing, by their index.</summary>
	readonly Dictionary<int, (SoundHandle UnderLoad, SoundHandle Coasting)> _playing = [];

	/// <summary>Plays the sound for one frame.</summary>
	/// <param name="beatRate">The wanted speed, in beats per second.</param>
	/// <param name="load">From 0 to 1.</param>
	internal void Play(
		GameObject source, EngineSynthesizer.EngineKind kind, SourceGameMount mount, float beatRate, float volume, float load )
	{
		if ( volume < 0.005f || EngineSynthesizer.GetLayers( kind, mount ) is not { } layers )
		{
			Stop();
			return;
		}
		var above = Array.FindIndex( layers, layer => layer.BeatRate > beatRate );
		var (slower, faster) = above switch
		{
			0 => (0, 0),
			< 0 => (layers.Length - 1, layers.Length - 1),
			_ => (above - 1, above)
		};
		// 0 at the speed of the slower recording, and 1 at that of the faster one, on a logarithmic scale.
		var blend = slower == faster ? 0
			: MathF.Log( beatRate / layers[slower].BeatRate ) / MathF.Log( layers[faster].BeatRate / layers[slower].BeatRate );
		foreach ( var index in _playing.Keys.Where( index => index != slower && index != faster ).ToArray() ) StopRecording( index );
		Update( slower, MathF.Cos( blend * MathF.PI / 2 ) );
		if ( faster != slower ) Update( faster, MathF.Sin( blend * MathF.PI / 2 ) );

		void Update( int index, float share )
		{
			var layer = layers[index];
			if ( !_playing.TryGetValue( index, out var handles ) || !handles.UnderLoad.IsValid() || !handles.Coasting.IsValid() )
			{
				StopRecording( index );
				handles = _playing[index] = (StartRecording( source, layer.UnderLoad ), StartRecording( source, layer.Coasting ));
			}
			var pitch = (beatRate / layer.BeatRate).Clamp( 0.3f, 1.5f );
			foreach ( var (handle, loudness) in new[]
				{ (handles.UnderLoad, MathF.Sqrt( load )), (handles.Coasting, MathF.Sqrt( 1 - load )) } )
			{
				if ( !handle.IsValid() ) continue;
				handle.Volume = volume * share * loudness;
				handle.Pitch = pitch;
			}
		}
	}

	internal void Stop()
	{
		foreach ( var index in _playing.Keys.ToArray() ) StopRecording( index );
	}

	/// <summary>Starts a recording at no volume, with the settings of <see cref="ReferenceSound"/>.</summary>
	static SoundHandle StartRecording( GameObject source, SoundFile file )
	{
		var handle = Sound.PlayFile( file, 0 );
		if ( !handle.IsValid() ) return handle;
		handle.Parent = source;
		handle.FollowParent = true;
		handle.LocalTransform = Transform.Zero;
		if ( !ResourceLibrary.TryGet<SoundEvent>( ReferenceSound, out var reference ) ) return handle;
		(handle.TargetMixer, handle.Distance, handle.Falloff) = (reference.DefaultMixer.Get(), reference.Distance, reference.Falloff);
		(handle.DistanceAttenuation, handle.AirAbsorption) = (reference.DistanceAttenuation, reference.AirAbsorption);
		(handle.OcclusionEnabled, handle.ReverbEnabled) = (reference.OcclusionEnabled, reference.ReverbEnabled);
		return handle;
	}

	void StopRecording( int index )
	{
		if ( !_playing.Remove( index, out var handles ) ) return;
		handles.UnderLoad?.Stop( 0.05f );
		handles.Coasting?.Stop( 0.05f );
	}
}
