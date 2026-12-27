// Military Conflict: Vietnam's sun shafts and haze: sunlight scattered by the air between the camera and the scene, except where the sun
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
float Mie < Attribute( "SunShaftMie" ); >; // anisotropy g of the phase function
float DrawDistance < Attribute( "SunShaftDistance" ); >;
float Samples < Attribute( "SunShaftSamples" ); >;

static const int MaxSteps = 64;
// The game stops marching below this
static const float MinTransmittance = 1e-9;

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
	// The game's depth ends at the draw distance, which bends far distances toward it
	float marchLength = 1 / ( 1 / distance + 1 / DrawDistance );
	// More samples make thicker haze, because the extinction grows with each one. So a map keeps its own count, and above MaxSteps each
	// step stands for several samples.
	int stride = (int)ceil( max( Samples, 1 ) / MaxSteps );
	int count = max( (int)Samples, 1 ) / stride;
	float stepLength = marchLength / count;
	// Interleaved gradient noise hides the steps
	float jitter = frac( 52.9829189 * frac( dot( i.position.xy, float2( 0.06711056, 0.00583715 ) ) ) );
	float light = 0;
	float transmittance = 1;
	[loop]
	for ( int s = 0; s < MaxSteps && s < count && transmittance >= MinTransmittance; s++ )
	{
		float depth = Extinction * ( s * stride + 0.5 * ( stride + 1 ) );
		transmittance *= exp( -depth * stepLength );
		float3 position = g_vCameraPositionWs.xyz + ray * ( ( s + jitter ) * stepLength );
		light += exp( -depth ) * ( 1 - exp( -2 * depth ) ) * SunVisibility( position, i.position.xy );
	}
	float phase = ( 1 - Mie * Mie ) / ( 4 * 3.14159265 * pow( 1 + Mie * Mie - 2 * Mie * dot( ray, ToSun ), 1.5 ) );
	float scattered = light * stepLength * Scattering * phase;
	// The game puts the shafts alone through a filmic curve
	float mapped = ( scattered * ( 0.15 * scattered + 0.05 ) + 0.004 ) / ( scattered * ( 0.15 * scattered + 0.5 ) + 0.06 );
	mapped = ( mapped - 0.0666667 ) * 2.221374;
	return float4( pow( max( mapped, 0 ), 0.4545455 ) * SunColor, 0 );
}
