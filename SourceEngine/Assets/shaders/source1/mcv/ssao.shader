// Military Conflict: Vietnam's screen-space ambient occlusion (its mat_ssao_mode 2), drawn after the sky and before translucent things.
// The game also blends each frame into the last. For a still view that settles on what this measures in a single frame.
//	SsaoPass 0: measures occlusion from the depth, at half size
//	SsaoPass 1, 2: blur it vertically and horizontally
//	SsaoPass 3: upsamples it and darkens the scene by it, except for bright pixels
#include "sbox/pass.slangh"
#include "sbox/post/shared.slangh"
#include "sbox/classes/depth.slangh"

Mode( Default );
Mode( Forward );

RenderState( DepthEnable, false );
RenderState( DepthWriteEnable, false );
RenderState( BlendEnable, false );

Texture2D SsaoSceneColor < Attribute( "SsaoScene" ); SrgbRead( true ); >;
Texture2D SsaoOcclusion < Attribute( "SsaoInput" ); >;
SamplerState LinearClamp < Filter( BILINEAR ); AddressU( CLAMP ); AddressV( CLAMP ); >;
SamplerState PointClamp < Filter( POINT ); AddressU( CLAMP ); AddressV( CLAMP ); >;

int SsaoPass < Attribute( "SsaoPass" ); >;
float SsaoIntensity < Attribute( "SsaoIntensity" ); Default( 100 ); >;
float SsaoRadius < Attribute( "SsaoRadius" ); Default( 10 ); >;
float SsaoBias < Attribute( "SsaoBias" ); Default( 1 ); >;
float SsaoFalloff < Attribute( "SsaoFalloff" ); Default( 256 ); >;
float SsaoFogScale < Attribute( "SsaoFogScale" ); Default( 1 ); >;
// x: -start / (end - start), y: 1 / (end - start), z: maximum density
float3 SsaoFog < Attribute( "SsaoFog" ); >;
float SsaoInfluence < Attribute( "SsaoInfluence" ); Default( 10 ); >;
float SsaoBlurScale < Attribute( "SsaoBlurScale" ); Default( 0.8 ); >;
float SsaoExposure < Attribute( "SsaoExposure" ); Default( 1 ); >;
// Upsampling falls back from bilinear to the nearest depth when the four half-size depths differ from the pixel's by more than this in
// total, as a fraction of its depth
float SsaoUpsampleTolerance < Attribute( "SsaoUpsampleTolerance" ); Default( 0.04 ); >;
// Shows a stage instead of the scene. 1: occlusion, 2: half-size depth / 1000, 3: full-size depth / 1000, 4: the scene as read
int SsaoDebug < Attribute( "SsaoDebug" ); >;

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

// View depth in inches at a full-size uv
float ViewDepth( float2 uv )
{
	return Depth::GetLinear( clamp( floor( uv * g_vViewportSize ), 0, g_vViewportSize - 1 ) + 0.5 );
}

// The game measures in screen position times depth, which leaves the field of view out
float3 MeasurePosition( float2 uv, float z )
{
	return float3( ( 2 * uv - 1 ) * z, z );
}

float MeasureOcclusion( float2 uv )
{
	float2 texel = g_vInvViewportSize;
	float z = ViewDepth( uv );
	float3 p = MeasurePosition( uv, z );

	// The surface's slope, from the neighbors on the side where the depth changes more evenly
	float right1 = ViewDepth( uv + float2( texel.x, 0 ) ), right2 = ViewDepth( uv + float2( 2 * texel.x, 0 ) );
	float left1 = ViewDepth( uv - float2( texel.x, 0 ) ), left2 = ViewDepth( uv - float2( 2 * texel.x, 0 ) );
	float down1 = ViewDepth( uv + float2( 0, texel.y ) ), down2 = ViewDepth( uv + float2( 0, 2 * texel.y ) );
	float up1 = ViewDepth( uv - float2( 0, texel.y ) ), up2 = ViewDepth( uv - float2( 0, 2 * texel.y ) );
	float3 across = abs( 2 * right1 - right2 - z ) < abs( 2 * left1 - left2 - z )
		? MeasurePosition( uv + float2( texel.x, 0 ), right1 ) - p : p - MeasurePosition( uv - float2( texel.x, 0 ), left1 );
	float3 down = abs( 2 * down1 - down2 - z ) < abs( 2 * up1 - up2 - z )
		? MeasurePosition( uv + float2( 0, texel.y ), down1 ) - p : p - MeasurePosition( uv - float2( 0, texel.y ), up1 );
	float3 normal = normalize( cross( across, down ) );

	// Five taps on a spiral, which each pixel rotates by noise. The half turn is where the game's frames settle.
	float turn = frac( 43758.5469 * pow( uv.x, uv.y ) ) / texel.x + 0.5 * 6.28;
	float reach = SsaoRadius / z;
	static const float angles[5] = { 1.256, 3.768, 6.28, 8.792, 11.304 };
	static const float lengths[5] = { 0.1, 0.3, 0.5, 0.7, 0.9 };
	float sum = 0;
	[unroll]
	for ( int tap = 0; tap < 5; tap++ )
	{
		float angle = turn + angles[tap];
		float2 at = uv + float2( cos( angle ), sin( angle ) ) * ( reach * lengths[tap] );
		float3 v = MeasurePosition( at, ViewDepth( at ) ) - p;
		float squared = dot( v, v );
		sum += max( 0, ( dot( v, -normal ) - SsaoBias ) / sqrt( squared + 0.001 ) )
			* max( 0, 1 - squared / ( SsaoRadius * SsaoRadius ) );
	}
	float occlusion = pow( max( 0, 1 - sqrt( 0.6 * sum / pow( SsaoRadius, 4 ) ) ), SsaoIntensity );

	// Fades out by twice the falloff distance, and with the fog
	if ( z > SsaoFalloff )
		occlusion = min( lerp( occlusion, 1, ( z - SsaoFalloff ) / SsaoFalloff ), 1 );
	float2 pixel = clamp( floor( uv * g_vViewportSize ), 0, g_vViewportSize - 1 ) + 0.5;
	float distance = length( Depth::GetWorldPosition( pixel ) - g_vCameraPositionWs.xyz );
	float fog = min( saturate( distance * SsaoFog.y + SsaoFog.x ), SsaoFog.z );
	return lerp( occlusion, 1, pow( fog, SsaoFogScale ) );
}

float4 Blur( float2 uv, float2 axis )
{
	uint width, height, levels;
	SsaoOcclusion.GetDimensions( 0, width, height, levels );
	float2 step = axis / float2( width, height ) * SsaoBlurScale;
	float4 center = SsaoOcclusion.SampleLevel( PointClamp, uv, 0 );
	float total = 0, weight = 0;
	[unroll]
	for ( int k = -8; k <= 8; k++ )
	{
		float2 tap = SsaoOcclusion.SampleLevel( LinearClamp, uv + step * k, 0 ).xy;
		float difference = tap.y - center.y;
		float w = exp( -k * k / 40.5 - difference * difference );
		total += tap.x * w;
		weight += w;
	}
	return float4( total / weight, center.y, 0, 1 );
}

float4 Combine( float2 uv )
{
	uint width, height, levels;
	SsaoOcclusion.GetDimensions( 0, width, height, levels );
	float2 size = float2( width, height );
	float z = ViewDepth( uv );

	float2 base = floor( uv * size - 0.5 );
	float spread = 0, nearest = 1e30, occlusion = 1;
	[unroll]
	for ( int n = 0; n < 4; n++ )
	{
		float2 at = clamp( base + float2( n & 1, n >> 1 ), 0, size - 1 );
		float2 tap = SsaoOcclusion.Load( int3( at, 0 ) ).xy;
		float difference = abs( tap.y - z );
		spread += difference;
		if ( difference < nearest )
		{
			nearest = difference;
			occlusion = tap.x;
		}
	}
	if ( spread < SsaoUpsampleTolerance * z )
		occlusion = SsaoOcclusion.SampleLevel( LinearClamp, uv, 0 ).x;

	if ( SsaoDebug == 4 ) return SsaoSceneColor.SampleLevel( PointClamp, uv, 0 );
	if ( SsaoDebug == 1 ) return float4( occlusion.xxx, 1 );
	if ( SsaoDebug == 2 ) return float4( ( SsaoOcclusion.SampleLevel( PointClamp, uv, 0 ).y / 1000 ).xxx, 1 );
	if ( SsaoDebug == 3 ) return float4( ( z / 1000 ).xxx, 1 );

	// The game multiplies its 8-bit frame, which is exposed and gamma-encoded, so in linear terms the factor is shade^2.2. Bright pixels
	// are spared by influence * 0.1 * the squared length of that encoded color.
	float4 scene = SsaoSceneColor.SampleLevel( PointClamp, uv, 0 );
	float3 frame = SrgbLinearToGamma( max( scene.rgb * SsaoExposure, 0 ) );
	float shade = min( lerp( occlusion, 1, SsaoInfluence * 0.1 * dot( frame, frame ) ), 1 );
	return float4( scene.rgb * pow( shade, 2.2 ), scene.a );
}

[shader( "pixel" )]
float4 MainPs( PixelInput i ) : SV_Target0
{
	if ( SsaoPass == 0 )
		return float4( MeasureOcclusion( i.uv ), ViewDepth( i.uv ), 0, 1 );
	if ( SsaoPass == 1 )
		return Blur( i.uv, float2( 0, 1 ) );
	if ( SsaoPass == 2 )
		return Blur( i.uv, float2( 1, 0 ) );
	return Combine( i.uv );
}
