using System;

namespace Source1;

// The lens of a scope.
internal sealed partial class SourceMaterialBuilder
{
	/// <summary>
	/// Makes a material for CS:GO's Refract shader in its scope lens mode. The lens shows the picture that the scope draws
	/// (<see cref="SourceGameMount.GetScopeRenderTarget"/>) by the model's own UVs, and the alpha of the refract tint texture darkens it to
	/// the reticle. The reflection in the glass isn't drawn.
	/// </summary>
	private Material CreateScopeLens( string name )
	{
		var material = CreateShaderMaterial( "shaders/source1/unlittwotexture.shader", name );
		material.Set( "g_tColor", Host.GetScopeRenderTarget() );
		material.Set( "g_tTexture2",
			parameters.String( "$refracttinttexture" ) is { Length: > 0 } reticle ? Reticle( reticle ) : Texture.White );
		return material;
	}

	/// <summary>A gray picture of the reticle, from the alpha of the refract tint texture.</summary>
	private Texture Reticle( string path )
	{
		var vtf = Host.GetSourceTexture( path, contentRoot ).ReadFrame( 0 );
		var pixels = vtf.ReadRgbaPixels( 0, (0, 0, vtf.Header.Width, vtf.Header.Height) );
		var rgba = new byte[pixels.Length * 4];
		for ( var i = 0; i < pixels.Length; i++ )
		{
			// The shader reads this texture as sRGB, but the tint's alpha is linear.
			var light = Math.Clamp( pixels[i].w, 0, 1 );
			var shade = light <= 0.0031308f ? light * 12.92f : 1.055f * MathF.Pow( light, 1 / 2.4f ) - 0.055f;
			rgba[i * 4] = rgba[i * 4 + 1] = rgba[i * 4 + 2] = (byte)MathF.Round( shade * 255 );
			rgba[i * 4 + 3] = 255;
		}
		return Texture.Create( vtf.Header.Width, vtf.Header.Height )
			.WithName( $"source1/{Host.Ident}/{VmtFile.NormalizePath( path, ".vtf" )}.reticle" )
			.WithData( rgba ).WithMips().Finish();
	}
}
