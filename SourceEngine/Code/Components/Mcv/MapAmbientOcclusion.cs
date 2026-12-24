using Sandbox.Rendering;

namespace Source1;

/// <summary>
/// Military Conflict: Vietnam's screen-space ambient occlusion as its players run it (mat_ssao_mode 2): measured at half size from the
/// depth, blurred, brought to full size and multiplied into the scene after the sky. The occlusion fades out between one and two falloff
/// distances and into the fog, and spares bright pixels. The default settings are those of the game's mat_ssao_* console variables.
/// </summary>
[Title( "Source Ambient Occlusion" ), Category( "Source Engine" )]
public sealed class MapAmbientOcclusion : BasePostProcess<MapAmbientOcclusion>
{
	/// <summary>How dark the occlusion gets: mat_ssao_intensity's default of 50, doubled as the game's temporal mode doubles it.</summary>
	[Property] public float Intensity { get; set; } = 100;
	/// <summary>How far around a point the surfaces that darken it can be, in inches (mat_ssao_samplerad).</summary>
	[Property] public float SampleRadius { get; set; } = 10;
	/// <summary>How far a nearby surface has to stand out before it darkens a point (mat_ssao_bias).</summary>
	[Property] public float Bias { get; set; } = 1;
	/// <summary>
	/// Distance from the camera in inches where the occlusion starts to fade; it is gone at twice this distance (mat_ssao_falloffdist).
	/// </summary>
	[Property] public float FalloffDistance { get; set; } = 256;
	/// <summary>Power that the fog's density is raised to before the occlusion fades by it (mat_ssao_fogscale).</summary>
	[Property] public float FogScale { get; set; } = 1;
	/// <summary>How much bright pixels are spared (mat_ssao_illuminfluence).</summary>
	[Property] public float IlluminationInfluence { get; set; } = 10;
	/// <summary>Spacing of the blur's samples, in pixels of the half-size picture (mat_ssao_blur_scale).</summary>
	[Property] public float BlurScale { get; set; } = 0.8f;
	/// <summary>
	/// The map's fog: start and end distance in inches, and maximum density. At a density of 0 the occlusion doesn't fade into the fog.
	/// </summary>
	[Property] public Vector3 Fog { get; set; }
	/// <summary>
	/// The component that sets the scene's exposure, which decides how bright a pixel counts as. Without one the exposure is 1.
	/// </summary>
	[Property] public MapBloom Exposure { get; set; }
	/// <summary>
	/// Shows a stage instead of the scene: 1 the occlusion, 2 the half-size depth, 3 the full-size depth, 4 the scene as this effect reads
	/// it. 5 draws the scene without the occlusion.
	/// </summary>
	[Property] public int Debug { get; set; }

	static Material material;
	/// <summary>The s&amp;box ambient occlusion components that this one has disabled, to enable again when this one is disabled.</summary>
	readonly List<AmbientOcclusion> replaced = [];

	/// <summary>
	/// Disables s&amp;box's own ambient occlusion on this object and on the player's camera. It takes the graphics card as long at a
	/// strength of 0 as at full strength, so it has to be disabled.
	/// </summary>
	protected override void OnUpdate()
	{
		if ( !Game.IsPlaying ) return;
		Replace( GameObject );
		if ( Scene.Camera is { IsValid: true } camera ) Replace( camera.GameObject );
	}

	void Replace( GameObject holder )
	{
		if ( holder.GetComponent<AmbientOcclusion>() is not { } other ) return;
		other.Enabled = false;
		replaced.Add( other );
	}

	protected override void OnDisabled()
	{
		base.OnDisabled();
		foreach ( var other in replaced )
			if ( other.IsValid() ) other.Enabled = true;
		replaced.Clear();
	}

	public override void Render()
	{
		if ( material is not { IsValid: true, IsError: false } )
			material = Material.FromShader( "shaders/source1/mcv/ssao.shader" );
		if ( material is not { IsValid: true, IsError: false } || Intensity <= 0 || SampleRadius <= 0 ) return;

		var commands = new CommandList( "Source ambient occlusion" );
		var attributes = commands.Attributes;
		attributes.GrabFrameTexture( "SsaoScene" );
		attributes.Set( "SsaoIntensity", Intensity );
		attributes.Set( "SsaoRadius", SampleRadius );
		attributes.Set( "SsaoBias", Bias );
		attributes.Set( "SsaoFalloff", FalloffDistance );
		attributes.Set( "SsaoFogScale", FogScale );
		var range = Fog.y - Fog.x;
		if ( range == 0 ) range = 1;
		attributes.Set( "SsaoFog", new Vector3( -Fog.x / range, 1 / range, Fog.z.Clamp( 0, 1 ) ) );
		attributes.Set( "SsaoInfluence", IlluminationInfluence );
		attributes.Set( "SsaoBlurScale", BlurScale );
		attributes.Set( "SsaoExposure", Exposure.IsValid() ? Exposure.Exposure : 1 );
		attributes.Set( "SsaoDebug", Debug );

		// Both at half the screen's size
		var measured = commands.GetRenderTarget( "Source ambient occlusion", 2,
			ImageFormat.RGBA16161616F, ImageFormat.None, MultisampleAmount.MultisampleNone, 1 );
		var blurred = commands.GetRenderTarget( "Source ambient occlusion blur", 2,
			ImageFormat.RGBA16161616F, ImageFormat.None, MultisampleAmount.MultisampleNone, 1 );

		// Pass 0 measures the occlusion
		commands.SetRenderTarget( measured );
		attributes.Set( "SsaoPass", 0 );
		commands.Blit( material );

		// Passes 1 and 2 blur it down and across
		commands.SetRenderTarget( blurred );
		attributes.Set( "SsaoInput", measured.ColorTexture );
		attributes.Set( "SsaoPass", 1 );
		commands.Blit( material );
		commands.SetRenderTarget( measured );
		attributes.Set( "SsaoInput", blurred.ColorTexture );
		attributes.Set( "SsaoPass", 2 );
		commands.Blit( material );

		// Pass 3 darkens the scene by it
		commands.ClearRenderTarget();
		attributes.Set( "SsaoInput", measured.ColorTexture );
		attributes.Set( "SsaoPass", 3 );
		if ( Debug != 5 ) commands.Blit( material );

		commands.ReleaseRenderTarget( blurred );
		commands.ReleaseRenderTarget( measured );
		InsertCommandList( commands, Stage.AfterSkybox, 100, "Source ambient occlusion" );
	}
}
