// Military Conflict: Vietnam's surf, for UnlitTwoTexture materials with $beachfoam: two waves, half a cycle apart, that run up a beach and
// drain away. The texture has the foam in red, and in green and blue two patterns that distort it.
import sbox.surface.v1;

#include "../source_surface.slangh"

[VertexLayout( VertexLayout.Common )]
public struct Surf : ISurface
{
	[Srgb] Texture2D Color;
	int ColorSampling;
	float3 SourceColorTint = 1;

	[Feature, Blend( BlendMode.Alpha )] bool Translucent;
	[Feature, Blend( BlendMode.Additive )] bool AdditiveBlend;

	static const float WavePeriod = 16; // seconds

	static float Ease( float t )
	{
		return smoothstep( 0, 1, t );
	}

	// The foam of one wave. shift: offset along the beach
	float Wave( float2 position, float shift, float time )
	{
		float phase = frac( time / WavePeriod );
		float stretch = 1 - 0.05 * sin( time );
		// The wave rushes in and drains away more slowly
		float reach = 6.38377428 * pow( phase, 0.95 ) * ( 1 - phase ) * ( 1 - phase );
		float2 uv = stretch * position + float2( reach - 1, -0.1 * sin( 0.5 * time ) - shift );
		float strength = Ease( 5 * phase ) * Ease( 2.5 * ( 0.9 - phase ) );
		return saturate( SourceSample( Color, uv, ColorSampling ).r - 1 + strength );
	}

	float3 Foam( SurfaceInput i )
	{
		float3 pattern = SourceSample( Color, i.Uv, ColorSampling ).rgb;
		float2 position = i.Uv + 0.06 * pattern.g;
		float toEnd = position.y - 0.9;
		position.x *= 1 + 0.6 * ( pattern.b - 0.5 );
		float foam = Wave( position, 0, i.Time ) + Wave( position, 0.5, i.Time + WavePeriod / 2 );
		// The foam thins toward the land and toward both ends of the beach
		foam *= ( 1 - i.Uv.x ) * max( 0.8 - toEnd * toEnd, 0 );
		return foam * SourceColorTint * i.VertexTint.rgb;
	}

	public void Evaluate( SurfaceInput i, inout SurfaceOutput o )
	{
		o.Albedo = Foam( i );
		o.Opacity = 1;
		o.Unlit = true;
		o.Additive = true;
	}

	public float4 Shade<L : ISurfaceLighting>( SurfaceInput i, L lighting, inout SurfaceOutput o )
	{
#if PROGRAM != VFX_PROGRAM_VS
		Evaluate( i, o );
		float3 color = o.Albedo;
		if ( lighting.FogEnabled() )
			color *= Fog::Transmittance( i.Position, i.ScreenPosition.xy );
		// Additive blending multiplies the color by the alpha, and adds the alpha too. The water in front reads that alpha as depth, so it
		// has to stay almost unchanged. Hence a tiny alpha and a color that makes up for it.
		const float alpha = 1.0 / 256;
		return float4( color / alpha, alpha );
#else
		return 0;
#endif
	}
}
