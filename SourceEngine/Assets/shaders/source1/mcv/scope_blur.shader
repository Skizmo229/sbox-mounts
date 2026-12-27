// Blurs the world around a scope while the player looks through the lens.
//	ScopeBlurPass 0: gathers what is out of focus, at a quarter of the screen's size
//	ScopeBlurPass 1, 2: blur that horizontally and vertically, once to a medium and once to the full width
//	ScopeBlurPass 3: blends those over the scene by each pixel's distance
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
// Largest radius of the blur, in pixels of a screen 1080 high
float ScopeBlurRadius < Attribute( "ScopeBlurRadius" ); >;
// Radius of the medium blur, as a fraction of that
float ScopeBlurMiddle < Attribute( "ScopeBlurMiddle" ); Default( 0.4 ); >;
// Standard deviation of passes 1 and 2, in the same pixels
float ScopeBlurDeviation < Attribute( "ScopeBlurDeviation" ); >;
// x: distance where the blur starts, y: how much farther until it is at its largest, in inches
float2 ScopeBlurFocus < Attribute( "ScopeBlurFocus" ); Default2( 60, 60 ); >;

static const int TapsPerSide = 10;
// The last tap is this many standard deviations from the pixel
static const float KernelExtent = 2.5;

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
	// The sky
	if ( !( z > 0 && z < 1000000 ) ) return 1;
	return saturate( ( z - ScopeBlurFocus.x ) / max( ScopeBlurFocus.y, 0.01 ) );
}

// Returns the color times its weight, and the weight. The gun and everything else in focus have none, so they don't smear into the
// distance.
float4 Gather( float2 uv )
{
	float2 center = uv * g_vViewportSize;
	float4 sum = 0;
	[unroll]
	for ( int n = 0; n < 4; n++ )
	{
		float2 at = center + float2( n & 1, n >> 1 ) * 2 - 1;
		float weight = min( Softness( at - 0.5 ), Softness( at + 0.5 ) );
		float3 color = min( ScopeBlurScene.SampleLevel( LinearClamp, at * g_vInvViewportSize, 0 ).rgb, 65000 );
		sum += float4( color, 1 ) * weight;
	}
	return sum / 4;
}

float4 Blur( float2 uv, float2 axis )
{
	uint width, height, levels;
	ScopeBlurInput.GetDimensions( 0, width, height, levels );
	float2 step = axis / float2( width, height ) * ( ScopeBlurDeviation * height / 1080 * KernelExtent / TapsPerSide );
	float4 sum = 0;
	float weight = 0;
	[unroll]
	for ( int k = -TapsPerSide; k <= TapsPerSide; k++ )
	{
		float deviations = k * KernelExtent / TapsPerSide;
		float w = exp( -0.5 * deviations * deviations );
		sum += ScopeBlurInput.SampleLevel( LinearClamp, uv + step * k, 0 ) * w;
		weight += w;
	}
	return sum / weight;
}

float3 SampleLayer( Texture2D from, float2 uv, float3 fallback )
{
	float4 layer = from.SampleLevel( LinearClamp, uv, 0 );
	return layer.a > 0.001 ? layer.rgb / layer.a : fallback;
}

float4 Combine( PixelInput i )
{
	float softness = Softness( i.position.xy - g_vViewportOffset );
	float radius = softness * ScopeBlurRadius * g_vViewportSize.y / 1080;
	if ( radius <= 1 ) discard;
	float4 scene = ScopeBlurScene.SampleLevel( PointClamp, i.uv, 0 );
	float3 slight = SampleLayer( ScopeBlurSlight, i.uv, scene.rgb );
	float3 medium = SampleLayer( ScopeBlurMiddling, i.uv, slight );
	float3 full = SampleLayer( ScopeBlurInput, i.uv, medium );
	// Variances add up, so mixing two blurs by the squares of their radii spreads light as far as a single blur in between
	float variance = softness * softness;
	float mediumVariance = ScopeBlurMiddle * ScopeBlurMiddle;
	float3 color = lerp( scene.rgb, slight, saturate( ( radius - 1 ) / 3 ) );
	color = lerp( color, medium, saturate( variance / mediumVariance ) );
	return float4( lerp( color, full, saturate( ( variance - mediumVariance ) / ( 1 - mediumVariance ) ) ), scene.a );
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
