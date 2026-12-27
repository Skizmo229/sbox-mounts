using System;
using static Source1.Mcv.MonoAudio;

namespace Source1.Mcv;

/// <summary>
/// A recording whose beats were found, for <see cref="EngineSynthesizer"/>. Positions and spacing are in samples. The rest is as in
/// <see cref="EngineSynthesizer.Recording"/>.
/// </summary>
internal sealed record BeatRecording(
	float[] Samples, int[] BeatPositions, float BeatSpacing, int BeatsPerCycle, float Gain, float PitchScale )
{
	/// <summary>In sound/physics/metal.</summary>
	static readonly string[] TrackClankNames =
	[
		"metal_box_impact_soft1", "metal_box_impact_soft2", "metal_box_impact_soft3",
		"chain_impact_soft1", "chain_impact_soft3",
		"metal_solid_impact_soft1", "metal_solid_impact_soft2"
	];

	/// <summary>Finds the loudest point of every beat in the first seconds, each about one beat after the last.</summary>
	internal static BeatRecording FindBeats( float[] wave, EngineSynthesizer.Recording recording )
	{
		const float Seconds = 8;
		wave = wave[..Math.Min( wave.Length, (int)(Seconds * SampleRate) )];
		var spacing = SampleRate / recording.BeatRate;
		var envelope = ComputeEnvelope( wave );

		var positions = new List<int> { FindLoudest( 0, (int)(2 * spacing), 0 ) };
		while ( positions[^1] + 1.3f * spacing < wave.Length )
		{
			var last = positions[^1];
			positions.Add( FindLoudest( (int)(last + 0.75f * spacing), (int)(last + 1.25f * spacing), last + spacing ) );
		}
		return new( wave, [.. positions], spacing, recording.BeatsPerCycle, recording.Gain, recording.PitchScale );

		// The loudest sample in a range. If expected is above 0, samples count less the farther they are from it
		int FindLoudest( int from, int to, float expected )
		{
			// The envelope lags behind the recording by this many samples
			const int filterDelay = SampleRate / 480;
			var (best, most) = (from, -1f);
			for ( var i = from; i < to; i++ )
			{
				var off = expected > 0 ? (i - expected) / (0.16f * spacing) : 0;
				var value = envelope[Math.Min( i + filterDelay, envelope.Length - 1 )] * MathF.Exp( -off * off / 2 );
				if ( value > most ) (best, most) = (i, value);
			}
			return best;
		}
	}

	/// <summary>How loud the recording is at each sample, without its lowest notes and smoothed.</summary>
	static float[] ComputeEnvelope( float[] wave )
	{
		var envelope = new float[wave.Length];
		float bass = 0, smoothed = 0, smoothedTwice = 0;
		var bassCoefficient = LowPassCoefficient( 60 );
		var smoothingCoefficient = LowPassCoefficient( 160 );
		for ( var i = 0; i < wave.Length; i++ )
		{
			bass += (wave[i] - bass) * bassCoefficient;
			smoothed += (MathF.Abs( wave[i] - bass ) - smoothed) * smoothingCoefficient;
			smoothedTwice += (smoothed - smoothedTwice) * smoothingCoefficient;
			envelope[i] = smoothedTwice;
		}
		return envelope;
	}

	/// <summary>
	/// The links of a tank's tracks as they hit the ground: the game's sounds of falling steel and chain, one after the other, as a
	/// recording whose beats repeat after 7. It counts as one of 9 beats per second.
	/// </summary>
	internal static BeatRecording CreateTrackClanks( SourceGameMount mount )
	{
		// A quarter of a second for each clank
		const int SamplesPerClank = SampleRate / 4;
		var wave = new float[SamplesPerClank * (TrackClankNames.Length * 3 + 2)];
		var positions = new List<int>();
		var pieces = TrackClankNames.Select( name => ReadWave( mount, $"sound/physics/metal/{name}.wav" ) ).ToArray();
		for ( var i = 0; i < pieces.Length * 3; i++ )
		{
			var piece = pieces[i * 3 % pieces.Length];
			var at = SamplesPerClank * (i + 1);
			var level = 0.12f / MathF.Max( ComputeRms( piece ), 1e-5f );
			for ( var s = 0; s < Math.Min( piece.Length, SamplesPerClank ); s++ ) wave[at + s] = piece[s] * level;
			positions.Add( at + SampleRate / 200 );
		}
		return new( wave, [.. positions], SampleRate / 9f, BeatsPerCycle: 7, Gain: 1, PitchScale: 1 );
	}
}
