// The world behind a scope, out of focus while the eye is on the lens. ScopeBlurPass 0 gathers what lies past the gun at a quarter of
// the screen's size, 1 and 2 blur that across and down, once to a middling and once to the full width, and 3 lays those over the scene
// by each pixel's own distance.
#include "sbox/pass.slangh"
#include "sbox/post/shared.slangh"
#include "sbox/classes/depth.slangh"

Mode( Default );
Mode( Forward );

RenderState( DepthEnable, false );
RenderState( DepthWriteEnable, false );
RenderState( BlendEnable, false );

Texture2D ScopeBlurScene < Attribute( "ScopeBlurScene" ); >;
Texture2D ScopeBlurInput < Attribute( "ScopeBlurInput" ); >;
Texture2D ScopeBlurSlight < Attribute( "ScopeBlurSlight" ); >;
Texture2D ScopeBlurMiddling < Attribute( "ScopeBlurMiddling" ); >;
SamplerState LinearClamp < Filter( BILINEAR ); AddressU( CLAMP ); AddressV( CLAMP ); >;
SamplerState PointClamp < Filter( POINT ); AddressU( CLAMP ); AddressV( CLAMP ); >;

int ScopeBlurPass < Attribute( "ScopeBlurPass" ); >;
// The widest a point spreads from its middle, in pixels of a picture 1080 high
float ScopeBlurRadius < Attribute( "ScopeBlurRadius" ); >;
// The share of that which the middling picture has
float ScopeBlurMiddle < Attribute( "ScopeBlurMiddle" ); Default( 0.4 ); >;
// How far passes 1 and 2 spread it, as a standard deviation in the same pixels
float ScopeBlurDeviation < Attribute( "ScopeBlurDeviation" ); >;
// Where it starts to go soft, and how much further until it's as soft as it gets
float2 ScopeBlurFocus < Attribute( "ScopeBlurFocus" ); Default2( 60, 60 ); >;

// Samples either way of a pixel, and how many deviations out the last one lies
static const int Taps = 10;
static const float Reach = 2.5;

struct VertexInput
{
	float3 position : POSITION < Semantic( PosXyz ); >;
	float2 uv : TEXCOORD0 < Semantic( LowPrecisionUv ); >;
};

struct PixelInput
{
	float4 position : SV_Position;
	float2 uv : TEXCOORD0;
};

[shader( "vertex" )]
PixelInput MainVs( VertexInput i )
{
	PixelInput o;
	o.position = float4( i.position.xy, 0, 1 );
	o.uv = i.uv;
	return o;
}

// How far out of focus a full-size pixel is, from 0 to 1
float Softness( float2 pixel )
{
	float z = Depth::GetLinear( clamp( floor( pixel ), 0, g_vViewportSize - 1 ) + 0.5 );
	// Nothing was drawn there: the sky
	if ( !( z > 0 && z < 1000000 ) ) return 1;
	return saturate( ( z - ScopeBlurFocus.x ) / max( ScopeBlurFocus.y, 0.01 ) );
}

// Colour times its share, and the share: the gun and what is close by stay out of it, so they don't smear into the distance
float4 Gather( float2 uv )
{
	float2 middle = uv * g_vViewportSize;
	float4 sum = 0;
	[unroll]
	for ( int n = 0; n < 4; n++ )
	{
		float2 at = middle + float2( n & 1, n >> 1 ) * 2 - 1;
		float share = min( Softness( at - 0.5 ), Softness( at + 0.5 ) );
		float3 color = min( ScopeBlurScene.SampleLevel( LinearClamp, at * g_vInvViewportSize, 0 ).rgb, 65000 );
		sum += float4( color, 1 ) * share;
	}
	return sum / 4;
}

float4 Blur( float2 uv, float2 axis )
{
	uint width, height, levels;
	ScopeBlurInput.GetDimensions( 0, width, height, levels );
	float2 step = axis / float2( width, height ) * ( ScopeBlurDeviation * height / 1080 * Reach / Taps );
	float4 sum = 0;
	float weight = 0;
	[unroll]
	for ( int k = -Taps; k <= Taps; k++ )
	{
		float at = k * Reach / Taps;
		float w = exp( -0.5 * at * at );
		sum += ScopeBlurInput.SampleLevel( LinearClamp, uv + step * k, 0 ) * w;
		weight += w;
	}
	return sum / weight;
}

float3 Layer( Texture2D from, float2 uv, float3 otherwise )
{
	float4 layer = from.SampleLevel( LinearClamp, uv, 0 );
	return layer.a > 0.001 ? layer.rgb / layer.a : otherwise;
}

float4 Combine( PixelInput i )
{
	float softness = Softness( i.position.xy - g_vViewportOffset );
	float radius = softness * ScopeBlurRadius * g_vViewportSize.y / 1080;
	if ( radius <= 1 ) discard;
	float4 scene = ScopeBlurScene.SampleLevel( PointClamp, i.uv, 0 );
	float3 slight = Layer( ScopeBlurSlight, i.uv, scene.rgb );
	float3 middling = Layer( ScopeBlurMiddling, i.uv, slight );
	float3 full = Layer( ScopeBlurInput, i.uv, middling );
	// Two pictures mixed spread light as far as one in between would when they're weighed by the squares of their widths
	float squared = softness * softness, middle = ScopeBlurMiddle * ScopeBlurMiddle;
	float3 color = lerp( scene.rgb, slight, saturate( ( radius - 1 ) / 3 ) );
	color = lerp( color, middling, saturate( squared / middle ) );
	return float4( lerp( color, full, saturate( ( squared - middle ) / ( 1 - middle ) ) ), scene.a );
}

[shader( "pixel" )]
float4 MainPs( PixelInput i ) : SV_Target0
{
	if ( ScopeBlurPass == 0 )
		return Gather( i.uv );
	if ( ScopeBlurPass == 1 )
		return Blur( i.uv, float2( 1, 0 ) );
	if ( ScopeBlurPass == 2 )
		return Blur( i.uv, float2( 0, 1 ) );
	return Combine( i );
}
