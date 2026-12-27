using System;
using Sandbox.Rendering;

namespace Source1;

/// <summary>
/// Source's bloom, which only bright light takes part in, and its automatic exposure: the lowest one that brings the brightest 2% of the
/// screen's middle to at least 60% of full brightness and its median to at least 3%, within the map's limits.
/// </summary>
[Title( "Source Map Bloom" ), Category( "Source Engine" )]
public sealed class MapBloom : BasePostProcess<MapBloom>
{
	const float HighlightFraction = 0.02f;
	const float MinHighlightBrightness = 0.6f;
	const float MinMedianBrightness = 0.03f;

	/// <summary>Strength of the bloom.</summary>
	[Property] public float Scale { get; set; } = 1;
	/// <summary>The lowest exposure the map allows.</summary>
	[Property] public float MinimumExposure { get; set; } = 0.5f;
	/// <summary>The highest exposure the map allows.</summary>
	[Property] public float MaximumExposure { get; set; } = 2;
	/// <summary>How fast the exposure adapts. At 0 it jumps.</summary>
	[Property] public float Rate { get; set; } = 1;
	/// <summary>Draws the scene at the exposure measured here.</summary>
	[Property] public Tonemapping Tonemapping { get; set; }

	/// <summary>Before the map's scale for its tonemapping curve.</summary>
	public float Exposure { get; private set; }

	static Material _material;
	readonly BrightnessHistogram _histogram = new();
	/// <summary>Before the map's limits.</summary>
	float _measuredExposure;
	bool _hasMeasured;

	/// <summary>Seconds. Shorter at a rate of 0, because the exposure then jumps.</summary>
	float MeasureInterval => Rate > 0 ? 0.2f : 0.05f;

	protected override void OnEnabled()
	{
		base.OnEnabled();
		_hasMeasured = false;
		_histogram.Reset();
		SetExposure( MinimumExposure );
	}

	protected override void OnDisabled()
	{
		base.OnDisabled();
		_histogram.Dispose();
	}

	protected override void OnUpdate()
	{
		if ( _histogram.TryTakeCounts() ) UpdateMeasuredExposure();
		if ( !_hasMeasured ) return;
		var goal = ClampMeasuredExposure();
		SetExposure( Rate <= 0 ? goal : Exposure.LerpTo( goal, (Time.Delta * Rate * 2).Clamp( 0, 1 ) ) );
	}

	public override void Render()
	{
		_material ??= Material.FromShader( "shaders/source1/mcv/weighted_bloom.shader" );
		if ( !_material.IsValid() ) return;
		var commands = new CommandList( "Source bloom" );
		commands.Attributes.GrabFrameTexture( "BloomScene" );
		commands.Attributes.Set( "BloomExposure", Exposure );
		commands.Attributes.Set( "BloomScale", Scale );
		if ( Game.IsPlaying && Camera == Scene.Camera )
			_histogram.Update( commands, MeasureInterval );

		// Pass 0 extracts the bright light at half the screen's size, and the smaller mips spread it
		var gathered = commands.GetRenderTarget( "Source bloom", 2,
			ImageFormat.RGBA16161616F, ImageFormat.None, MultisampleAmount.MultisampleNone, 5 );
		commands.SetRenderTarget( gathered );
		commands.Attributes.Set( "BloomPass", 0 );
		commands.Blit( _material );
		commands.ClearRenderTarget();
		commands.GenerateMipMaps( gathered, Graphics.DownsampleMethod.GaussianBlur );

		// Pass 1 adds it to the scene
		commands.Attributes.Set( "BloomGathered", gathered.ColorTexture );
		commands.Attributes.Set( "BloomPass", 1 );
		commands.Blit( _material );
		commands.ReleaseRenderTarget( gathered );
		InsertCommandList( commands, Stage.BeforePostProcess, 200, "Source bloom" );
	}

	/// <summary>The first measurement applies at once.</summary>
	void UpdateMeasuredExposure()
	{
		_measuredExposure = Math.Max(
			MinHighlightBrightness / _histogram.FindBrightnessExceededBy( HighlightFraction ),
			MinMedianBrightness / _histogram.FindBrightnessExceededBy( 0.5f ) );
		if ( !_hasMeasured ) SetExposure( ClampMeasuredExposure() );
		_hasMeasured = true;
	}

	float ClampMeasuredExposure() => _measuredExposure.Clamp( MinimumExposure, Math.Max( MinimumExposure, MaximumExposure ) );

	void SetExposure( float exposure )
	{
		Exposure = exposure;
		if ( !Tonemapping.IsValid() ) return;
		Tonemapping.MinimumExposure = Tonemapping.MaximumExposure = exposure;
	}
}
