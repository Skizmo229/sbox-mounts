#include "sbox/classes/depth.slangh"

float g_flProxySize < Attribute( "GlowProxySize" ); Default( 0 ); >;

// Source's pixel visibility query: how much of a square reaching g_flProxySize to each side of the glow's center, facing the viewer,
// is in front of what is already drawn. A grid of depth taps over that square stands in for the query's pixels.
// Without a size, nothing is tested
float ProxyVisible( float3 center )
{
	if ( g_flProxySize <= 0 ) return 1;
	float4 clip = Position3WsToPs( center );
	if ( clip.w <= g_flNearPlane ) return 0;
	float2 scale = g_flProxySize * float2( g_matViewToProjection[0][0], g_matViewToProjection[1][1] );
	float open = 0;
	[unroll] for ( int x = 0; x < 4; x++ )
	{
		[unroll] for ( int y = 0; y < 4; y++ )
		{
			float2 ndc = (clip.xy + (float2( x, y ) - 1.5) * 0.5 * scale) / clip.w;
			if ( any( abs( ndc ) > 1 ) ) continue;
			float2 pixel = float2( ndc.x * 0.5 + 0.5, 0.5 - ndc.y * 0.5 ) * g_vViewportSize + g_vViewportOffset;
			if ( Depth::Linearize( Depth::GetNormalized( pixel ), pixel ) >= clip.w - 0.1 ) open++;
		}
	}
	return open / 16;
}
