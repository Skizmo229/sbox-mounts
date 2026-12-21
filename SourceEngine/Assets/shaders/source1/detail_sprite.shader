// Source's detail sprites, such as grass: alpha-tested cards drawn in their baked light, with a light sway.
import sbox.surface.v1;

#include "sbox/system.slangh"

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
	float AlphaReference = 0.5;

	public SurfaceVertex BuildVertex( VertexInput v, VertexStageInput s, out Varyings values )
	{
		values = {};
		float3 rise = mul( (float3x3)s.ObjectToWorld, v.Rise );
		float3 corner = mul( s.ObjectToWorld, float4( v.Position, 1 ) );
		float3 foot = corner - rise;
		float3 origin = foot - mul( (float3x3)s.ObjectToWorld, v.Right.xyz * v.Right.w );
		// A card right at the camera sinks into the ground, so that it doesn't cover the view
		rise *= smoothstep( 20, 60, distance( origin, s.Camera ) );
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

	public void Evaluate( SurfaceInput i, inout SurfaceOutput o )
	{
		float4 texel = i.Sample( Color, i.Uv );
		o.Albedo = texel.rgb * SrgbGammaToLinear( i.VertexTint.rgb );
		o.Opacity = texel.a;
		o.AlphaTestReference = AlphaReference;
		o.Unlit = true;
	}
}
