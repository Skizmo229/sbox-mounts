using System;
using Sandbox.Rendering;

namespace Source1;

/// <summary>Sunlight scattered by the air, for a light_environment with volumetrics. The defaults are those of its vol_* keys.</summary>
[Title( "Source Map Sun Shafts" ), Category( "Source Engine" )]
public sealed class MapSunShafts : BasePostProcess<MapSunShafts>
{
	/// <summary>Color and intensity, as in the map's lighting.</summary>
	[Property] public Vector3 SunColor { get; set; }
	/// <summary>Toward the sun.</summary>
	[Property] public Vector3 SunDirection { get; set; } = Vector3.Up;
	/// <summary>Brightness of the haze (vol_brightness).</summary>
	[Property] public float Brightness { get; set; } = 1;
	/// <summary>How much light the air absorbs with each step away from the viewer (vol_extinction).</summary>
	[Property] public float Extinction { get; set; } = 0.005f;
	/// <summary>How much light the air scatters toward the viewer (vol_scattering).</summary>
	[Property] public float Scattering { get; set; } = 0.5f;
	/// <summary>Anisotropy of the scattering: 0 is even in all directions, 1 only straight at the sun (vol_mie).</summary>
	[Property] public float Mie { get; set; } = 0.5f;
	/// <summary>Distance in inches where the haze ends (vol_drawdist).</summary>
	[Property] public float DrawDistance { get; set; } = 4096;
	/// <summary>Steps of each ray from the viewer (vol_samples). More of them also make the haze thicker.</summary>
	[Property] public int Samples { get; set; } = 16;

	/// <summary>Scales the color. The game's shaders get three times the sun's light, and the one for shafts divides by 255.</summary>
	[Property] public float SunColorScale { get; set; } = 3 / 255f;
	/// <summary>Scales <see cref="Scattering"/>.</summary>
	[Property] public float ScatteringScale { get; set; } = 1;

	static Material _material;

	public override void Render()
	{
		_material ??= Material.FromShader( "shaders/source1/mcv/sun_shafts.shader" );
		if ( !_material.IsValid() || Brightness <= 0 || DrawDistance <= 0 ) return;
		Attributes.Set( "SunShaftColor", SunColor * (Brightness * SunColorScale) );
		Attributes.Set( "SunShaftDirection", SunDirection );
		Attributes.Set( "SunShaftExtinction", Extinction );
		Attributes.Set( "SunShaftScattering", Scattering * ScatteringScale );
		Attributes.Set( "SunShaftMie", Mie.Clamp( 0, 0.99f ) );
		Attributes.Set( "SunShaftDistance", DrawDistance );
		Attributes.Set( "SunShaftSamples", (float)Math.Max( Samples, 1 ) );
		Blit( BlitMode.Simple( _material, Stage.BeforePostProcess, 100 ), "Source sun shafts" );
	}
}
