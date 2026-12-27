using System;
using static Source1.Mcv.MonoAudio;

namespace Source1.Mcv;

/// <summary>
/// Makes the sound of an engine at any speed by granular synthesis. MCV only has recordings of idling engines, and playing one faster would
/// make it squeak. So a recording is cut into its beats, one for each time that a cylinder fires, and these are laid out again at the rate
/// of a faster engine. Each player's machine does this from the game's files, the first time that a kind of engine is heard.
/// </summary>
internal sealed class EngineSynthesizer
{
	/// <param name="Path">Path in the game's content.</param>
	/// <param name="BeatRate">Beats per second.</param>
	/// <param name="BeatsPerCycle">Number of beats after which they repeat.</param>
	/// <param name="Gain">Loudness among the engine's other recordings.</param>
	/// <param name="PitchScale">Above 1 for an engine that is smaller than the recorded one.</param>
	internal readonly record struct Recording( string Path, float BeatRate, int BeatsPerCycle, float Gain = 1, float PitchScale = 1 );

	/// <summary>An engine at one speed, in beats per second. Both sounds have the same beats at the same times.</summary>
	internal sealed record Layer( float BeatRate, SoundFile UnderLoad, SoundFile Coasting );

	/// <summary>
	/// Tracks is the clanking of a tank's tracks. <see cref="VehicleEngineSound"/> casts its own enum to this one, so the order must stay.
	/// </summary>
	internal enum EngineKind { Car, Truck, Diesel, TwoStroke, Single, Tracks }

	const string TruckIdlePath = "sound/ambient/ambient_truck_engine_idle.wav";
	const string CarIdlePath = "sound/ambient/vietnam_ambient_caridle_loop.wav";
	const string ChainsawPath = "sound/weapons/weapon_chainsaw/chainsaw_gunfire_loop_attack.wav";

	/// <summary>About how long a finished sound is.</summary>
	const float LoopSeconds = 2.4f;
	/// <summary>Root mean square of a finished sound.</summary>
	const float OutputLevel = 0.16f;

	/// <summary>Without any, the sound is made from <see cref="BeatRecording.CreateTrackClanks"/>.</summary>
	internal required Recording[] Recordings { get; init; }
	/// <summary>The speeds that the sound is made at.</summary>
	internal required float[] BeatRates { get; init; }
	/// <summary>How much a beat's pitch rises with the speed: 0 not at all, 1 as much as in a recording that is played faster.</summary>
	internal float PitchTracking { get; init; }
	/// <summary>How much of everything above 500 Hz is added under load. Coasting gets 40% of it.</summary>
	internal float TrebleBoost { get; init; }
	/// <summary>Of a low-pass filter, like the one for coasting.</summary>
	internal required float UnderLoadCutoffHz { get; init; }
	internal required float CoastingCutoffHz { get; init; }

	static readonly Dictionary<EngineKind, EngineSynthesizer> Synthesizers = new()
	{
		[EngineKind.Car] = new()
		{
			Recordings = [new( CarIdlePath, 37.7f, 4 ), new( TruckIdlePath, 24.5f, 4, Gain: 0.9f, PitchScale: 1.5f )],
			BeatRates = [24, 34, 48, 68, 96, 136, 190],
			PitchTracking = 0.45f,
			TrebleBoost = 1.4f,
			UnderLoadCutoffHz = 5500,
			CoastingCutoffHz = 1700
		},
		[EngineKind.Truck] = new()
		{
			Recordings = [new( TruckIdlePath, 24.5f, 6 ), new( CarIdlePath, 37.7f, 6, Gain: 0.6f )],
			BeatRates = [20, 28, 40, 57, 80, 113, 160],
			PitchTracking = 0.4f,
			TrebleBoost = 0.9f,
			UnderLoadCutoffHz = 4500,
			CoastingCutoffHz = 1500
		},
		[EngineKind.Diesel] = new()
		{
			Recordings = [new( TruckIdlePath, 24.5f, 6 )],
			BeatRates = [18, 25, 36, 51, 72, 102, 145],
			PitchTracking = 0.35f,
			TrebleBoost = 1.2f,
			UnderLoadCutoffHz = 5000,
			CoastingCutoffHz = 1600
		},
		[EngineKind.TwoStroke] = new()
		{
			Recordings = [new( ChainsawPath, 100.2f, 2 )],
			BeatRates = [16, 24, 36, 54, 80, 120],
			PitchTracking = 0.3f,
			UnderLoadCutoffHz = 3200,
			CoastingCutoffHz = 1300
		},
		[EngineKind.Single] = new()
		{
			Recordings = [new( TruckIdlePath, 24.5f, 2, PitchScale: 1.9f )],
			BeatRates = [8, 12, 18, 27, 40],
			PitchTracking = 0.35f,
			TrebleBoost = 1,
			UnderLoadCutoffHz = 4000,
			CoastingCutoffHz = 1500
		},
		[EngineKind.Tracks] = new()
		{
			Recordings = [],
			BeatRates = [4, 7, 12, 20, 32],
			UnderLoadCutoffHz = 3500,
			CoastingCutoffHz = 2200
		}
	};

	static readonly Dictionary<EngineKind, Layer[]> _finishedLayers = [];
	/// <summary>Those whose sounds are being made, or couldn't be.</summary>
	static readonly HashSet<EngineKind> _startedKinds = [];

	/// <summary>From slow to fast, or null until they are finished. The first call starts making them.</summary>
	internal static Layer[] GetLayers( EngineKind kind, SourceGameMount mount )
	{
		if ( _finishedLayers.TryGetValue( kind, out var layers )
			&& layers.All( layer => layer.UnderLoad.IsValid() && layer.Coasting.IsValid() ) ) return layers;
		if ( _startedKinds.Add( kind ) ) StartSynthesis( kind, mount );
		return null;
	}

	static async void StartSynthesis( EngineKind kind, SourceGameMount mount )
	{
		try
		{
			var synthesizer = Synthesizers[kind];
			var waves = await GameTask.RunInThreadAsync( () => synthesizer.Synthesize( mount ) );
			SoundFile File( string name, byte[] wave ) => SoundFile.FromPcm( $"mcv/engines/{kind}_{name}.vsnd".ToLowerInvariant(), wave,
				new SoundFile.PcmOptions { Channels = 1, Rate = SampleRate, Bits = 16, Loop = true } );
			if ( waves is not null )
				_finishedLayers[kind] = [.. waves.Select( ( wave, i ) => new Layer( synthesizer.BeatRates[i],
					File( $"{i}_pull", wave.UnderLoad ), File( $"{i}_coast", wave.Coasting ) ) )];
		}
		catch ( Exception e ) when ( e is IOException or InvalidDataException )
		{
			Log.Trace( $"No sound for {kind} engines: {e.Message}" );
		}
		finally
		{
			// What couldn't be made stays in _startedKinds, so that it isn't tried again
			if ( _finishedLayers.ContainsKey( kind ) ) _startedKinds.Remove( kind );
		}
	}

	/// <summary>16-bit samples for each speed. Null if a recording has too few beats.</summary>
	(byte[] UnderLoad, byte[] Coasting)[] Synthesize( SourceGameMount mount )
	{
		var sources = Recordings.Length > 0
			? Recordings.Select( recording => BeatRecording.FindBeats( ReadWave( mount, recording.Path ), recording ) ).ToArray()
			: [BeatRecording.CreateTrackClanks( mount )];
		if ( sources.Any( source => source.BeatPositions.Length < source.BeatsPerCycle * 3 ) ) return null;
		return [.. BeatRates.Select( beatRate =>
		{
			var wave = MixBeats( sources, beatRate );
			return (ToPcm( ApplyLoadTone( wave, true ) ), ToPcm( ApplyLoadTone( wave, false ) ));
		} )];
	}

	/// <summary>The end of the sound runs over into its start, so that it loops without a seam.</summary>
	float[] MixBeats( BeatRecording[] sources, float beatRate )
	{
		var cycle = sources.Max( source => source.BeatsPerCycle );
		var beatCount = Math.Max( 1, (int)MathF.Round( LoopSeconds * beatRate / cycle ) ) * cycle;
		var wave = new float[(int)MathF.Round( beatCount * SampleRate / beatRate )];
		foreach ( var source in sources ) AddBeats( source, beatRate, beatCount, wave );
		return wave;
	}

	void AddBeats( BeatRecording source, float beatRate, int beatCount, float[] wave )
	{
		var (recording, positions, ownSpacing, cycle, gain, pitchScale) = source;
		var spacing = SampleRate / beatRate;
		// A fixed seed, so that every machine makes the same sound
		var random = new Random( 3 );
		// Playback speed of a beat, and how many samples of the sound it takes up before and after its loudest point
		var speed = pitchScale * MathF.Pow( beatRate * ownSpacing / SampleRate, PitchTracking );
		var before = (int)MathF.Min( 0.45f * ownSpacing, 0.6f * spacing );
		var after = (int)MathF.Min( 1.1f * ownSpacing, 2.4f * spacing );
		var usable = positions.Where( at => at > before * speed + 2 && at < recording.Length - after * speed - 2 ).ToArray();
		var cycles = usable.Length / cycle;
		if ( cycles == 0 ) return;
		var part = new float[wave.Length];
		var start = 0;
		for ( var beat = 0; beat < beatCount; beat++ )
		{
			// The beats of a cycle stay in order. The cycles are picked at random, unless the recording has enough beats for the whole
			// sound
			if ( beat % cycle == 0 ) start = beatCount <= usable.Length ? beat % (cycles * cycle) : random.Next( cycles ) * cycle;
			var position = usable[start + beat % cycle];
			// A beat comes up to 2% of the spacing early or late, and is up to 7% louder or softer
			var middle = (int)((beat + (random.NextSingle() - 0.5f) * 0.04f) * spacing);
			var volume = 0.93f + 0.14f * random.NextSingle();
			for ( var i = -before; i < after; i++ )
			{
				var at = position + i * speed;
				var whole = (int)at;
				var fade = 0.5f + 0.5f * MathF.Cos( MathF.PI * i / (i < 0 ? before : after) );
				part[(middle + i + wave.Length) % wave.Length] +=
					MathX.Lerp( recording[whole], recording[whole + 1], at - whole ) * fade * volume;
			}
		}
		var level = gain / MathF.Max( ComputeRms( part ), 1e-5f );
		for ( var i = 0; i < wave.Length; i++ ) wave[i] += part[i] * level;
	}

	/// <summary>Makes a sound harsher under load or duller without, and gives it its loudness.</summary>
	float[] ApplyLoadTone( float[] wave, bool isUnderLoad )
	{
		var level = 0.9f / MathF.Max( ComputeRms( wave ), 1e-5f );
		var done = new float[wave.Length];
		float bass = 0, filtered = 0, filteredTwice = 0;
		var bassCoefficient = LowPassCoefficient( 500 );
		var cutoffCoefficient = LowPassCoefficient( isUnderLoad ? UnderLoadCutoffHz : CoastingCutoffHz );
		// Twice around, so that the filters start the sound in the state that they end it in
		for ( var i = 0; i < wave.Length * 2; i++ )
		{
			var value = wave[i % wave.Length] * level;
			if ( isUnderLoad ) value = MathF.Tanh( value ) * 1.25f;
			bass += (value - bass) * bassCoefficient;
			value += (value - bass) * (isUnderLoad ? TrebleBoost : TrebleBoost * 0.4f);
			filtered += (value - filtered) * cutoffCoefficient;
			filteredTwice += (filtered - filteredTwice) * cutoffCoefficient;
			done[i % wave.Length] = filteredTwice;
		}
		level = OutputLevel / MathF.Max( ComputeRms( done ), 1e-5f );
		for ( var i = 0; i < done.Length; i++ ) done[i] *= level;
		return done;
	}
}
