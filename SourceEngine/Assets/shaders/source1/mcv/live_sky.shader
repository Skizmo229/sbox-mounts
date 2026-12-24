// HEADER: Description = "Military Conflict: Vietnam live sky: its Hosek-Wilkie sky, sun, moon and stars under the volumetric clouds";

#include "sbox/pass.slangh"

Mode( Forward );

#include "sbox/system.slangh"
#include "sbox/shading.slangh"

struct VS_INPUT
{
	float3 position : POSITION < Semantic( PosXyz ); >;
};
struct PixelInput
{
	float4 position : SV_Position;
	float3 direction : TEXCOORD0;
};
#if ( PROGRAM == VFX_PROGRAM_VS )
[shader( "vertex" )] PixelInput MainVs( VS_INPUT v )
{
	PixelInput i;
	i.direction = v.position;
	i.position = Position3WsToPs( g_vCameraPositionWs + v.position * (g_flNearPlane + g_flFarPlane) );
	return i;
}

#endif // VS

#if ( PROGRAM == VFX_PROGRAM_PS )

BoolAttribute( sky, true );
RenderState( CullMode, NONE );
RenderState( DepthWriteEnable, false );
RenderState( DepthEnable, true );
RenderState( DepthFunc, GREATER_EQUAL );

// The game's constant registers for its sky pass, named after them
float3 SunDirection < Default3( 0, 0, 1 ); >;      // c0: toward the sun
float3 SunColor < Default3( 1, 1, 1 ); >;          // c1
float4 SkyTint < Default4( 1, 1, 1, 1 ); >;        // c2: tint, brightness
float3 HosekA < Default3( 0, 0, 0 ); >;            // c3 to c11, one value a color channel
float3 HosekB < Default3( 0, 0, 0 ); >;
float3 HosekC < Default3( 0, 0, 0 ); >;
float3 HosekD < Default3( 0, 0, 0 ); >;
float3 HosekE < Default3( 0, 0, 0 ); >;
float3 HosekF < Default3( 0, 0, 0 ); >;
float3 HosekG < Default3( 0, 0, 0 ); >;
float3 HosekH < Default3( 0, 0, 0 ); >;
float3 HosekI < Default3( 0, 0, 0 ); >;
float3 HosekZ < Default3( 0, 0, 0 ); >;            // c12
float4 SkyParams < Default4( 0, 1, 1, 0 ); >;      // c13: moon radius, turbidity, the cosine of the sun's radius, star turn
float3 StarsTint < Default3( 1, 1, 1 ); >;         // c14
float3 StarsPosition < Default3( 0, 0, 0 ); >;     // c15
float4 MoonAngles < Default4( 0, 0, 0, 0 ); >;     // c16: its turns, and whether there is one
float3 MoonLight < Default3( 0, 0, 1 ); >;         // c17: toward its light, seen from its front
float4 Haze < Default4( 0, 0, 0, 0 ); >;           // c20: fog color, exponent; none at 0
float CloudBrightness < Default( 1 ); >;           // the combine pass's c5
float CloudsOn < Default( 0 ); >;

CreateInputTexture2D( StarsTexture, Srgb, 8, "None", "_stars", "Sky", Default4( 0, 0, 0, 1 ) );
Texture2D g_tStars < Channel( RGBA, Box( StarsTexture ), Srgb ); OutputFormat( RGBA8888 ); SrgbRead( true ); >;
CreateInputTexture2D( MoonTexture, Srgb, 8, "None", "_moon", "Sky", Default4( 1, 1, 1, 1 ) );
Texture2D g_tMoon < Channel( RGBA, Box( MoonTexture ), Srgb ); OutputFormat( RGBA8888 ); SrgbRead( true ); >;
CreateInputTexture2D( CloudDomeTexture, Linear, 8, "None", "_clouds", "Sky", Default4( 0, 0, 0, 0 ) );
Texture2D g_tCloudDome < Channel( RGBA, Box( CloudDomeTexture ), Linear ); OutputFormat( RGBA16161616F ); SrgbRead( false ); >;
SamplerState StarSampler < Filter( BILINEAR ); AddressU( WRAP ); AddressV( CLAMP ); >;
SamplerState DomeSampler < Filter( BILINEAR ); AddressU( WRAP ); AddressV( CLAMP ); >;

static const float Pi = 3.14159265;

float Smooth01( float t ) { return t * t * (3 - 2 * t); }

// Three turns about X, Z and Y, the way the game turns its stars and moon
float3 Turn( float3 d, float3 angles )
{
	float sa, ca, sb, cb, sc, cc;
	sincos( angles.x, sa, ca );
	sincos( angles.y, sb, cb );
	sincos( angles.z, sc, cc );
	float y1 = d.y * ca + d.z * sa;
	float z1 = -d.y * sa + d.z * ca;
	float x2 = d.x * cb + y1 * sb;
	float y2 = -d.x * sb + y1 * cb;
	return float3( x2 * cc - z1 * sc, y2, x2 * sc + z1 * cc );
}

[shader( "pixel" )] float4 MainPs( PixelInput i ) : SV_Target0
{
	float3 dir = normalize( i.direction );
	// The game leaves the sky below the horizon to whatever is behind it; here it continues the horizon
	float3 d = normalize( float3( dir.xy, max( dir.z, 0 ) ) );
	float night = saturate( -2 * SunDirection.z );

	float3 sky = 0;
	if ( night < 1 )
	{
		float cosGamma = clamp( dot( d, SunDirection ), -1, 1 );
		float gamma = acos( cosGamma );
		float cosTheta = max( d.z, 0 );
		float3 chi = (1 + cosGamma * cosGamma) / pow( abs( 1 + HosekI * HosekI - 2 * HosekI * cosGamma ), 1.5 );
		// The game's sky adds one to C, on the CPU when it scales the sky and here alike
		float3 radiance = (1 + HosekA * exp( HosekB / (cosTheta + 0.01) ))
			* ((1 + HosekC) + HosekD * exp( HosekE * gamma ) + HosekF * cosGamma * cosGamma + HosekG * chi + HosekH * sqrt( cosTheta ));
		sky = radiance * HosekZ * SkyTint.rgb * SkyTint.w;
		float disc = saturate( 2 * Smooth01( saturate( (cosGamma - SkyParams.z) * 50000 ) ) );
		sky = lerp( sky, SunColor, disc );
	}
	sky *= 1 - night;

	float luminance = dot( sky, float3( 0.299, 0.587, 0.114 ) );
	float starsShown = (1 - (1 - night) * (SkyParams.y - 1) / 9) * pow( saturate( 1 - luminance ), 48 );
	float3 color = sky + float3( 0.001 * d.z, 0.003, 0.015 - 0.009 * d.z ) * night;
	float3 m = Turn( d, MoonAngles.xyz );
	float moonRadius = SkyParams.x;
	float moonDepth = MoonAngles.w > 0 ? moonRadius * moonRadius - dot( m.xy, m.xy ) : -1;
	if ( moonDepth >= 0 )
	{
		// Its dark parts let the sky through by day, and no stars shine through its unlit side
		float3 surface = g_tMoon.Sample( StarSampler, m.xy / (2 * moonRadius) + 0.5 ).rgb;
		float3 normal = normalize( float3( m.xy, sqrt( moonDepth ) ) );
		float lit = normal.z * max( dot( normal, MoonLight ), 0 );
		color = lerp( color, lerp( surface, color, (1 - surface) * (1 - night) ), lit ) + 0.2 * lit;
	}
	else if ( starsShown > 0 )
	{
		float3 s = Turn( d, StarsPosition + float3( 0, 0, SkyParams.w ) );
		float2 uv = float2( atan2( s.x, -s.y ) / (2 * Pi) + 0.5, acos( clamp( s.z, -1, 1 ) ) / Pi );
		color += g_tStars.Sample( StarSampler, uv ).rgb * StarsTint * starsShown;
	}

	if ( Haze.w > 0 )
		color = lerp( color, Haze.rgb, pow( saturate( 1 - d.z ), Haze.w ) );

	// The game draws its clouds over the sky as src * src + dst * (1 - alpha), from the tone mapped, gamma encoded clouds
	if ( CloudsOn > 0 && dir.z >= 0 )
	{
		float2 uv = float2( frac( atan2( dir.y, dir.x ) / (2 * Pi) ), asin( saturate( dir.z ) ) / (0.5 * Pi) );
		float4 clouds = g_tCloudDome.SampleLevel( DomeSampler, uv, 0 );
		float3 c = clouds.rgb * CloudBrightness;
		color = c * c + color * (1 - clouds.a);
	}
	return float4( max( color, 0 ), 1 );
}

#endif // PS
