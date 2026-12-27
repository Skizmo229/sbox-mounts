using System;

namespace Source1;

// The water of Military Conflict: Vietnam, whose shader differs from the one that the other games share.
internal sealed partial class SourceMaterialBuilder
{
	const string SharedWaterShader = "shaders/source1/water.shader", FlowingWaterShader = "shaders/source1/mcv/water.shader";

	/// <summary>Whether a material is drawn as water.</summary>
	internal static bool IsWater( Material material ) => material.ShaderName is SharedWaterShader or FlowingWaterShader;

	/// <summary>The shader for a surface of water that is seen from above or from below.</summary>
	string WaterShader( bool aboveWater ) => aboveWater && Host.HasFlowingWater ? FlowingWaterShader : SharedWaterShader;

	/// <summary>
	/// Sets up the ripples of a material with a flow map. False if it has none, or if its shader doesn't draw them.
	/// </summary>
	bool BindFlow( Material material, VmtParameters parameters )
	{
		if ( material.ShaderName != FlowingWaterShader || parameters.String( "$flowmap" ) is not { Length: > 0 } flow ) return false;
		LoadSurfaceTexture( flow, parameters.Integer( "$flowmapframe" ) ).Bind( material, "g_tSourceFlow" );
		if ( parameters.String( "$flow_noise_texture" ) is { Length: > 0 } noise )
			LoadSurfaceTexture( noise, 0 ).Bind( material, "g_tSourceFlowNoise" );
		material.Set( "g_flSourceHasFlow", true );
		material.Set( "g_vSourceFlowScale", new Vector4( Repeats( "$flow_worlduvscale" ), Repeats( "$flow_normaluvscale" ),
			parameters.Float( "$flow_bumpstrength", 1 ), parameters.Float( "$flow_noise_scale" ) ) );
		material.Set( "g_vSourceFlowTime", new Vector2( Math.Max( parameters.Float( "$flow_timeintervalinseconds", 1 ), 0.01f ),
			parameters.Float( "$flow_uvscrolldistance", 1 ) ) );
		return true;

		// The materials say how large one repeat is
		float Repeats( string size ) => parameters.Float( size, 1 ) is > 0 and var length ? 1 / length : 1;
	}

	/// <summary>
	/// The waves that roll onto a beach: a material of UnlitTwoTexture with $beachfoam. Without its own shader it shows as patches of red,
	/// green and blue, because its texture holds a different pattern in each of them.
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
