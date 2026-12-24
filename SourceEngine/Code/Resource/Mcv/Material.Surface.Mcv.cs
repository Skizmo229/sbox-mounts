using System;

namespace Source1;

// What surface materials can have on some mounts: leaves that sway, a highlight of the sun on map surfaces, Source's default cutoff,
// CS:GO's second tint, and the engine's own white texture.
internal sealed partial class SourceMaterialBuilder
{
	const string TreeSwayShader = "mcv/vertexlitgeneric_treesway";

	/// <summary>Whether a material moves its vertices in the wind, as Military Conflict: Vietnam's leaves, rice and flags do.</summary>
	private bool HasTreeSway( string shader, in VmtParameters parameters ) =>
		Host.HasTreeSway && shader == "vertexlitgeneric" && parameters.Boolean( "$treeswayenabled" );

	/// <summary>Sets the inputs for swaying in the wind. The defaults are VertexLitGeneric's own.</summary>
	/// <param name="material">The material, with <see cref="TreeSwayShader"/>.</param>
	/// <param name="parameters">The parameters of the game's material.</param>
	/// <param name="mask">The texture of $treeswayintensitymask, or null for the same strength everywhere.</param>
	private static void SetTreeSway( Material material, in VmtParameters parameters, SurfaceTexture mask )
	{
		material.Set( "g_vSourceTreeSway", new Vector4(
			parameters.Float( "$treeswayspeedphaselow", 2 ), parameters.Float( "$treeswayspeedphasehigh", 3 ),
			parameters.Float( "$treeswaystrengthphaselow", 2 ), parameters.Float( "$treeswaystrengthphasehigh", 0.3f ) ) );
		material.Set( "g_vSourceTreeSwayNoise", new Vector2(
			parameters.Float( "$treeswaynoisescalephaselow", 0.00005f ), parameters.Float( "$treeswaynoisescalephasehigh", 0.001f ) ) );
		// The game's factor is lerp( 1, the direction in cl_tree_sway_dir, $treeswaywindmaskscale ). Nothing sets that direction, so the
		// factor is 1 minus the scale on every axis.
		material.Set( "g_vSourceTreeSwayWind", Vector3.One * (1 - parameters.Float( "$treeswaywindmaskscale", 0.7f )) );
		if ( mask is not null ) mask.Bind( material, "g_tSourceTreeSwayMask" );
		else material.Set( "g_tSourceTreeSwayMask", Texture.White );
	}

	/// <summary>
	/// Sets the inputs for the sun highlight ($phong) of CS:GO's LightmappedGeneric. A material with $phong_nocsm doesn't get one, because
	/// its highlight comes from a light that the game's engine picks, and this mount doesn't know which.
	/// </summary>
	/// <returns>Whether the material has the highlight.</returns>
	private bool SetWorldPhong( Material material, string shader, VmtParameters parameters )
	{
		if ( !Host.HasWorldPhong || shader is not ("lightmappedgeneric" or "worldvertextransition")
			|| !parameters.Boolean( "$phong" ) || parameters.Boolean( "$phong_nocsm" ) ) return false;
		var mask = parameters.Pair( "$phongmaskcontrastbrightness", new Vector2( 1, 0 ) );
		var mask2 = parameters.Pair( "$phongmaskcontrastbrightness2", new Vector2( 1, 0 ) );
		material.Set( "g_flSourceWorldPhong", true );
		material.Set( "g_vSourceWorldPhongExponent", new Vector4(
			parameters.Float( "$phongexponent", 5 ), parameters.Float( "$phongbasetint" ),
			parameters.Float( "$phongexponent2", 5 ), parameters.Float( "$phongbasetint2" ) ) );
		material.Set( "g_vSourceWorldPhongMask", new Vector4( mask.x, mask.y, mask2.x, mask2.y ) );
		material.Set( "g_vSourceWorldPhongAmount", PhongAmount( "$phongamount" ) );
		material.Set( "g_vSourceWorldPhongAmount2", PhongAmount( "$phongamount2" ) );
		return true;

		// Tint and strength of one texture layer's highlight. The fourth number scales the layer's diffuse light
		Vector4 PhongAmount( string key )
		{
			var value = parameters.Components( key );
			return new Vector4(
				value.Length > 0 ? value[0] : 1,
				value.Length > 1 ? value[1] : 1,
				value.Length > 2 ? value[2] : 1,
				value.Length > 3 ? value[3] : 1 );
		}
	}

	/// <summary>The opacity below which a texel of a cutout material isn't drawn ($alphatestreference).</summary>
	private float AlphaTestReference( in VmtParameters parameters )
	{
		var reference = Math.Clamp( parameters.Float( "$alphatestreference", 0.5f ), 0, 1 );
		return reference == 0 && Host.ZeroAlphaReferenceIsDefault ? 0.5f : reference;
	}

	/// <summary>The tint of $srgbtint, which CS:GO's shaders use together with $color, or white.</summary>
	private Vector3 SrgbTint( in VmtParameters parameters ) =>
		Host.HasSrgbTint ? parameters.Vector( "$srgbtint", Vector3.One ) : Vector3.One;

	/// <summary>
	/// Whether a texture is the plain white one that Source's engine makes itself, so that the game has no file for it. Camp's distant sea
	/// uses it, with a tint.
	/// </summary>
	/// <param name="path">The full path of the texture.</param>
	private bool IsBuiltInWhite( string path ) =>
		Host.HasWhiteTexture && path == "materials/white.vtf" && Host.GetContentPath( path, contentRoot ) is null;

	private static SurfaceTexture PlainWhite() =>
		new( Texture.White, new VtfHeader { Width = 1, Height = 1, Frames = 1, HiResFormat = VtfFormat.RGB888 } );
}
