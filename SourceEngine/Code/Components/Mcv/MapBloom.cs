using System;
using Sandbox.Rendering;

namespace Source1;

/// <summary>
/// Bloom that only bright light takes part in, and the exposure that Source picks: the lowest one that puts the brightest 2% of the middle
/// of the screen at 60% of full brightness or above, and half of it at 3% or above, within the limits that the map sets.
/// </summary>
[Title( "Source Bloom And Exposure" ), Category( "Source Engine" )]
public sealed class MapBloom : BasePostProcess<MapBloom>
{
	/// <summary>The brightest share of the screen's middle, and the brightness it should get, as a share of full brightness.</summary>
	const float BrightShare = 0.02f, BrightTarget = 0.6f;
	/// <summary>The brightness that the median of the screen's middle should at least get, as a share of full brightness.</summary>
	const float MiddleTarget = 0.03f;
	/// <summary>How many samples a measurement takes across the screen's middle and down it.</summary>
	const int MeasureWidth = 256, MeasureHeight = 128;
	/// <summary>How many ranges of brightness the histogram tells apart.</summary>
	const int Buckets = 512;
	/// <summary>The ends of the histogram, as powers of two of brightness.</summary>
	const float Darkest = -14, Brightest = 8;
	/// <summary>Seconds between measurements. They come faster at a rate of 0, because the exposure then jumps to each one.</summary>
	float Interval => Rate > 0 ? 0.2f : 0.05f;

	/// <summary>Strength of the bloom.</summary>
	[Property] public float Scale { get; set; } = 1;
	/// <summary>The lowest exposure the map allows.</summary>
	[Property] public float MinimumExposure { get; set; } = 0.5f;
	/// <summary>The highest exposure the map allows.</summary>
	[Property] public float MaximumExposure { get; set; } = 2;
	/// <summary>How fast the exposure follows the brightness of the screen. At 0 it jumps.</summary>
	[Property] public float Rate { get; set; } = 1;
	/// <summary>The tonemapping that draws the scene at the exposure measured here.</summary>
	[Property] public Tonemapping Tonemapping { get; set; }

	/// <summary>The exposure in use, before the map's scale for its tonemapping curve.</summary>
	public float Exposure { get; private set; }

	/// <summary>
	/// The steps of a measurement: none is running, the graphics card was told to count, the counts are on their way back, or they are in
	/// <see cref="histogram"/>.
	/// </summary>
	enum Steps { Idle, Counted, Reading, Read }

	static Material material;
	static ComputeShader counter;
	/// <summary>How many samples have each brightness, from <see cref="Darkest"/> to <see cref="Brightest"/>.</summary>
	readonly uint[] histogram = new uint[Buckets];
	/// <summary>The histogram on the graphics card.</summary>
	GpuBuffer<uint> counts;
	/// <summary>The exposure that the last measurement asks for, before the map's limits.</summary>
	float target;
	bool hasMeasured;
	volatile Steps step;
	RealTimeSince sinceCount;

	protected override void OnEnabled()
	{
		base.OnEnabled();
		hasMeasured = false;
		step = Steps.Idle;
		Apply( MinimumExposure );
	}

	protected override void OnDisabled()
	{
		base.OnDisabled();
		counts?.Dispose();
		counts = null;
	}

	protected override void OnUpdate()
	{
		if ( step == Steps.Read ) UpdateTarget();
		if ( !hasMeasured ) return;
		var goal = LimitedTarget();
		Apply( Rate <= 0 ? goal : Exposure.LerpTo( goal, (Time.Delta * Rate * 2).Clamp( 0, 1 ) ) );
	}

	void Apply( float exposure )
	{
		Exposure = exposure;
		if ( !Tonemapping.IsValid() ) return;
		Tonemapping.MinimumExposure = Tonemapping.MaximumExposure = exposure;
	}

	public override void Render()
	{
		material ??= Material.FromShader( "shaders/source1/mcv/weighted_bloom.shader" );
		if ( !material.IsValid() ) return;
		var commands = new CommandList( "Source bloom" );
		commands.Attributes.GrabFrameTexture( "BloomScene" );
		commands.Attributes.Set( "BloomExposure", Exposure );
		commands.Attributes.Set( "BloomScale", Scale );
		if ( Game.IsPlaying && Camera == Scene.Camera )
			Measure( commands );

		// Pass 0 gathers the bright light at half the screen's size, and the smaller mips spread it
		var gathered = commands.GetRenderTarget( "Source bloom", 2,
			ImageFormat.RGBA16161616F, ImageFormat.None, MultisampleAmount.MultisampleNone, 5 );
		commands.SetRenderTarget( gathered );
		commands.Attributes.Set( "BloomPass", 0 );
		commands.Blit( material );
		commands.ClearRenderTarget();
		commands.GenerateMipMaps( gathered, Graphics.DownsampleMethod.GaussianBlur );

		// Pass 1 adds the light to the scene
		commands.Attributes.Set( "BloomGathered", gathered.ColorTexture );
		commands.Attributes.Set( "BloomPass", 1 );
		commands.Blit( material );
		commands.ReleaseRenderTarget( gathered );
		InsertCommandList( commands, Stage.BeforePostProcess, 200, "Source bloom" );
	}

	/// <summary>
	/// Has the graphics card count how many samples of the screen have each brightness, and fetches the counts a frame later without
	/// waiting for them.
	/// </summary>
	void Measure( CommandList commands )
	{
		if ( step == Steps.Counted )
		{
			step = Steps.Reading;
			counts.GetDataAsync( OnCountsRead );
		}
		if ( step != Steps.Idle || sinceCount < Interval ) return;
		counter ??= new ComputeShader( "shaders/source1/mcv/measure_light_cs.shader" );
		counts ??= new( Buckets );
		commands.Clear( counts, 0 );
		commands.Attributes.Set( "LightCounts", counts );
		commands.Attributes.Set( "LightSamples", new Vector2( MeasureWidth, MeasureHeight ) );
		commands.Attributes.Set( "LightRange", new Vector2( Darkest, Brightest ) );
		commands.DispatchCompute( counter, MeasureWidth, MeasureHeight, 1 );
		sinceCount = 0;
		step = Steps.Counted;
	}

	/// <summary>Takes the counts over from the graphics card. Runs on a worker thread.</summary>
	void OnCountsRead( ReadOnlySpan<uint> data )
	{
		if ( data.Length == Buckets ) data.CopyTo( histogram );
		step = data.Length == Buckets ? Steps.Read : Steps.Idle;
	}

	/// <summary>Works out the exposure that the new histogram asks for. The first one is applied at once.</summary>
	void UpdateTarget()
	{
		step = Steps.Idle;
		const float samples = MeasureWidth * MeasureHeight;
		target = Math.Max(
			BrightTarget / BrightnessExceededBy( BrightShare * samples ),
			MiddleTarget / BrightnessExceededBy( 0.5f * samples ) );
		if ( !hasMeasured ) Apply( LimitedTarget() );
		hasMeasured = true;
	}

	/// <summary>The exposure that the last measurement asks for, within the map's limits.</summary>
	float LimitedTarget() => target.Clamp( MinimumExposure, Math.Max( MinimumExposure, MaximumExposure ) );

	/// <summary>The brightness that a number of the histogram's samples are above.</summary>
	float BrightnessExceededBy( float count )
	{
		for ( int bucket = Buckets - 1; bucket > 0; bucket-- )
		{
			count -= histogram[bucket];
			if ( count <= 0 ) return MathF.Pow( 2, Darkest + (bucket + 0.5f) / Buckets * (Brightest - Darkest) );
		}
		return MathF.Pow( 2, Darkest );
	}
}
