using Sandbox.Rendering;

namespace Source1;

/// <summary>The haze of sunlight in the air that a light_environment with volumetrics draws over the scene.</summary>
[Title( "Source Sun Shafts" ), Category( "Source Engine" )]
public sealed class MapSunShafts : BasePostProcess<MapSunShafts>
{
	/// <summary>The sun's light, as the map bakes it.</summary>
	[Property] public Vector3 SunColor { get; set; }
	/// <summary>Towards the sun.</summary>
	[Property] public Vector3 SunDirection { get; set; } = Vector3.Up;
	[Property] public float Brightness { get; set; } = 1;
	[Property] public float Extinction { get; set; } = 0.005f;
	[Property] public float Scattering { get; set; } = 0.5f;
	[Property] public float Mie { get; set; } = 0.5f;
	[Property] public float DrawDistance { get; set; } = 4096;
	[Property] public int Samples { get; set; } = 16;

	/// <summary>The game scales the shafts' light by this, measured from its pictures.</summary>
	[Property] public float Strength { get; set; } = 4 / 255f;
	[Property] public float Density { get; set; } = 1;

	/// <summary>The shader marches no further than this.</summary>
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
