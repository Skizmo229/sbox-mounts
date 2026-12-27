// Military Conflict: Vietnam's sun shafts: sunlight scattered by the air between the eye and the scene, less where the sun
// is shadowed. Added to the scene before exposure.
#include "sbox/pass.slangh"
#include "sbox/post/shared.slangh"
#include "sbox/classes/depth.slangh"
#include "sbox/shadows/directional_light_shadow.slangh"

Mode( Default );
Mode( Forward );

RenderState( DepthEnable, false );
RenderState( DepthWriteEnable, false );
RenderState( BlendEnable, true );
RenderState( SrcBlend, ONE );
RenderState( DstBlend, ONE );

float3 SunColor < Attribute( "SunShaftColor" ); >;
float3 ToSun < Attribute( "SunShaftDirection" ); >;
float Extinction < Attribute( "SunShaftExtinction" ); >;
float Scattering < Attribute( "SunShaftScattering" ); >;
float Mie < Attribute( "SunShaftMie" ); >;
float DrawDistance < Attribute( "SunShaftDistance" ); >;
float Samples < Attribute( "SunShaftSamples" ); >;

// However the settings arrive, the march ends
static const int MaximumSamples = 64;
// The game stops marching once the air has swallowed all but this much of what is behind it
static const float SmallestTransmittance = 1e-9;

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

float SunVisibility( float3 position, float2 pixel )
{
	if ( g_DirectionalLightCascadeCount == 0 )
		return 1;
	float3 offset = position - g_vHighPrecisionLightingOffsetWs.xyz;
	float3 lightSpace;
	int cascade = FindCascadeWithOffset( offset, lightSpace );
	return cascade < 0 ? 1 : DirectionalLightShadow::SampleCascadeWithOffset( cascade, offset, ToSun, pixel );
}

[shader( "pixel" )]
float4 MainPs( PixelInput i ) : SV_Target0
{
	float3 ray = Depth::GetWorldPosition( i.position.xy ) - g_vCameraPositionWs.xyz;
	float distance = max( length( ray ), 0.001 );
	ray /= distance;
	// The game's depth runs out at the draw distance, which bends far distances towards it
	float reach = 1 / ( 1 / distance + 1 / DrawDistance );
	// More samples make thicker haze, because the extinction grows with each one. So a map with more than the maximum keeps its count, and
	// each step here stands for several of its samples.
	int stride = (int)ceil( max( Samples, 1 ) / MaximumSamples );
	int count = max( (int)Samples, 1 ) / stride;
	float stepLength = reach / count;
	// Interleaved gradient noise hides the steps
	float start = frac( 52.9829189 * frac( dot( i.position.xy, float2( 0.06711056, 0.00583715 ) ) ) );
	float light = 0;
	float transmittance = 1;
	[loop]
	for ( int s = 0; s < MaximumSamples && s < count && transmittance >= SmallestTransmittance; s++ )
	{
		float depth = Extinction * ( s * stride + 0.5 * ( stride + 1 ) );
		transmittance *= exp( -depth * stepLength );
		float3 place = g_vCameraPositionWs.xyz + ray * ( ( s + start ) * stepLength );
		light += exp( -depth ) * ( 1 - exp( -2 * depth ) ) * SunVisibility( place, i.position.xy );
	}
	float phase = ( 1 - Mie * Mie ) / ( 4 * 3.14159265 * pow( 1 + Mie * Mie - 2 * Mie * dot( ray, ToSun ), 1.5 ) );
	float c = light * stepLength * Scattering * phase;
	// The game's own filmic curve on the shafts alone
	c = ( ( c * ( 0.15 * c + 0.05 ) + 0.004 ) / ( c * ( 0.15 * c + 0.5 ) + 0.06 ) - 0.0666667 ) * 2.221374;
	return float4( pow( max( c, 0 ), 0.4545455 ) * SunColor, 0 );
}
