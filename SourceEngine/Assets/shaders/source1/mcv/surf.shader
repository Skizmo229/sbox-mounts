// Military Conflict: Vietnam's surf, which its UnlitTwoTexture draws for a material with $beachfoam: two waves, half a cycle apart, that
// run up a beach and drain away. The texture holds the foam in red and two patterns that bend it in green and blue.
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

	// Seconds from one start of a wave to the next
	static const float Cycle = 16;

	static float Ease( float share )
	{
		return smoothstep( 0, 1, share );
	}

	// The foam of one wave: where its texture is, bent by the patterns, and how far along the beach it is shifted
	float Wave( float2 place, float shift, float time )
	{
		float phase = frac( time / Cycle );
		float stretch = 1 - 0.05 * sin( time );
		// It rushes in, and drains away slower
		float reach = 6.38377428 * pow( phase, 0.95 ) * ( 1 - phase ) * ( 1 - phase );
		float2 uv = stretch * place + float2( reach - 1, -0.1 * sin( 0.5 * time ) - shift );
		float strength = Ease( 5 * phase ) * Ease( 2.5 * ( 0.9 - phase ) );
		return saturate( SourceSample( Color, uv, ColorSampling ).r - 1 + strength );
	}

	float3 Foam( SurfaceInput i )
	{
		float3 pattern = SourceSample( Color, i.Uv, ColorSampling ).rgb;
		float2 place = i.Uv + 0.06 * pattern.g;
		float toEnd = place.y - 0.9;
		place.x *= 1 + 0.6 * ( pattern.b - 0.5 );
		float foam = Wave( place, 0, i.Time ) + Wave( place, 0.5, i.Time + Cycle / 2 );
		// It thins toward the land and toward both ends of the beach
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
		// Adding it multiplies the color by the alpha and adds the alpha too. The water reads the alpha of what lies behind it as depth, so
		// that must stay almost as it is, also where there is no foam.
		const float faint = 1.0 / 256;
		return float4( color / faint, faint );
#else
		return 0;
#endif
	}
}
