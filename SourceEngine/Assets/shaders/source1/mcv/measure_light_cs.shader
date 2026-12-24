// Military Conflict: Vietnam's exposure. Counts how bright the middle of the screen is, by powers of two, for MapBloom to read back.

#include "sbox/pass.slangh"

Mode( Default );

#include "sbox/system.slangh"

Texture2D SceneColor < Attribute( "BloomScene" ); >;
RWStructuredBuffer<uint> Counts < Attribute( "LightCounts" ); >;
SamplerState PointClamp < Filter( POINT ); AddressU( CLAMP ); AddressV( CLAMP ); >;

float2 Samples < Attribute( "LightSamples" ); >;
// The darkest and the brightest power of two that are told apart
float2 Range < Attribute( "LightRange" ); >;

[numthreads( 8, 8, 1 )]
void MainCs( uint2 id : SV_DispatchThreadID )
{
	uint buckets, stride;
	Counts.GetDimensions( buckets, stride );
	// The game measures the middle of the screen
	float2 uv = ( id + 0.5 ) / Samples;
	float light = dot( SceneColor.SampleLevel( PointClamp, 0.5 + ( uv - 0.5 ) * float2( 0.9, 0.85 ), 0 ).rgb, float3( 0.3, 0.59, 0.11 ) );
	float bucket = light > 0 ? ( log2( light ) - Range.x ) / ( Range.y - Range.x ) * buckets : 0;
	InterlockedAdd( Counts[(uint)clamp( bucket, 0, buckets - 1 )], 1 );
}
