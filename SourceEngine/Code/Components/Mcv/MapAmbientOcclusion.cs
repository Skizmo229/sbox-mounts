using Sandbox.Rendering;

namespace Source1;

/// <summary>
/// Military Conflict: Vietnam's screen-space ambient occlusion as its players run it (mat_ssao_mode 2): measured at half size from the
/// depth, blurred, brought to full size and multiplied into the scene after the sky. It fades out between one and two falloff
/// distances and into the fog, and spares bright pixels. The settings are the game's mat_ssao_* defaults.
/// </summary>
[Title( "Source Ambient Occlusion" ), Category( "Source Engine" )]
public sealed class MapAmbientOcclusion : BasePostProcess<MapAmbientOcclusion>
{
	/// <summary>mat_ssao_intensity, 50, which the temporal mode doubles.</summary>
	[Property] public float Intensity { get; set; } = 100;
	/// <summary>mat_ssao_samplerad.</summary>
	[Property] public float SampleRadius { get; set; } = 10;
	/// <summary>mat_ssao_bias.</summary>
	[Property] public float Bias { get; set; } = 1;
	/// <summary>mat_ssao_falloffdist: the occlusion fades from here to twice as far.</summary>
	[Property] public float FalloffDistance { get; set; } = 256;
	/// <summary>mat_ssao_fogscale.</summary>
	[Property] public float FogScale { get; set; } = 1;
	/// <summary>mat_ssao_illuminfluence: how much bright pixels are spared.</summary>
	[Property] public float IlluminationInfluence { get; set; } = 10;
	/// <summary>mat_ssao_blur_scale.</summary>
	[Property] public float BlurScale { get; set; } = 0.8f;
	/// <summary>The map's fog: start, end and maximum density. No density, no fading into it.</summary>
	[Property] public Vector3 Fog { get; set; }
	/// <summary>The exposure the scene is drawn at, which the bright pixels are judged by.</summary>
	[Property] public MapBloom Exposure { get; set; }
	/// <summary>Shows a stage instead of the scene: 1 the occlusion, 2 the half-size depth, 3 the full-size depth, 4 the scene as read; 5 leaves the scene alone.</summary>
	[Property] public int Debug { get; set; }

	static Material material;
	readonly List<AmbientOcclusion> replaced = [];

	/// <summary>s&box's own, on the player's camera and beside this one, takes the graphics card as long at no strength as at full. It has to be off.</summary>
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

		var measured = commands.GetRenderTarget( "Source ambient occlusion", 2, ImageFormat.RGBA16161616F, ImageFormat.None, MultisampleAmount.MultisampleNone, 1 );
		var blurred = commands.GetRenderTarget( "Source ambient occlusion blur", 2, ImageFormat.RGBA16161616F, ImageFormat.None, MultisampleAmount.MultisampleNone, 1 );
		commands.SetRenderTarget( measured );
		attributes.Set( "SsaoPass", 0 );
		commands.Blit( material );
		commands.SetRenderTarget( blurred );
		attributes.Set( "SsaoInput", measured.ColorTexture );
		attributes.Set( "SsaoPass", 1 );
		commands.Blit( material );
		commands.SetRenderTarget( measured );
		attributes.Set( "SsaoInput", blurred.ColorTexture );
		attributes.Set( "SsaoPass", 2 );
		commands.Blit( material );
		commands.ClearRenderTarget();
		attributes.Set( "SsaoInput", measured.ColorTexture );
		attributes.Set( "SsaoPass", 3 );
		if ( Debug != 5 ) commands.Blit( material );
		commands.ReleaseRenderTarget( blurred );
		commands.ReleaseRenderTarget( measured );
		InsertCommandList( commands, Stage.AfterSkybox, 100, "Source ambient occlusion" );
	}
}
