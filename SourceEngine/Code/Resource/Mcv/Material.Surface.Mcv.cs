using System;

namespace Source1;

internal sealed partial class SourceMaterialBuilder
{
	const string TreeSwayShader = "mcv/vertexlitgeneric_treesway";

	/// <summary>Military Conflict: Vietnam's tree sway moves the vertices of leaves, rice and flags in world space.</summary>
	private bool HasTreeSway( string shader, in VmtParameters parameters ) =>
		Host.HasTreeSway && shader == "vertexlitgeneric" && parameters.Boolean( "$treeswayenabled" );

	private static void SetTreeSway( Material material, in VmtParameters parameters, SurfaceTexture mask )
	{
		// VertexLitGeneric's defaults. The wind mask factor is lerp(1, the cl_tree_sway_dir direction, $treeswaywindmaskscale), and nothing sets
		// that direction, so 1 - the scale on every axis. Without an intensity mask the shader reads white
		material.Set( "g_vSourceTreeSway", new Vector4( parameters.Float( "$treeswayspeedphaselow", 2 ), parameters.Float( "$treeswayspeedphasehigh", 3 ),
			parameters.Float( "$treeswaystrengthphaselow", 2 ), parameters.Float( "$treeswaystrengthphasehigh", 0.3f ) ) );
		material.Set( "g_vSourceTreeSwayNoise", new Vector2( parameters.Float( "$treeswaynoisescalephaselow", 0.00005f ),
			parameters.Float( "$treeswaynoisescalephasehigh", 0.001f ) ) );
		material.Set( "g_vSourceTreeSwayWind", Vector3.One * (1 - parameters.Float( "$treeswaywindmaskscale", 0.7f )) );
		if ( mask is not null ) mask.Bind( material, "g_tSourceTreeSwayMask" );
		else material.Set( "g_tSourceTreeSwayMask", Texture.White );
	}

	/// <summary>CS:GO's LightmappedGeneric phong. $phong_nocsm aims it at a light the engine picks, which this mount doesn't know.</summary>
	/// <returns>Whether the material has it.</returns>
	private bool SetWorldPhong( Material material, string shader, VmtParameters parameters )
	{
		if ( !Host.HasWorldPhong || shader is not ("lightmappedgeneric" or "worldvertextransition")
			|| !parameters.Boolean( "$phong" ) || parameters.Boolean( "$phong_nocsm" ) ) return false;
		var mask = parameters.Pair( "$phongmaskcontrastbrightness", new Vector2( 1, 0 ) );
		var mask2 = parameters.Pair( "$phongmaskcontrastbrightness2", new Vector2( 1, 0 ) );
		material.Set( "g_flSourceWorldPhong", true );
		material.Set( "g_vSourceWorldPhongExponent", new Vector4( parameters.Float( "$phongexponent", 5 ), parameters.Float( "$phongbasetint" ),
			parameters.Float( "$phongexponent2", 5 ), parameters.Float( "$phongbasetint2" ) ) );
		material.Set( "g_vSourceWorldPhongMask", new Vector4( mask.x, mask.y, mask2.x, mask2.y ) );
		material.Set( "g_vSourceWorldPhongAmount", PhongAmount( "$phongamount" ) );
		material.Set( "g_vSourceWorldPhongAmount2", PhongAmount( "$phongamount2" ) );
		return true;

		// Tint and amount of a layer's highlight; .a scales its diffuse light
		Vector4 PhongAmount( string key )
		{
			var value = parameters.Components( key );
			return new Vector4( value.Length > 0 ? value[0] : 1, value.Length > 1 ? value[1] : 1, value.Length > 2 ? value[2] : 1, value.Length > 3 ? value[3] : 1 );
		}
	}

	private float AlphaTestReference( in VmtParameters parameters )
	{
		var reference = Math.Clamp( parameters.Float( "$alphatestreference", 0.5f ), 0, 1 );
		return reference == 0 && Host.ZeroAlphaReferenceIsDefault ? 0.5f : reference;
	}
}
