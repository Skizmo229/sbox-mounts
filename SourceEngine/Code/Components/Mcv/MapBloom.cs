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
	/// <summary>Seconds between measurements, which hold the game up a little. The exposure takes longer to follow, unless the map has it jump.</summary>
	float Interval => Rate > 0 ? 0.2f : 0.05f;

	[Property] public float Scale { get; set; } = 1;
	[Property] public float MinimumExposure { get; set; } = 0.5f;
	[Property] public float MaximumExposure { get; set; } = 2;
	[Property] public float Rate { get; set; } = 1;
	/// <summary>Draws the scene at the exposure measured here.</summary>
	[Property] public Tonemapping Tonemapping { get; set; }

	/// <summary>The exposure in use, before the map's scale for its tonemapping curve.</summary>
	public float Exposure { get; private set; }

	static Material material;
	readonly int[] histogram = new int[Buckets];
	Texture measured;
	float target;
	bool isReading, hasMeasured;
	RealTimeSince sinceReading;

	protected override void OnEnabled()
	{
		base.OnEnabled();
		hasMeasured = isReading = false;
		Apply( MinimumExposure );
	}

	protected override void OnDisabled()
	{
		base.OnDisabled();
		measured?.Dispose();
		measured = null;
	}

	protected override void OnUpdate()
	{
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
		if ( Game.IsPlaying && Camera == Scene.Camera && !isReading && sinceReading > Interval )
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

	void Measure( CommandList commands )
	{
		if ( measured is null )
			measured = Texture.CreateRenderTarget().WithSize( MeasureWidth, MeasureHeight ).WithFormat( ImageFormat.RGBA16161616F ).Create();
		else
		{
			// What the last measurement drew
			isReading = true;
			measured.GetPixelsAsync<Half4>( Read, ImageFormat.RGBA16161616F, (0, 0, MeasureWidth, MeasureHeight), 0, 0 );
		}
		sinceReading = 0;
		commands.SetRenderTarget( RenderTarget.From( measured ) );
		commands.Attributes.Set( "BloomPass", 2 );
		commands.Blit( material );
		commands.ClearRenderTarget();
	}

	readonly record struct Half4( Half R, Half G, Half B, Half A );

	void Read( ReadOnlySpan<Half4> samples )
	{
		isReading = false;
		if ( samples.Length == 0 ) return;
		Array.Clear( histogram );
		foreach ( var sample in samples )
		{
			var light = (float)sample.R;
			var bucket = light > 0 ? (MathF.Log2( light ) - Darkest) / (Brightest - Darkest) * Buckets : 0;
			histogram[(int)bucket.Clamp( 0, Buckets - 1 )]++;
		}
		target = Math.Max( BrightTarget / BrighterShare( BrightShare * samples.Length ), MiddleTarget / BrighterShare( 0.5f * samples.Length ) );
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
