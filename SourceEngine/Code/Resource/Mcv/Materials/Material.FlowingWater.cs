using System;

namespace Source1;

// Military Conflict: Vietnam's water, whose shader differs from the one that the other games share.
internal sealed partial class SourceMaterialBuilder
{
	const string SharedWaterShader = "shaders/source1/water.shader";
	const string FlowingWaterShader = "shaders/source1/mcv/water.shader";

	internal static bool IsWater( Material material ) => material.ShaderName is SharedWaterShader or FlowingWaterShader;

	/// <param name="aboveWater">Whether the surface is seen from above.</param>
	string SelectWaterShader( bool aboveWater ) => aboveWater && Host.DrawsFlowingWater ? FlowingWaterShader : SharedWaterShader;

	/// <summary>Sets up the ripples of a flow map. False if the material has none, or if its shader doesn't draw them.</summary>
	bool BindFlowMap( Material material, VmtParameters parameters )
	{
		if ( material.ShaderName != FlowingWaterShader || parameters.String( "$flowmap" ) is not { Length: > 0 } flow ) return false;
		LoadSurfaceTexture( flow, parameters.Integer( "$flowmapframe" ) ).Bind( material, "g_tSourceFlow" );
		if ( parameters.String( "$flow_noise_texture" ) is { Length: > 0 } noise )
			LoadSurfaceTexture( noise, 0 ).Bind( material, "g_tSourceFlowNoise" );
		material.Set( "g_flSourceHasFlow", true );
		material.Set( "g_vSourceFlowScale", new Vector4( ReadUvScale( "$flow_worlduvscale" ), ReadUvScale( "$flow_normaluvscale" ),
			parameters.Float( "$flow_bumpstrength", 1 ), parameters.Float( "$flow_noise_scale" ) ) );
		material.Set( "g_vSourceFlowTime", new Vector2( Math.Max( parameters.Float( "$flow_timeintervalinseconds", 1 ), 0.01f ),
			parameters.Float( "$flow_uvscrolldistance", 1 ) ) );
		return true;

		// The material says how large one repeat is
		float ReadUvScale( string size ) => parameters.Float( size, 1 ) is > 0 and var length ? 1 / length : 1;
	}

	/// <summary>
	/// Waves that roll onto a beach (UnlitTwoTexture with $beachfoam). Each color channel of the texture holds another pattern, so without
	/// a shader of its own the foam shows as patches of red, green and blue.
	/// </summary>
	Material CreateSurf( VmtParameters parameters, string resourceName )
	{
		var material = CreateShaderMaterial( "shaders/source1/mcv/surf.shader", resourceName );
		material.SetFeature( "F_TRANSLUCENT", 1 );
		material.SetFeature( "F_ADDITIVE_BLEND", 1 );
		LoadSurfaceTexture( parameters.String( "$basetexture" ), 0 ).Bind( material, "g_tColor" );
		var tint = parameters.Vector( "$color", Vector3.One ) * parameters.Vector( "$color2", Vector3.One );
		material.Set( "g_vSourceColorTint", ToLinear( tint, preserveHdr: true ) );
		return material;
	}
}
