// HEADER: Description = "Source 1 sprite glow";

#include "sbox/pass.slangh"
Mode( Forward );

#include "sbox/shared.slangh"
#include "sbox/classes/depth.slangh"

struct VertexInput
{
	#include "sbox/common_vertex_input.slangh"
};

struct PixelInput
{
	float4 Position : SV_Position;
	float2 UV : TEXCOORD0;
	float4 Color : COLOR0;
};

#if ( PROGRAM == VFX_PROGRAM_VS )
#include "sbox/instancing.slangh"

float2 g_vSize < Attribute( "GlowSize" ); >;
int g_nMode < Attribute( "GlowMode" ); >;
float4 g_vTint < Attribute( "GlowTint" ); >;
float g_flProxySize < Attribute( "GlowProxySize" ); Default( 0 ); >;

// Source's pixel visibility query: how much of a square reaching g_flProxySize to each side of the glow's center, facing the viewer,
// is in front of what is already drawn. A grid of depth taps over that square stands in for the query's pixels
float ProxyVisible( float3 center )
{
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

[shader( "vertex" )] PixelInput MainVs( VertexInput v )
{
	float3 center = mul( GetTransformMatrix( v.nInstanceTransformID ), float4( 0, 0, 0, 1 ) );
	float distance = max( length( center - g_vCameraPositionWs ), 1.0 );
	float radius = g_nMode == 9 ? 2400 : 1200;
	float fade = g_nMode == 0 ? g_vTint.a : saturate( radius * radius / (distance * distance) );
	float2 size = g_nMode == 3 ? g_vSize * (distance / 200) : g_vSize;

	PixelInput i;
	i.UV = v.vTexCoord;
	i.Position = Position3WsToPs( center );
	i.Position.xy += (i.UV - 0.5) * size * float2( g_matViewToProjection[0][0], -g_matViewToProjection[1][1] );
	// Test at the near edge of the halo so foreground objects mask it without slicing it at its source.
	float front = max( g_flNearPlane, i.Position.w - 0.5 * min( size.x, size.y ) );
	float4 depth = Position3VsToPs( float3( 0, 0, -front ) );
	i.Position.z = (depth.z / depth.w) * i.Position.w;
	i.Color = g_vTint;
	i.Color.rgb *= fade;
	if ( g_flProxySize > 0 ) i.Color.rgb *= ProxyVisible( center );
	return i;
}
#endif

#if ( PROGRAM == VFX_PROGRAM_PS )
BoolAttribute( translucent, true );
BoolAttribute( DoNotCastShadows, true );
RenderState( DepthEnable, true );
RenderState( DepthWriteEnable, false );
RenderState( CullMode, NONE );
RenderState( BlendEnable, true );
RenderState( SrcBlend, SRC_ALPHA );
RenderState( DstBlend, ONE );
Texture2D g_tColor < Attribute( "GlowTexture" ); SrgbRead( true ); >;

[shader( "pixel" )] float4 MainPs( PixelInput i ) : SV_Target0
{
	return g_tColor.Sample( g_sBilinearClamp, i.UV ) * i.Color;
}
#endif
