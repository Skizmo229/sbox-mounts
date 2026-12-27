using System;
using Sandbox.Rendering;

namespace Source1;

/// <summary>Counts samples of the screen's middle by brightness on the graphics card, and reads the counts back a frame later.</summary>
internal sealed class BrightnessHistogram
{
	const int SampleColumns = 256;
	const int SampleRows = 128;
	const int BucketCount = 512;
	/// <summary>Ends of the histogram, as powers of two.</summary>
	const float MinLogBrightness = -14;
	const float MaxLogBrightness = 8;

	enum MeasureState { Idle, Dispatched, Reading, Ready }

	static ComputeShader _shader;
	readonly uint[] _counts = new uint[BucketCount];
	GpuBuffer<uint> _buffer;
	volatile MeasureState _state;
	RealTimeSince _sinceMeasure;

	internal void Reset() => _state = MeasureState.Idle;

	internal void Dispose()
	{
		_buffer?.Dispose();
		_buffer = null;
	}

	/// <summary>Moves the measurement on. Starts another one if the last is <paramref name="interval"/> seconds old.</summary>
	internal void Update( CommandList commands, float interval )
	{
		if ( _state == MeasureState.Dispatched )
		{
			_state = MeasureState.Reading;
			_buffer.GetDataAsync( OnCountsRead );
		}
		if ( _state != MeasureState.Idle || _sinceMeasure < interval ) return;
		_shader ??= new ComputeShader( "shaders/source1/mcv/measure_light_cs.shader" );
		_buffer ??= new( BucketCount );
		commands.Clear( _buffer, 0 );
		commands.Attributes.Set( "LightCounts", _buffer );
		commands.Attributes.Set( "LightSamples", new Vector2( SampleColumns, SampleRows ) );
		commands.Attributes.Set( "LightRange", new Vector2( MinLogBrightness, MaxLogBrightness ) );
		commands.DispatchCompute( _shader, SampleColumns, SampleRows, 1 );
		_sinceMeasure = 0;
		_state = MeasureState.Dispatched;
	}

	/// <summary>Runs on a worker thread.</summary>
	void OnCountsRead( ReadOnlySpan<uint> data )
	{
		if ( data.Length == BucketCount ) data.CopyTo( _counts );
		_state = data.Length == BucketCount ? MeasureState.Ready : MeasureState.Idle;
	}

	/// <summary>Whether new counts have arrived since the last call.</summary>
	internal bool TryTakeCounts()
	{
		if ( _state != MeasureState.Ready ) return false;
		_state = MeasureState.Idle;
		return true;
	}

	/// <summary>The brightness that a fraction of the samples is above.</summary>
	internal float FindBrightnessExceededBy( float fraction )
	{
		var samples = fraction * (SampleColumns * SampleRows);
		for ( int bucket = BucketCount - 1; bucket > 0; bucket-- )
		{
			samples -= _counts[bucket];
			if ( samples <= 0 )
				return MathF.Pow( 2, MinLogBrightness + (bucket + 0.5f) / BucketCount * (MaxLogBrightness - MinLogBrightness) );
		}
		return MathF.Pow( 2, MinLogBrightness );
	}
}
