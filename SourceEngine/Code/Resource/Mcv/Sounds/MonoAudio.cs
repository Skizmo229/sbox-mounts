using System;
using System.Buffers.Binary;

namespace Source1.Mcv;

/// <summary>Reads, measures and writes sounds with one channel, as samples from -1 to 1.</summary>
internal static class MonoAudio
{
	/// <summary>Sample rate of the game's recordings, in hertz.</summary>
	internal const int SampleRate = 44100;

	/// <summary>Reads one of the game's WAV files.</summary>
	internal static float[] ReadWave( SourceGameMount mount, string path )
	{
		if ( !mount.TryOpenContentFile( path, out var stream ) ) throw new FileNotFoundException( path );
		using ( stream )
			return ReadWave( stream ) ?? throw new InvalidDataException( $"{path} isn't the kind of wave that it should be." );
	}

	/// <summary>Null for a WAV file that isn't uncompressed, 16-bit and at <see cref="SampleRate"/>.</summary>
	static float[] ReadWave( Stream stream )
	{
		// "fmt " and "data"
		const uint formatChunk = 0x20746d66;
		const uint dataChunk = 0x61746164;
		const int uncompressed = 1;
		using var reader = new BinaryReader( stream );
		var (channels, bits, rate) = (0, 0, 0);
		for ( long at = 12; at + 8 <= stream.Length; )
		{
			stream.Position = at;
			var (chunk, length) = (reader.ReadUInt32(), reader.ReadInt32());
			if ( length < 0 ) return null;
			if ( chunk == formatChunk )
			{
				if ( reader.ReadUInt16() != uncompressed ) return null;
				channels = reader.ReadUInt16();
				rate = reader.ReadInt32();
				stream.Position += 6;
				bits = reader.ReadUInt16();
			}
			else if ( chunk == dataChunk && bits == 16 && rate == SampleRate && channels > 0 )
				return MixToMono( reader.ReadBytes( (int)Math.Min( length, stream.Length - stream.Position ) ), channels );
			// Chunks start at even places
			at += 8L + length + (length & 1);
		}
		return null;
	}

	/// <summary>Averages the channels of 16-bit samples.</summary>
	static float[] MixToMono( byte[] bytes, int channels )
	{
		var wave = new float[bytes.Length / (2 * channels)];
		for ( var i = 0; i < wave.Length; i++ )
			for ( var channel = 0; channel < channels; channel++ )
			{
				var sample = BinaryPrimitives.ReadInt16LittleEndian( bytes.AsSpan( (i * channels + channel) * 2 ) );
				wave[i] += sample / 32768f / channels;
			}
		return wave;
	}

	/// <summary>The sound as 16-bit samples.</summary>
	internal static byte[] ToPcm( float[] wave )
	{
		var bytes = new byte[wave.Length * 2];
		for ( var i = 0; i < wave.Length; i++ )
			BinaryPrimitives.WriteInt16LittleEndian( bytes.AsSpan( i * 2 ), (short)(wave[i].Clamp( -1, 1 ) * short.MaxValue) );
		return bytes;
	}

	/// <summary>Root mean square of the samples.</summary>
	internal static float ComputeRms( float[] wave ) => MathF.Sqrt( wave.Sum( value => value * value ) / wave.Length );

	/// <summary>For a one-pole low-pass filter: the fraction of the way toward each new sample that its value goes.</summary>
	internal static float LowPassCoefficient( float cutoffHz ) => 1 - MathF.Exp( -MathF.Tau * cutoffHz / SampleRate );
}
