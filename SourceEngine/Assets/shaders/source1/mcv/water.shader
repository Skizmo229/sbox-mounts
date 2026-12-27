// Military Conflict: Vietnam's Water, seen from above: what's behind the surface, tinted and fogged by the water's depth, with a
// reflection of an environment map (or a planar one) added on top. Its ripples lie in world space and can follow a flow map: two
// layers of them drift along the flow and fade into each other. The surface seen from below uses ../water.shader.
import sbox.surface.v1;

#include "../source_surface.slangh"
#include "sbox/classes/depth.slangh"

[VertexLayout( VertexLayout.Common ), Translucent, DepthWrite, ShaderFlag( "bWantsFBCopyTexture" )]
public struct McvWater : ISurface
{
	Texture2D Normal;
	Texture2D SourceFlow;
	Texture2D SourceFlowNoise;
	// The game reads the environment map of its water without an sRGB conversion
	[ParameterKey( "SourceEnvCube" )] TextureCube SourceEnvCubeLinear;
	Texture2D SourceProxyProgram;
	[Engine( EngineResource.FrameBufferCopy )] Texture2D SourceScene;

	[Feature, TwoSided] bool RenderBackfaces;
	[Feature] bool SourceProxies;

	// Each texture's sampling (SourceSample), and the animated normal map's frames by bindless slot
	int NormalSampling;
	int SourceFlowSampling;
	int SourceFlowNoiseSampling;
	int SourceNormalFrames;

	// The planar captures (SourceWater): reflection and refraction views by bindless slot and where they lie in their targets
	[Attribute( "SourceEntityHeat" )] float SourceEntityHeat;
	[Attribute( "SourceWaterReflectionIndex" )] int SourceWaterReflection;
	[Attribute( "SourceWaterRefractionIndex" )] int SourceWaterRefraction;
	[Attribute( "SourceWaterHasReflection" )] bool SourceWaterHasReflection;
	[Attribute( "SourceWaterHasRefraction" )] bool SourceWaterHasRefraction;
	[Attribute( "SourceWaterReflectionViewport" )] float4 SourceWaterReflectionViewport = float4( 0, 0, 1, 1 );
	[Attribute( "SourceWaterRefractionViewport" )] float4 SourceWaterRefractionViewport = float4( 0, 0, 1, 1 );

	float3 SourceNormalTransformU = float3( 1, 0, 0 );
	float3 SourceNormalTransformV = float3( 0, 1, 0 );
	float3 SourceNormalScroll = float3( 0, 0, 1 );
	float4 SourceNormalLayerScroll;
	float3 SourceRefractTint = 1;
	float3 SourceReflectTint = 1;
	float3 SourceFogColor;
	float SourceRefractAmount;
	float SourceReflectAmount;
	float SourceFogStart;
	float SourceFogEnd = 1000;
	float SourceHasEnvCube;
	float SourceWaterBlend = 1;
	float SourceWaterMultiTexture;
	bool FogEnabled = true;

	float SourceHasFlow;
	// Repeats of the flow map for each of the mesh's texture coordinates, repeats of the ripples for each inch, their strength, and
	// repeats of the noise for each inch
	float4 SourceFlowScale = float4( 1, 0.01, 1, 0 );
	// Seconds between two starts of a layer, and how far a layer drifts in that time, in repeats of the ripples
	float2 SourceFlowTime = float2( 1, 1 );

	// alpha.hlsl's and frames.hlsl's: a wave with a period (x) waves the alpha; more than one frame (y) animates the normal
	float SourceAlpha = 1;
	float4 SourceAlphaSine;
	float4 SourceTextureAnimation;

	float SourceProxyCount;
	float SourceAlphaProxy = -1;
	float SourceFrameProxy = -1;
	float3 SourceNormalProxyU = -1;
	float3 SourceNormalProxyV = -1;

#define SOURCE_SURFACE_ALPHA 1
#define SOURCE_SURFACE_FRAMES 1
#include "../source_surface_methods.slangh"

	static const float WaterRoughness = 0.02;
	// The depth from which refraction, tint and reflection fade in at the shore, as a share of the depth that the water's fog reaches
	static const float ShoreDepth = 0.05;

	float4 NormalTexel( float2 uv, float frame )
	{
		if ( SourceTextureAnimation.y > 1 )
			return SourceSampleFrames( Bindless::GetTexture2DArray( SourceNormalFrames ), float3( uv, frame ), NormalSampling );
		return SourceSample( Normal, uv, NormalSampling );
	}

	// The ripples of a flow map
	float3 FlowNormal( SurfaceInput i, float2 uv )
	{
		float2 place = float2( i.Position.x, -i.Position.y );
		// Each spot starts its layers at a time of its own, so that the whole water doesn't pulse
		float phase = i.Time / ( 2 * SourceFlowTime.x )
			+ SourceSample( SourceFlowNoise, place * SourceFlowScale.w, SourceFlowNoiseSampling ).g;
		float2 flow = SourceSample( SourceFlow, uv * SourceFlowScale.x, SourceFlowSampling ).xy * 2 - 1;
		float2 drift = flow * SourceFlowTime.y;
		float2 ripples = place * SourceFlowScale.y;
		// A layer starts somewhere else each time, and is out of sight then
		float first = frac( phase + 0.5 );
		float second = frac( phase );
		float2 firstUv = ripples + ( phase + 0.5 - first ) * 0.311 + 0.5 + first * drift;
		float2 secondUv = ripples + ( phase - second ) * 0.311 + second * drift;
		float2 bump = lerp( NormalTexel( secondUv, 0 ).xy, NormalTexel( firstUv, 0 ).xy, abs( 2 * second - 1 ) ) * 2 - 1;
		bump *= ( dot( flow, flow ) + 0.1 ) * SourceFlowScale.z;
		return float3( bump, sqrt( max( 1 - dot( bump, bump ), 0 ) ) );
	}

	// The normal in world space, and in w how far it bends what is seen through the water
	float4 WaterNormal( SurfaceInput i, float frame )
	{
		float2 uv = SourceUv( i.Uv, SourceNormalTransformU, SourceNormalTransformV, SourceNormalScroll,
			SourceNormalProxyU, SourceNormalProxyV, i.Time );
		if ( SourceHasFlow > 0.5 )
			return float4( FlowNormal( i, uv ), 1 );
		float4 normal = NormalTexel( uv, frame );
		if ( SourceWaterMultiTexture > 0.5 )
		{
			float2 rotatedUv = float2( i.Uv.x + i.Uv.y, i.Uv.y - i.Uv.x ) * 0.1;
			float2 swappedUv = i.Uv.yx * 0.45;
			normal = ( normal + NormalTexel( rotatedUv + SourceNormalLayerScroll.xy * i.Time, frame )
				+ NormalTexel( swappedUv + SourceNormalLayerScroll.zw * i.Time, frame ) ) / 3;
		}
		return float4( normal.xyz * 2 - 1, normal.a );
	}

	public void Evaluate( SurfaceInput i, inout SurfaceOutput o )
	{
		o.Albedo = 0;
		o.Normal = normalize( WaterNormal( i, FrameOf( i.Time ) ).xyz );
		o.Roughness = WaterRoughness;
		o.Unlit = true;
		o.Fog = false;
	}

#if PROGRAM != VFX_PROGRAM_VS
	float2 InView( float2 position )
	{
		return clamp( position, 0, 1 / g_vInvViewportSize - 1 );
	}

	// What is behind the water at a pixel, and in w how deep the water is there, as a share of the depth that its fog reaches
	float4 Behind( SurfaceInput i, float2 position )
	{
		float2 uv = saturate( CalculateViewportUv( position ) );
		if ( SourceWaterHasRefraction )
		{
			float4 captured = Bindless::GetTexture2D( SourceWaterRefraction ).SampleLevel( SourceTrilinearClamp,
				SourceWaterRefractionViewport.xy + uv * SourceWaterRefractionViewport.zw, 0 );
			// Whatever is drawn additively in that view, such as surf, also adds to the depth
			return float4( captured.rgb, saturate( captured.a ) );
		}
		float3 scene = SourceScene.SampleLevel( SourceTrilinearClamp, uv * g_vFrameBufferCopyInvSizeAndUvScale.zw, 0 ).rgb;
		position = InView( position );
		if ( i.Skybox || Depth::GetNormalized( position ) <= 0 )
			return float4( scene, 1 );
		float3 receiver = Depth::GetWorldPosition( position );
		float height = i.Camera.z - receiver.z;
		float share = abs( height ) < 0.0001 ? 0 : saturate( ( i.Position.z - receiver.z ) / height );
		float viewDepth = Depth::Linearize( Depth::GetNormalized( position ), position );
		return float4( scene, saturate( share * viewDepth / max( SourceFogEnd - SourceFogStart, 0.001 ) ) );
	}

	float3 Reflection( SurfaceInput i, float4 normal, float2 bend, float depth )
	{
		if ( SourceWaterHasReflection )
		{
			float2 uv = saturate( CalculateViewportUv( i.ScreenPosition.xy ) + bend * depth * SourceReflectAmount );
			uv = SourceWaterReflectionViewport.xy + uv * SourceWaterReflectionViewport.zw;
			return Bindless::GetTexture2D( SourceWaterReflection ).SampleLevel( SourceTrilinearClamp, uv, 0 ).rgb * SourceReflectTint;
		}
		if ( SourceHasEnvCube < 0.5 )
			return 0;
		// The game makes up for a planar reflection that it stores at a quarter of its brightness, and does so for environment maps too
		const float gain = 4;
		// The game keeps these maps in a format that ends at 16, which dims the sun in them
		const float brightest = 16;
		float3 direction = 2 * dot( normal.xyz, i.View ) * normal.xyz - dot( normal.xyz, normal.xyz ) * i.View;
		float3 mirrored = min( SourceEnvCubeLinear.Sample( SourceCubeSampler, direction ).rgb, brightest );
		return mirrored * SourceReflectTint * gain;
	}
#endif

	public float4 Shade<L : ISurfaceLighting>( SurfaceInput i, L lighting, inout SurfaceOutput o )
	{
#if PROGRAM != VFX_PROGRAM_VS
		float4 normal = WaterNormal( i, FrameOf( i.Time ) );
		o.Albedo = 0;
		o.Normal = normalize( normal.xyz );
		o.Roughness = WaterRoughness;
		o.Unlit = true;
		o.Fog = false;

		// The ripples bend the view to the right and ahead by where they lean, level with the ground
		float2 ahead = normalize( i.CameraDirection.xy + 1e-5 );
		float2 bend = float2( dot( normal.xy, float2( ahead.y, -ahead.x ) ), dot( normal.xy, ahead ) ) * normal.w;
		float2 pixel = i.ScreenPosition.xy;
		float4 straight = Behind( i, pixel );
		float4 bent = Behind( i, pixel + bend * straight.w * SourceRefractAmount / g_vInvViewportSize );
		// What the bent view finds in front of the water isn't behind it
		float4 behind = bent.w >= ShoreDepth ? bent : straight;
		float depth = i.Skybox ? 1 : behind.w;

		float3 color = lerp( behind.rgb, behind.rgb * SourceRefractTint, saturate( 3.5 * depth ) );
		color = lerp( color, SourceFogColor, depth );
		float fresnel = 0.2 + 0.8 * pow( 1 - saturate( dot( normal.xyz, i.View ) ), 5 );
		fresnel *= saturate( ( depth - ShoreDepth ) * 20 );
		color += Reflection( i, normal, bend, straight.w ) * ( fresnel * saturate( 2 * depth ) );
		if ( FogEnabled && lighting.FogEnabled() )
			color = Fog::Apply( i.Position, pixel, color );

		float2 screenUv = saturate( CalculateViewportUv( pixel ) ) * g_vFrameBufferCopyInvSizeAndUvScale.zw;
		float3 background = SourceScene.SampleLevel( SourceTrilinearClamp, screenUv, 0 ).rgb;
		return float4( lerp( background, color, AlphaOf( i.Time ) * saturate( SourceWaterBlend ) ), 1 );
#else
		return 0;
#endif
	}
}
