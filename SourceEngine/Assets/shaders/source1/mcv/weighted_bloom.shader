// Military Conflict: Vietnam's bloom. Light is weighted by its own brightness when it is gathered and again when it is added, so only
// bright light spreads.
//	BloomPass 0: gathers the light, whose mip levels are the blur
//	BloomPass 1: adds it to the scene
#include "sbox/pass.slangh"
#include "sbox/post/shared.slangh"

Mode( Default );
Mode( Forward );

RenderState( DepthEnable, false );
RenderState( DepthWriteEnable, false );
RenderState( BlendEnable, false );

Texture2D SceneColor < Attribute( "BloomScene" ); >;
Texture2D Gathered < Attribute( "BloomGathered" ); >;
SamplerState LinearClamp < Filter( BILINEAR ); AddressU( CLAMP ); AddressV( CLAMP ); >;

int Pass < Attribute( "BloomPass" ); >;
float Exposure < Attribute( "BloomExposure" ); Default( 1 ); >;
float Scale < Attribute( "BloomScale" ); >;

static const int MipLevels = 5;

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

float Brightness( float3 color )
{
	return dot( color, float3( 0.3, 0.59, 0.11 ) );
}

// Four bilinear taps, which smooth the low mip levels
float3 SampleMip( float2 uv, int level )
{
	uint width, height, levels;
	Gathered.GetDimensions( level, width, height, levels );
	float2 offset = 0.5 / float2( width, height );
	return 0.25 * ( Gathered.SampleLevel( LinearClamp, uv - offset, level ).rgb
		+ Gathered.SampleLevel( LinearClamp, uv + offset, level ).rgb
		+ Gathered.SampleLevel( LinearClamp, uv + float2( offset.x, -offset.y ), level ).rgb
		+ Gathered.SampleLevel( LinearClamp, uv + float2( -offset.x, offset.y ), level ).rgb );
}

[shader( "pixel" )]
float4 MainPs( PixelInput i ) : SV_Target0
{
	float4 scene = SceneColor.SampleLevel( LinearClamp, i.uv, 0 );
	if ( Pass == 0 )
	{
		float3 exposed = clamp( scene.rgb * Exposure, 0, 65000 );
		return float4( exposed * saturate( 0.5 * Brightness( exposed ) ), 1 );
	}
	float3 bloom = 0;
	for ( int level = 0; level < MipLevels; level++ )
		bloom += SampleMip( i.uv, level );
	return float4( scene.rgb + bloom * ( Scale * saturate( 0.2 * Brightness( bloom ) ) / max( Exposure, 0.001 ) ), scene.a );
}
