// All of a map's hanging cables in one draw: strips that turn to the viewer and swing in the wind.
import sbox.surface.v1;

#include "sbox/system.slangh"

public struct CableVertex
{
	float3 Position : POSITION; // on the cable's middle, hanging still
	float3 Along : NORMAL;
	float4 Chord : TANGENT;     // the way from its one end to the other, and how deep it hangs in whole units plus a fraction of its own
	float2 Uv : TEXCOORD0;
	float2 Side : TEXCOORD1;    // how far to the side of the middle, and how far below the line between the ends
	float4 Light : COLOR0;      // sRGB
}

[Features( FeatureSet.None ), TwoSided, ShaderFlag( "AnimatesVertices" )]
public struct Cables : ISurface
{
	typealias VertexInput = CableVertex;
	typealias Varyings = NoVaryings;

	[Srgb, Opacity] Texture2D Color;
	[Feature, AlphaTest] bool Cutout;
	float AlphaReference = 0.7;
	// What the map's env_wind pushes with. A map without one has each cable stirred by gusts of its own
	[Attribute( "CableWind" )] float4 Wind;

	// Source lets a rope fall by half of 1500
	static const float Gravity = 1500;

	static float Hash( float n ) { return frac( sin( n * 127.1 ) * 43758.5453 ); }

	float3 Push( float time, float own, float deepest )
	{
		// A cable swings to and fro the faster the less it hangs through
		if ( Wind.w > 0 )
			return Wind.xyz * ( 1 + 0.5 * sin( time * sqrt( Gravity * 0.5 / max( deepest, 8 ) ) + own * 6.2832 ) );
		// A gust comes every 3.5 seconds or so, and lasts 2.5
		float beat = time / 3.5 + own * 17;
		float gust = floor( beat ) + own;
		float age = frac( beat ) * 1.4;
		if ( age >= 1 ) return 0;
		float3 way = float3( Hash( gust ), Hash( gust + 3.7 ), Hash( gust + 7.9 ) ) * 2 - 1;
		return way / max( length( way ), 0.01 ) * ( Hash( gust + 11.3 ) * 100 - 50 ) * ( 1 - cos( 6.2832 * age ) );
	}

	// It hangs from the line between its ends, and turns about that until gravity and the wind pull it straight
	float3 Swing( CableVertex v, float time )
	{
		float dip = v.Side.y;
		float3 chord = v.Chord.xyz;
		float3 down = float3( 0, 0, -1 ) + chord * chord.z;
		float hang = length( down );
		if ( dip <= 0.01 || hang < 0.01 ) return 0;
		// All of it swings as its deepest point does
		float3 push = Push( time, frac( v.Chord.w ), floor( v.Chord.w ) );
		float3 pull = down + ( push - chord * dot( push, chord ) ) / Gravity;
		return dip * ( pull * ( hang / max( length( pull ), 0.001 ) ) - down );
	}

	public SurfaceVertex BuildVertex( VertexInput v, VertexStageInput s, out Varyings values )
	{
		values = {};
		SurfaceVertex o = {};
		float3 middle = mul( s.ObjectToWorld, float4( v.Position + Swing( v, s.Time ), 1 ) );
		float3 along = normalize( mul( (float3x3)s.ObjectToWorld, v.Along ) );
		float3 toViewer = s.Camera - middle;
		float3 side = cross( along, toViewer );
		side /= max( length( side ), 0.0001 );
		o.Position = middle + side * v.Side.x;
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
