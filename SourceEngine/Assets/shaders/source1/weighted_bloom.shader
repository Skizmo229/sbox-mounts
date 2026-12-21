// Military Conflict: Vietnam's bloom. Light counts by its own brightness when it is gathered and again when it is added, so
// only bright light spreads. BloomPass 0 gathers the light, 1 adds it to the scene, 2 takes brightness samples for the exposure.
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
SamplerState PointClamp < Filter( POINT ); AddressU( CLAMP ); AddressV( CLAMP ); >;

int Pass < Attribute( "BloomPass" ); >;
float Exposure < Attribute( "BloomExposure" ); Default( 1 ); >;
float Scale < Attribute( "BloomScale" ); >;

static const int Levels = 5;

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

float3 Level( float2 uv, int level )
{
	uint width, height, levels;
	Gathered.GetDimensions( level, width, height, levels );
	float2 offset = 0.5 / float2( width, height );
	return 0.25 * ( Gathered.SampleLevel( LinearClamp, uv - offset, level ).rgb + Gathered.SampleLevel( LinearClamp, uv + offset, level ).rgb
		+ Gathered.SampleLevel( LinearClamp, uv + float2( offset.x, -offset.y ), level ).rgb
		+ Gathered.SampleLevel( LinearClamp, uv + float2( -offset.x, offset.y ), level ).rgb );
}

[shader( "pixel" )]
float4 MainPs( PixelInput i ) : SV_Target0
{
	if ( Pass == 2 )
	{
		// The game measures the middle of the screen
		float3 color = SceneColor.SampleLevel( PointClamp, 0.5 + ( i.uv - 0.5 ) * float2( 0.9, 0.85 ), 0 ).rgb;
		return float4( max( Brightness( color ), 0 ).xxx, 1 );
	}
	float4 scene = SceneColor.SampleLevel( LinearClamp, i.uv, 0 );
	if ( Pass == 0 )
	{
		float3 exposed = clamp( scene.rgb * Exposure, 0, 65000 );
		return float4( exposed * saturate( 0.5 * Brightness( exposed ) ), 1 );
	}
	float3 bloom = 0;
	for ( int level = 0; level < Levels; level++ )
		bloom += Level( i.uv, level );
	return float4( scene.rgb + bloom * ( Scale * saturate( 0.2 * Brightness( bloom ) ) / max( Exposure, 0.001 ) ), scene.a );
}
