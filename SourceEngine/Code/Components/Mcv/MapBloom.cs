using System;
using Sandbox.Rendering;

namespace Source1;

/// <summary>
/// Bloom that only bright light takes part in, and the exposure Source picks: the brightest 2% of the screen's middle end up at 60%
/// of full brightness, within the limits the map sets.
/// </summary>
[Title( "Source Bloom And Exposure" ), Category( "Source Engine" )]
public sealed class MapBloom : BasePostProcess<MapBloom>
{
	const float BrightShare = 0.02f, BrightTarget = 0.6f, MiddleTarget = 0.03f;
	const int MeasureWidth = 256, MeasureHeight = 128;
	// The histogram spans these powers of two of brightness
	const int Buckets = 512;
	const float Darkest = -14, Brightest = 8;
	/// <summary>Seconds between measurements. The exposure takes longer to follow, unless the map has it jump.</summary>
	float Interval => Rate > 0 ? 0.2f : 0.05f;

	[Property] public float Scale { get; set; } = 1;
	[Property] public float MinimumExposure { get; set; } = 0.5f;
	[Property] public float MaximumExposure { get; set; } = 2;
	[Property] public float Rate { get; set; } = 1;
	/// <summary>Draws the scene at the exposure measured here.</summary>
	[Property] public Tonemapping Tonemapping { get; set; }

	/// <summary>The exposure in use, before the map's scale for its tonemapping curve.</summary>
	public float Exposure { get; private set; }

	enum Steps { Idle, Counted, Reading, Read }

	static Material material;
	static ComputeShader counter;
	readonly uint[] histogram = new uint[Buckets];
	GpuBuffer<uint> counts;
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
		if ( step == Steps.Read ) Judge();
		if ( !hasMeasured ) return;
		var goal = target.Clamp( MinimumExposure, Math.Max( MinimumExposure, MaximumExposure ) );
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
		var gathered = commands.GetRenderTarget( "Source bloom", 2, ImageFormat.RGBA16161616F, ImageFormat.None, MultisampleAmount.MultisampleNone, 5 );
		commands.SetRenderTarget( gathered );
		commands.Attributes.Set( "BloomPass", 0 );
		commands.Blit( material );
		commands.ClearRenderTarget();
		commands.GenerateMipMaps( gathered, Graphics.DownsampleMethod.GaussianBlur );
		commands.Attributes.Set( "BloomGathered", gathered.ColorTexture );
		commands.Attributes.Set( "BloomPass", 1 );
		commands.Blit( material );
		commands.ReleaseRenderTarget( gathered );
		InsertCommandList( commands, Stage.BeforePostProcess, 200, "Source bloom" );
	}

	/// <summary>Has the graphics card count, and fetches the counts a frame later without waiting for them.</summary>
	void Measure( CommandList commands )
	{
		if ( step == Steps.Counted )
		{
			step = Steps.Reading;
			counts.GetDataAsync( Fetched );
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

	/// <summary>Runs on a worker.</summary>
	void Fetched( ReadOnlySpan<uint> data )
	{
		if ( data.Length == Buckets ) data.CopyTo( histogram );
		step = data.Length == Buckets ? Steps.Read : Steps.Idle;
	}

	void Judge()
	{
		step = Steps.Idle;
		const float samples = MeasureWidth * MeasureHeight;
		target = Math.Max( BrightTarget / BrighterShare( BrightShare * samples ), MiddleTarget / BrighterShare( 0.5f * samples ) );
		if ( !hasMeasured ) Apply( target.Clamp( MinimumExposure, Math.Max( MinimumExposure, MaximumExposure ) ) );
		hasMeasured = true;
	}

	/// <summary>The brightness that this many samples are above.</summary>
	float BrighterShare( float count )
	{
		for ( int bucket = Buckets - 1; bucket > 0; bucket-- )
		{
			count -= histogram[bucket];
			if ( count <= 0 ) return MathF.Pow( 2, Darkest + (bucket + 0.5f) / Buckets * (Brightest - Darkest) );
		}
		return MathF.Pow( 2, Darkest );
	}
}
