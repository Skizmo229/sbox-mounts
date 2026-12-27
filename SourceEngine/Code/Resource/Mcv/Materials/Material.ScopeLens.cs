using System;

namespace Source1;

// The lens of a scope.
internal sealed partial class SourceMaterialBuilder
{
	/// <summary>
	/// CS:GO's Refract shader in its scope lens mode: the picture of <see cref="SourceGameMount.GetScopeRenderTarget"/> by the model's own
	/// UVs, darkened to the reticle by the alpha of the refract tint texture. The reflection in the glass isn't drawn.
	/// </summary>
	private Material CreateScopeLens( string name )
	{
		var material = CreateShaderMaterial( "shaders/source1/unlittwotexture.shader", name );
		material.Set( "g_tColor", Host.GetScopeRenderTarget() );
		material.Set( "g_tTexture2",
			parameters.String( "$refracttinttexture" ) is { Length: > 0 } reticle ? CreateReticleTexture( reticle ) : Texture.White );
		return material;
	}

	/// <summary>In gray, from the alpha of the refract tint texture.</summary>
	private Texture CreateReticleTexture( string path )
	{
		var name = $"source1/{Host.Ident}/{VmtFile.NormalizePath( path, ".vtf" )}.reticle";
		return Host.GetSourceTexture( path, contentRoot ).CreateConverted( name, tint =>
		{
			// The shader reads this texture as sRGB, but the tint's alpha is linear
			var linear = Math.Clamp( tint.w, 0, 1 );
			var srgb = linear <= 0.0031308f ? linear * 12.92f : 1.055f * MathF.Pow( linear, 1 / 2.4f ) - 0.055f;
			var gray = (byte)MathF.Round( srgb * 255 );
			return new( gray, gray, gray, 255 );
		} );
	}
}
