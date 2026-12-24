using Sandbox.Rendering;

namespace Source1;

/// <summary>
/// The haze of sunlight in the air that a light_environment with volumetrics draws over the scene. The defaults are those of the entity's
/// vol_* keys.
/// </summary>
[Title( "Source Sun Shafts" ), Category( "Source Engine" )]
public sealed class MapSunShafts : BasePostProcess<MapSunShafts>
{
	/// <summary>Color and intensity of the sun's light, as the map's lighting has it.</summary>
	[Property] public Vector3 SunColor { get; set; }
	/// <summary>Direction from the ground toward the sun.</summary>
	[Property] public Vector3 SunDirection { get; set; } = Vector3.Up;
	/// <summary>Brightness of the haze (vol_brightness).</summary>
	[Property] public float Brightness { get; set; } = 1;
	/// <summary>How much light the air swallows with each step away from the viewer (vol_extinction).</summary>
	[Property] public float Extinction { get; set; } = 0.005f;
	/// <summary>How much light the air scatters toward the viewer (vol_scattering).</summary>
	[Property] public float Scattering { get; set; } = 0.5f;
	/// <summary>How strongly the haze gathers around the sun: 0 is even in all directions, 1 only straight at the sun (vol_mie).</summary>
	[Property] public float Mie { get; set; } = 0.5f;
	/// <summary>The distance in inches that the haze is limited to (vol_drawdist).</summary>
	[Property] public float DrawDistance { get; set; } = 4096;
	/// <summary>How many steps each ray from the viewer takes through the air (vol_samples).</summary>
	[Property] public int Samples { get; set; } = 16;

	/// <summary>What the game multiplies the light of the shafts by, measured from pictures of the game.</summary>
	[Property] public float Strength { get; set; } = 4 / 255f;
	/// <summary>Multiplies the scattering.</summary>
	[Property] public float Density { get; set; } = 1;

	/// <summary>The most steps that the shader takes, however many are asked for.</summary>
	internal const int MaximumSamples = 64;

	static Material material;

	public override void Render()
	{
		material ??= Material.FromShader( "shaders/source1/mcv/sun_shafts.shader" );
		if ( !material.IsValid() || Brightness <= 0 || DrawDistance <= 0 ) return;
		Attributes.Set( "SunShaftColor", SunColor * (Brightness * Strength) );
		Attributes.Set( "SunShaftDirection", SunDirection );
		Attributes.Set( "SunShaftExtinction", Extinction );
		Attributes.Set( "SunShaftScattering", Scattering * Density );
		Attributes.Set( "SunShaftMie", Mie.Clamp( 0, 0.99f ) );
		Attributes.Set( "SunShaftDistance", DrawDistance );
		Attributes.Set( "SunShaftSamples", (float)Samples.Clamp( 1, MaximumSamples ) );
		Blit( BlitMode.Simple( material, Stage.BeforePostProcess, 100 ), "Source sun shafts" );
	}
}
