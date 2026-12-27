// Source's detail sprites, such as grass: alpha-tested cards drawn in their baked light and the live sun, with a light sway.
import sbox.surface.v1;

#include "sbox/system.slangh"
#include "sbox/math.slangh"
#include "sbox/shadows/directional_light_shadow.slangh"
#include "baked_sun.slangh"

public struct DetailSpriteVertex
{
	float3 Position : POSITION;
	float3 Rise : NORMAL;   // from the foot of the card to this corner
	float4 Right : TANGENT; // the card's right, and how far along it this corner's foot is from the card's origin
	float4 Light : COLOR0;  // sRGB
	float2 Uv : TEXCOORD0;
}

[Features( FeatureSet.None ), AlphaTest, TwoSided]
public struct DetailSprite : ISurface
{
	typealias VertexInput = DetailSpriteVertex;
	typealias Varyings = NoVaryings;

	[Srgb, Opacity] Texture2D Color;
	[Sampler( Filter.Anisotropic, Address.Wrap )] SamplerState CardFilter;
	float AlphaReference = 0.7;
	float3 LiveSun; // what the live sun adds, linear

	public SurfaceVertex BuildVertex( VertexInput v, VertexStageInput s, out Varyings values )
	{
		values = {};
		float3 rise = mul( (float3x3)s.ObjectToWorld, v.Rise );
		float3 corner = mul( s.ObjectToWorld, float4( v.Position, 1 ) );
		float3 foot = corner - rise;
		float3 origin = foot - mul( (float3x3)s.ObjectToWorld, v.Right.xyz * v.Right.w );
		// Cards far away are a bit larger, and one right at the camera sinks into the ground, so that it doesn't cover the view
		float away = distance( origin, s.Camera );
		float size = 0.95 + 0.2 * smoothstep( 1000, 3000, away );
		foot = origin + ( foot - origin ) * size;
		rise *= size * smoothstep( 20, 60, away );
		// The game's grass sway (CS:GO's grass shader): the card's top bends along its own right by a wave over the card's origin,
		// and ripples a little on all three axes by a slower wave over the corner's own place. h is the corner's height on the card.
		float h = length( rise ) * ( rise.z < 0 ? -1 : 1 );
		float3 right = normalize( mul( (float3x3)s.ObjectToWorld, v.Right.xyz ) );
		float bend = 0.016 * h * ( sin( origin.x + s.Time ) + sin( origin.y + 2 * s.Time ) );
		float ripple = 0.004 * h * ( sin( 1.5 * s.Time + 0.003 * corner.y ) + sin( s.Time + 0.005 * corner.x ) );
		SurfaceVertex o = {};
		o.Position = foot + rise + right * bend + ripple;
		o.Uv = v.Uv;
		o.VertexTint = v.Light;
		return o;
	}

	// The card's picture, half a size sharper than usual
	float4 Texel( SurfaceInput i )
	{
#if PROGRAM != VFX_PROGRAM_VS
		return Color.SampleBias( CardFilter, i.Uv, -0.5 ); // cl_grass_mip_bias
#else
		return i.Sample( Color, i.Uv );
#endif
	}

	public void Evaluate( SurfaceInput i, inout SurfaceOutput o )
	{
		float4 texel = Texel( i );
		o.Albedo = texel.rgb * SrgbGammaToLinear( i.VertexTint.rgb );
		o.Opacity = texel.a;
		o.AlphaTestReference = AlphaReference;
		o.Unlit = true;
	}

	// The game's grass shader: a card in baked sunlight gets some of the live sun on top, and half of its light in a live shadow. A card
	// that is in the shade anyway keeps its baked light.
	float3 LightOf( SurfaceInput i )
	{
		float3 baked = SrgbGammaToLinear( i.VertexTint.rgb );
#if PROGRAM != VFX_PROGRAM_VS
		if ( i.Skybox || g_DirectionalLightCascadeCount == 0 || all( LiveSun == 0 ) )
			return baked;
		float shade = smoothstep( 0, 1, ( 0.75 - dot( i.VertexTint.rgb, float3( 0.3, 0.59, 0.11 ) ) ) * 10 );
		if ( shade >= 1 )
			return baked;
		float sun = SourceSunVisibility( i.Position, i.ScreenPosition );
		return lerp( ( baked + LiveSun * sun ) * lerp( 0.5, 1, sun ), baked, shade );
#else
		return baked;
#endif
	}

	public float4 Shade<L : ISurfaceLighting>( SurfaceInput i, L lighting, inout SurfaceOutput o )
	{
		Evaluate( i, o );
		float3 color = Texel( i ).rgb * LightOf( i );
		return float4( lighting.FogEnabled() ? lighting.Fog( color ) : color, o.Opacity );
	}
}
