// All of a map's hanging cables in one draw: camera-facing strips that swing in the wind.
import sbox.surface.v1;

#include "sbox/system.slangh"

public struct CableVertex
{
	float3 Position : POSITION;      // on the cable's center line, at rest
	float3 Direction : NORMAL;
	float4 ChordAndSag : TANGENT;    // xyz: direction between the ends, w: largest sag in whole inches, plus a random fraction for each cable
	float2 Uv : TEXCOORD0;
	float2 OffsetAndSag : TEXCOORD1;  // x: distance from the center line, y: sag below the line between the ends
	float4 Light : COLOR0;           // sRGB
}

[Features( FeatureSet.None ), TwoSided, ShaderFlag( "AnimatesVertices" )]
public struct Cables : ISurface
{
	typealias VertexInput = CableVertex;
	typealias Varyings = NoVaryings;

	[Srgb, Opacity] Texture2D Color;
	[Feature, AlphaTest] bool Cutout;
	float AlphaReference = 0.7;
	// Push of the map's env_wind. Without one (w is 0), each cable has gusts of its own.
	[Attribute( "CableWind" )] float4 Wind;

	// Source moves a rope's nodes by half of this
	static const float Gravity = 1500;

	static float Hash( float n ) { return frac( sin( n * 127.1 ) * 43758.5453 ); }

	float3 WindPush( float time, float random, float maxSag )
	{
		// A cable with less sag swings faster
		if ( Wind.w > 0 )
			return Wind.xyz * ( 1 + 0.5 * sin( time * sqrt( Gravity * 0.5 / max( maxSag, 8 ) ) + random * 6.2832 ) );
		// One gust every 3.5 seconds, 2.5 seconds long
		float beat = time / 3.5 + random * 17;
		float gust = floor( beat ) + random;
		float age = frac( beat ) * 1.4;
		if ( age >= 1 ) return 0;
		float3 direction = float3( Hash( gust ), Hash( gust + 3.7 ), Hash( gust + 7.9 ) ) * 2 - 1;
		return direction / max( length( direction ), 0.01 ) * ( Hash( gust + 11.3 ) * 100 - 50 ) * ( 1 - cos( 6.2832 * age ) );
	}

	// How far the vertex moves from rest: the cable turns about the line between its ends until it hangs along gravity plus wind
	float3 Swing( CableVertex v, float time )
	{
		float sag = v.OffsetAndSag.y;
		float3 chord = v.ChordAndSag.xyz;
		float3 down = float3( 0, 0, -1 ) + chord * chord.z;
		float hang = length( down );
		if ( sag <= 0.01 || hang < 0.01 ) return 0;
		// The whole cable swings like its deepest point
		float3 push = WindPush( time, frac( v.ChordAndSag.w ), floor( v.ChordAndSag.w ) );
		float3 pull = down + ( push - chord * dot( push, chord ) ) / Gravity;
		return sag * ( pull * ( hang / max( length( pull ), 0.001 ) ) - down );
	}

	public SurfaceVertex BuildVertex( VertexInput v, VertexStageInput s, out Varyings values )
	{
		values = {};
		SurfaceVertex o = {};
		float3 center = mul( s.ObjectToWorld, float4( v.Position + Swing( v, s.Time ), 1 ) );
		float3 along = normalize( mul( (float3x3)s.ObjectToWorld, v.Direction ) );
		float3 toViewer = s.Camera - center;
		float3 side = cross( along, toViewer );
		side /= max( length( side ), 0.0001 );
		o.Position = center + side * v.OffsetAndSag.x;
		o.Normal = normalize( cross( side, along ) );
		o.TangentU = side;
		o.TangentV = along;
		o.Uv = v.Uv;
		o.VertexTint = v.Light;
		return o;
	}

	public void Evaluate( SurfaceInput i, inout SurfaceOutput o )
	{
		float4 texel = i.Sample( Color, i.Uv );
		o.Albedo = texel.rgb * SrgbGammaToLinear( i.VertexTint.rgb );
		o.Opacity = Cutout ? texel.a : 1;
		o.AlphaTestReference = AlphaReference;
		o.Unlit = true;
		o.Roughness = 1;
	}
}
