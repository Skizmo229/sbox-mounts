// HEADER: Description = "Military Conflict: Vietnam volumetric clouds, marched into a dome of view directions";

// The game marches its clouds at an eighth of the screen's size and fills in the rest from earlier frames. This marches them into a dome
// of view directions instead, one texel in sixteen each frame where the player looks, so that every camera can read them.

#include "sbox/pass.slangh"

Mode( Default );

#include "sbox/system.slangh"

RWTexture2D<float4> CloudDome < Attribute( "CloudDome" ); >;
Texture3D CloudNoise < Attribute( "CloudNoise" ); >;
Texture3D CloudDetail < Attribute( "CloudDetail" ); >;
Texture2D CloudCurl < Attribute( "CloudCurl" ); >;
Texture2D CloudWeather < Attribute( "CloudWeather" ); >;
SamplerState WrapSampler < Filter( TRILINEAR ); AddressU( WRAP ); AddressV( WRAP ); AddressW( WRAP ); >;

float4 LightDir < Attribute( "LightDir" ); >;          // toward the sun
float4 SunColor < Attribute( "SunColor" ); >;
float4 CameraPos < Attribute( "CloudCamera" ); >;      // the camera, times the world-to-cloud scale
float4 Earth < Attribute( "Earth" ); >;                // radii of the planet, of the cloud layer's bottom and of its top
float4 Samples < Attribute( "Samples" ); >;            // steps toward the horizon and toward the zenith
float4 SkyParams < Attribute( "SkyParams" ); >;        // horizon fade exponent, time times the simulation scale
float4 TypePrecip < Attribute( "TypePrecip" ); >;      // coverage, cloud type, precipitation
float4 Lighting < Attribute( "Lighting" ); >;          // extinction, anisotropy g of the forward and backward phase
float4 TintAlpha < Attribute( "TintAlpha" ); >;        // tint, opacity
float4 InitialOffset < Attribute( "InitialOffset" ); >;
float4 MoveCutoff < Attribute( "MoveCutoff" ); >;      // wind x and y, wind speed, lowest direction (z) that is drawn
float4 NoiseScale < Attribute( "NoiseScale" ); >;      // scales of the shape (x and y), curl and detail noise
float4 WeatherScale < Attribute( "WeatherScale" ); >;
float4 Ambient < Attribute( "Ambient" ); >;            // color, brightness
// x, y: this frame's texel in each block, z: number of refreshes so far, w: 1 while the dome is filled for the first time
float4 DomeFrame < Attribute( "DomeFrame" ); >;
float DomeBlock < Attribute( "DomeBlock" ); Default( 4 ); >;
float2 DomeStart < Attribute( "DomeStart" ); >; // the first block to refresh
float DomeBlend < Attribute( "DomeBlend" ); Default( 0.25 ); >;

static const float Bayer[16] = {
	0, 0.5, 0.125, 0.625,
	0.75, 0.25, 0.875, 0.375,
	0.1875, 0.6875, 0.0625, 0.5625,
	0.9375, 0.4375, 0.8125, 0.3125
};
// Height profiles of the cloud types: where the cloud starts, is full, thins out and ends, as fractions of the layer
static const float4 Stratus = float4( 0.02, 0.05, 0.09, 0.11 );
static const float4 Stratocumulus = float4( 0.02, 0.2, 0.48, 0.625 );
static const float4 CumulusTwice = float4( 0.02, 0.125, 1.56, 2.0 );
static const float Pi = 3.14159265;

static float CurlScroll;

float SmoothStep01( float t ) { return t * t * (3 - 2 * t); }
float SmoothRange( float a, float b, float x ) { return SmoothStep01( saturate( (x - a) / (b - a) ) ); }

void Weather( float2 p, out float coverage, out float type, out float precipitation )
{
	float4 w = CloudWeather.SampleLevel( WrapSampler, p * WeatherScale.xy, 0 );
	coverage = saturate( w.r * TypePrecip.x );
	type = saturate( w.b * TypePrecip.y );
	precipitation = w.g * TypePrecip.z;
}

float HeightFraction( float3 p ) { return saturate( (length( p ) - Earth.y) / (Earth.z - Earth.y) ); }

float HeightGradient( float h, float type )
{
	float4 g = (1 - 2 * abs( type - 0.5 )) * Stratocumulus
		+ (1 - saturate( 2 * type )) * Stratus
		+ max( type - 0.5, 0 ) * CumulusTwice;
	return SmoothRange( g.x, g.y, h ) - SmoothRange( g.z, g.w, h );
}

float BaseShape( float4 n )
{
	float fbm = dot( n.gba, float3( 0.625, 0.25, 0.125 ) );
	return (n.r - fbm + 1) / (2 - fbm);
}

// The game remaps the shape by coverage and then multiplies it by coverage, which simplifies to this
float Density( float shape, float gradient, float coverage ) { return shape * gradient - (1 - coverage); }

float Erode( float density, float2 uv, float h, float lod )
{
	float2 p = uv + h * MoveCutoff.xy;
	float2 curl = CloudCurl.SampleLevel( WrapSampler, p * NoiseScale.z + CurlScroll, lod ).rg;
	p += curl * (1 - h) * 10;
	float3 d = CloudDetail.SampleLevel( WrapSampler, float3( p * NoiseScale.w, h ), lod ).rgb;
	float fbm = dot( d, float3( 0.625, 0.25, 0.125 ) );
	float m = 0.2 * (fbm + saturate( h * 10 ) * (1 - 2 * fbm));
	return (density - m) / (1 - m);
}

// Density on the way to the sun. The game leaves out the wind here and lets the density go below zero.
float LightDensity( float3 p, float lod, bool detail )
{
	float coverage, type, precipitation;
	Weather( p.xy, coverage, type, precipitation );
	float h = HeightFraction( p );
	float2 uv = p.xy * NoiseScale.xy;
	float4 n = CloudNoise.SampleLevel( WrapSampler, float3( uv, h ), lod );
	float d = Density( BaseShape( n ), HeightGradient( h, type ), coverage );
	return detail ? Erode( d, uv, h, lod ) : d;
}

float Phase( float cosine, float g ) { return (1 - g * g) / (4 * Pi * pow( max( 1 + g * g - 2 * g * cosine, 0 ), 1.5 )); }

float3 Filmic( float3 x ) { return (x * (0.15 * x + 0.05) + 0.004) / (x * (0.15 * x + 0.5) + 0.06) - 0.0666666627; }

float FarRoot( float3 dir, float3 o, float radius )
{
	float b = 2 * dot( dir, o );
	float s = sqrt( max( b * b - 4 * (dot( o, o ) - radius * radius), 0 ) );
	return max( -b - s, -b + s ) * 0.5;
}

float4 March( float3 dir, int2 texel, float refresh )
{
	if ( dir.z < MoveCutoff.w ) return 0;
	float steps = min( floor( lerp( Samples.x, Samples.y, abs( dir.z ) ) ), 255 );

	float3 o = float3( CameraPos.xy, CameraPos.z + Earth.x );
	float3 start = o + dir * FarRoot( dir, o, Earth.y );
	float3 end = o + dir * FarRoot( dir, o, Earth.z );
	float span = length( end - start );
	float stepLength = span / steps;

	// A cone of six samples toward the sun, a twelfth of the path apart, and the last one eight times as far
	float3 toSun = LightDir.xyz * (span * 0.0833333358);
	float3 l0 = toSun + span * float3( 0.0317094214, 0.0770445466, -0.00175945414 );
	float3 l1 = toSun + span * float3( -0.0843763351, -0.00598465372, -0.143605709 );
	float3 l2 = toSun + span * float3( -0.0812730417, -0.236393601, 0.0035719825 );
	float3 l3 = toSun + span * float3( 0.0300874617, -0.0912551507, 0.319183886 );
	float3 l4 = toSun + span * float3( 0.117202491, 0.176848501, -0.358607471 );
	float3 l5 = toSun * 8 + span * float3( -0.0842620134, 0.0737434849, 0.487300515 );

	// Each pixel of a 4x4 block starts at its own fraction of a step, as in the game. Here that fraction also changes with each refresh.
	float3 pos = start + dir * (stepLength * frac( Bayer[(texel.y & 3) * 4 + (texel.x & 3)] + refresh * 0.618034 ));
	pos.xy += InitialOffset.xy;

	float cosine = dot( LightDir.xyz, dir );
	float night = saturate( -2 * LightDir.z );
	float phase = max( Phase( cosine, Lighting.y ), Phase( cosine, Lighting.z ) );
	CurlScroll = 0.025 * SkyParams.y;
	float scatterBlend = 0.5 - 0.5 * cosine;
	float powderWeight = SmoothStep01( saturate( 0.5 - cosine ) );

	float3 color = 0;
	float transmittance = 1;
	float alpha = 0;
	for ( int i = 0; i < 255; i++ )
	{
		if ( !((float)i < steps && alpha < 1) ) break;
		float coverage, type, precipitation;
		Weather( pos.xy, coverage, type, precipitation );
		float h = HeightFraction( pos );
		float lod = 5 * i / steps;
		float2 uv = (pos.xy + MoveCutoff.xy * SkyParams.y) * NoiseScale.xy;
		float4 n = CloudNoise.SampleLevel( WrapSampler, float3( uv, h ), lod );
		float density = Density( BaseShape( n ), HeightGradient( h, type ), coverage );
		if ( alpha <= 0.75 ) density = Erode( density, uv, h, lod );

		if ( density > 0 )
		{
			float3 lp = pos;
			float shadow = 0;
			lp += l0; shadow += LightDensity( lp, 0, true );
			lp += l1; shadow += LightDensity( lp, 0.833333373, shadow <= 0.3 );
			lp += l2; shadow += LightDensity( lp, 1.66666675, shadow <= 0.3 );
			lp += l3; shadow += LightDensity( lp, 2.5, shadow <= 0.3 );
			lp += l4; shadow += LightDensity( lp, 3.33333349, shadow <= 0.3 );
			lp += l5; shadow += LightDensity( lp, 5, false );

			float hs = max( h, 0.3 );
			float hv = max( h, 0.07 );
			float edge = hs >= 0.85 ? 2 : (hs - 0.3) * 2.72727251 + 0.5;
			float bottom = hv >= 0.14 ? 1 : pow( (hv - 0.07) * 12.8571424 + 0.1, 0.8 );
			float inScatter = (pow( saturate( density ), edge ) + 0.05) * bottom;

			float beer = exp( -shadow * saturate( precipitation ) );
			float spread = 0.7 * exp( -0.25 * shadow );
			float energy = 2 * lerp( beer, max( beer, spread ), scatterBlend ) * (1 - powderWeight * exp( -2 * density ));

			float step = exp( -density * Lighting.x );
			transmittance *= step;
			float3 ambient = lerp( (1 - h) * Ambient.rgb, float3( 0, 0.0078, 0.093 ) + h * float3( 0.13, 0.1522, 0.154 ), night );
			float3 light = ambient * Ambient.w + SunColor.rgb * (inScatter * energy * phase);
			color += light * transmittance * density;
			alpha += (1 - alpha) * density * (1 - step);
		}
		pos += dir * stepLength;
	}

	float opacity = saturate( alpha * TintAlpha.w );
	float4 result = float4( color + TintAlpha.rgb * opacity, opacity ) * (1 - pow( saturate( 1 - dir.z ), SkyParams.x ));
	// Stored as in the game, tone mapped and gamma encoded, which is also how its frames are blended
	result.rgb = pow( max( Filmic( result.rgb ) * 1.37906432, 0 ), 0.454545468 );
	return result;
}

[numthreads( 8, 8, 1 )]
[shader( "compute" )] void MainCs( uint3 id : SV_DispatchThreadID )
{
	uint width, height;
	CloudDome.GetDimensions( width, height );
	int2 texel = ( int2( id.xy ) + int2( DomeStart ) ) * (int)DomeBlock + int2( DomeFrame.xy );
	if ( texel.x >= (int)width || texel.y >= (int)height ) return;

	// Each refresh goes through a different point of the texel, so blending with the last ones also antialiases
	float refresh = DomeFrame.z;
	float2 jitter = frac( 0.5 + refresh * float2( 0.7548777, 0.5698403 ) ) - 0.5;
	float2 uv = (texel + 0.5 + jitter) / float2( width, height );
	float azimuth = uv.x * 2 * Pi;
	float elevation = uv.y * 0.5 * Pi;
	float3 dir = float3( cos( elevation ) * cos( azimuth ), cos( elevation ) * sin( azimuth ), sin( elevation ) );

	float4 fresh = March( dir, texel, refresh );
	CloudDome[texel] = DomeFrame.w > 0 ? fresh : lerp( CloudDome[texel], fresh, DomeBlend );
}
