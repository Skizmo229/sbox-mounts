using Sandbox.Rendering;

namespace Source1;

/// <summary>
/// The game's screen-space ambient occlusion (mat_ssao_mode 2): measured and blurred at half size, then multiplied into the scene after the
/// sky. It spares bright pixels and fades into the distance and the fog. The defaults are those of the game's mat_ssao_* settings.
/// </summary>
[Title( "Source Map Ambient Occlusion" ), Category( "Source Engine" )]
public sealed class MapAmbientOcclusion : BasePostProcess<MapAmbientOcclusion>
{
	/// <summary>The value of <see cref="Debug"/> that shows the scene without occlusion.</summary>
	const int DebugWithoutOcclusion = 5;

	/// <summary>Strength of the occlusion: mat_ssao_intensity's default of 50, doubled as in the game's temporal mode.</summary>
	[Property] public float Intensity { get; set; } = 100;
	/// <summary>Radius in inches in which surfaces occlude a point (mat_ssao_samplerad).</summary>
	[Property] public float SampleRadius { get; set; } = 10;
	/// <summary>How far a surface has to stand out before it occludes a point (mat_ssao_bias).</summary>
	[Property] public float Bias { get; set; } = 1;
	/// <summary>Distance in inches where the occlusion starts to fade. It is gone at twice this distance (mat_ssao_falloffdist).</summary>
	[Property] public float FalloffDistance { get; set; } = 256;
	/// <summary>Exponent for the fog's density before the occlusion fades by it (mat_ssao_fogscale).</summary>
	[Property] public float FogScale { get; set; } = 1;
	/// <summary>How strongly bright pixels are spared (mat_ssao_illuminfluence).</summary>
	[Property] public float IlluminationInfluence { get; set; } = 10;
	/// <summary>Spacing of the blur's samples, in pixels of the half-size picture (mat_ssao_blur_scale).</summary>
	[Property] public float BlurScale { get; set; } = 0.8f;
	/// <summary>The map's fog: start and end distance in inches, and maximum density. At a density of 0 the fog has no influence.</summary>
	[Property] public Vector3 Fog { get; set; }
	/// <summary>Sets the scene's exposure, which decides how bright a pixel counts as. Without it the exposure is 1.</summary>
	[Property] public MapBloom ExposureSource { get; set; }
	/// <summary>Shows a stage: 1 occlusion, 2 half-size depth, 3 full-size depth, 4 the scene as it is read. 5 has no occlusion.</summary>
	[Property] public int Debug { get; set; }

	static Material _material;
	/// <summary>s&amp;box's own effects, to enable them again.</summary>
	readonly List<AmbientOcclusion> _disabledEffects = [];

	/// <summary>s&amp;box's own occlusion costs as much graphics time at strength 0 as at full strength, so it's disabled.</summary>
	protected override void OnUpdate()
	{
		if ( !Game.IsPlaying ) return;
		DisableEngineOcclusion( GameObject );
		if ( Scene.Camera is { IsValid: true } camera ) DisableEngineOcclusion( camera.GameObject );
	}

	void DisableEngineOcclusion( GameObject holder )
	{
		if ( holder.GetComponent<AmbientOcclusion>() is not { } effect ) return;
		effect.Enabled = false;
		_disabledEffects.Add( effect );
	}

	protected override void OnDisabled()
	{
		base.OnDisabled();
		foreach ( var effect in _disabledEffects )
			if ( effect.IsValid() ) effect.Enabled = true;
		_disabledEffects.Clear();
	}

	public override void Render()
	{
		if ( _material is not { IsValid: true, IsError: false } )
			_material = Material.FromShader( "shaders/source1/mcv/ssao.shader" );
		if ( _material is not { IsValid: true, IsError: false } || Intensity <= 0 || SampleRadius <= 0 ) return;

		var commands = new CommandList( "Source ambient occlusion" );
		var attributes = commands.Attributes;
		attributes.GrabFrameTexture( "SsaoScene" );
		attributes.Set( "SsaoIntensity", Intensity );
		attributes.Set( "SsaoRadius", SampleRadius );
		attributes.Set( "SsaoBias", Bias );
		attributes.Set( "SsaoFalloff", FalloffDistance );
		attributes.Set( "SsaoFogScale", FogScale );
		var fogRange = Fog.y - Fog.x;
		if ( fogRange == 0 ) fogRange = 1;
		attributes.Set( "SsaoFog", new Vector3( -Fog.x / fogRange, 1 / fogRange, Fog.z.Clamp( 0, 1 ) ) );
		attributes.Set( "SsaoInfluence", IlluminationInfluence );
		attributes.Set( "SsaoBlurScale", BlurScale );
		attributes.Set( "SsaoExposure", ExposureSource.IsValid() ? ExposureSource.Exposure : 1 );
		attributes.Set( "SsaoDebug", Debug );

		var occlusion = commands.GetRenderTarget( "Source ambient occlusion", 2,
			ImageFormat.RGBA16161616F, ImageFormat.None, MultisampleAmount.MultisampleNone, 1 );
		var blurred = commands.GetRenderTarget( "Source ambient occlusion blur", 2,
			ImageFormat.RGBA16161616F, ImageFormat.None, MultisampleAmount.MultisampleNone, 1 );

		// Pass 0 measures the occlusion
		commands.SetRenderTarget( occlusion );
		attributes.Set( "SsaoPass", 0 );
		commands.Blit( _material );

		// Passes 1 and 2 blur it, down and across
		commands.SetRenderTarget( blurred );
		attributes.Set( "SsaoInput", occlusion.ColorTexture );
		attributes.Set( "SsaoPass", 1 );
		commands.Blit( _material );
		commands.SetRenderTarget( occlusion );
		attributes.Set( "SsaoInput", blurred.ColorTexture );
		attributes.Set( "SsaoPass", 2 );
		commands.Blit( _material );

		// Pass 3 darkens the scene
		commands.ClearRenderTarget();
		attributes.Set( "SsaoInput", occlusion.ColorTexture );
		attributes.Set( "SsaoPass", 3 );
		if ( Debug != DebugWithoutOcclusion ) commands.Blit( _material );

		commands.ReleaseRenderTarget( blurred );
		commands.ReleaseRenderTarget( occlusion );
		InsertCommandList( commands, Stage.AfterSkybox, 100, "Source ambient occlusion" );
	}
}
