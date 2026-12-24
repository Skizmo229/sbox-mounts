using System;

namespace Source1;

/// <summary>
/// Source's point_spotlight, drawn the way Source draws a beam with a halo. The beam is a strip that turns to the viewer and fades out
/// where it meets the world. The halo is a glow at the lamp while the lamp faces the viewer. As the viewer comes near the beam's line, the
/// strip fades and the halo grows.
/// </summary>
public sealed class MapSpotlight : Component, IMapInput
{
	/// <summary>
	/// The halo scale that Source gives every point_spotlight: half the halo's width in inches while the viewer is away from the beam's
	/// line. The halo has the beam's color after <see cref="Brightness"/>, not the lamp's full color.
	/// </summary>
	const float HaloScale = 60;
	/// <summary>
	/// How far the square that decides whether the lamp can be seen reaches to each side, in inches. Source estimates this size, and its
	/// estimate always comes out at the largest one it allows.
	/// </summary>
	const float HaloProxySize = 8;

	/// <summary>The mount that has the beam's and the halo's pictures, such as mcv.</summary>
	[Property] public string Mount { get; set; }
	/// <summary>Length of the beam where nothing stops it, in inches.</summary>
	[Property] public float Length { get; set; } = 500;
	/// <summary>How far the beam reaches to each side, in inches.</summary>
	[Property] public float Width { get; set; } = 50;
	/// <summary>Color of the light.</summary>
	[Property] public Color Tint { get; set; } = Color.White;
	/// <summary>Whether the lamp is on.</summary>
	[Property] public bool StartOn { get; set; }
	/// <summary>Lets the beam go through the world instead of ending where it meets it.</summary>
	[Property] public bool IgnoreSolid { get; set; }
	/// <summary>
	/// What the beam's color is multiplied by. Source SDK 2013 always takes 64 of 255, Military Conflict: Vietnam the entity's renderamt.
	/// </summary>
	[Property] public float Brightness { get; set; } = 64 / 255f;

	/// <summary>The distance from the beam's line in inches below which the strip fades and the halo grows.</summary>
	float NearDistance => Width * 4;

	LineRenderer line;
	ModelRenderer halo;
	/// <summary>Where the lamp was and where it pointed when the beam was last laid out.</summary>
	Vector3 placedAt, placedForward;
	/// <summary>How much of the beam's brightness the strip was last drawn with, or -1 before the first time.</summary>
	float beamShade = -1;

	protected override void OnStart()
	{
		if ( Application.IsDedicatedServer ) return;
		try
		{
			AddBeam();
			AddHalo();
		}
		catch ( Exception e ) when ( e is FileNotFoundException or InvalidDataException or NotSupportedException )
		{
			Log.Trace( $"Map spotlight could not load: {e.Message}" );
		}
	}

	void AddBeam()
	{
		// Through the sprite's own material, which reads the texture without sRGB conversion, as Source's sprites do
		if ( MountedEffects.BeamTexture( "sprites/glow_test02", Mount ) is not { } texturing ) return;
		line = AddComponent<LineRenderer>( false );
		line.UseVectorPoints = true;
		line.VectorPoints = [WorldPosition, WorldPosition];
		// A Source beam reaches its width to each side, and so does LineRenderer
		line.Width = Width;
		line.Additive = true;
		line.Opaque = false;
		line.CastShadows = false;
		line.Lighting = false;
		line.Texturing = texturing;
	}

	void AddHalo()
	{
		if ( MountedEffects.SpriteTexture( "sprites/light_glow03", Mount ) is not { } glowTexture ) return;
		halo = AddComponent<ModelRenderer>( false );
		halo.Model = Model.Plane;
		halo.RenderType = ModelRenderer.ShadowRenderType.Off;
		var material = Material.FromShader( "shaders/source1/glow.shader" );
		material.Attributes.Set( "translucent", 1 );
		halo.MaterialOverride = material;
		halo.Attributes.Set( "GlowTexture", glowTexture );
		// Mode 0 is a square of a fixed size in the world, as Source's halo is
		halo.Attributes.Set( "GlowMode", 0 );
		// The shader dims the halo by how much of this square at the lamp is in front of the scene, as Source's visibility query does
		halo.Attributes.Set( "GlowProxySize", HaloProxySize );
	}

	protected override void OnUpdate()
	{
		if ( !StartOn || Scene.Camera is not { } camera ) return;
		var origin = WorldPosition;
		var forward = WorldRotation.Forward;
		if ( origin != placedAt || forward != placedForward ) Place( origin, forward );

		var eye = camera.WorldPosition;
		// How close the viewer is to the beam's line, as Source measures it
		var offset = eye - origin;
		var distance = (offset - forward * Vector3.Dot( offset, forward )).Length;
		if ( line.IsValid() ) UpdateBeam( distance );
		if ( halo.IsValid() ) UpdateHalo( distance, Vector3.Dot( forward, offset.Normal ) );
	}

	/// <summary>Dims the strip as the viewer comes near the beam's line.</summary>
	/// <param name="distance">How far the viewer is from the beam's line, in inches.</param>
	void UpdateBeam( float distance )
	{
		// glow_test02's lampbeam proxy would dim the beam the more steeply the viewer looks at the lamp, but the game binds a beam's
		// material with no entity, so the proxy never runs on these beams: Source only dims one as the viewer nears its line
		var shade = 1f;
		if ( distance < NearDistance ) shade *= Math.Clamp( Remap( distance, NearDistance, Width, 1, 0 ), 0, 1 );
		if ( MathF.Abs( shade - beamShade ) > 0.002f )
		{
			beamShade = shade;
			var tint = (Tint * (Brightness * shade)).WithAlpha( 1 );
			line.Color = new Gradient( new Gradient.ColorFrame( 0, tint ), new Gradient.ColorFrame( 1, Color.Black ) );
		}
		var shown = beamShade > 0;
		if ( line.Enabled != shown ) line.Enabled = shown;
	}

	/// <summary>
	/// Shows the halo while the lamp faces the viewer: at full strength within 60 degrees of the beam's line, and fading toward 90 degrees.
	/// The shader also dims it by how much of the lamp can be seen.
	/// </summary>
	/// <param name="distance">How far the viewer is from the beam's line, in inches.</param>
	/// <param name="facing">Cosine of the angle between the beam and the direction from the lamp to the viewer.</param>
	void UpdateHalo( float distance, float facing )
	{
		var fade = facing > 0 ? facing * 2 : 0;
		var strength = Math.Clamp( fade * fade, 0, 1 );
		var shown = strength > 0;
		if ( halo.Enabled != shown ) halo.Enabled = shown;
		if ( !shown ) return;
		var scale = Math.Clamp( Remap( distance, NearDistance, Width * 0.5f, 1, 2 ), 1, 2 ) * HaloScale;
		halo.Attributes.Set( "GlowSize", new Vector2( scale * 2 ) );
		halo.Attributes.Set( "GlowTint", (Tint * (Brightness * strength)).WithAlpha( 1 ) );
	}

	/// <summary>Lays the beam out from the lamp to where it meets the world.</summary>
	void Place( Vector3 origin, Vector3 forward )
	{
		placedAt = origin;
		placedForward = forward;
		if ( !line.IsValid() ) return;
		// Source ends the beam where it meets the world, and fades it out over the length that is left
		var end = origin + forward * Length;
		if ( !IgnoreSolid && Scene.Trace.Ray( origin, end ).WithTag( "world" ).Run() is { Hit: true } hit ) end = hit.EndPosition;
		line.VectorPoints = [origin, end];
	}

	/// <summary>
	/// Source's RemapVal: maps a value so that <paramref name="fromStart"/> gives <paramref name="toStart"/> and the ends match too.
	/// </summary>
	static float Remap( float value, float fromStart, float fromEnd, float toStart, float toEnd )
	{
		if ( fromStart == fromEnd ) return value >= fromEnd ? toEnd : toStart;
		return toStart + (toEnd - toStart) * (value - fromStart) / (fromEnd - fromStart);
	}

	public void TurnOn() => StartOn = true;

	public void TurnOff()
	{
		StartOn = false;
		if ( line.IsValid() ) line.Enabled = false;
		if ( halo.IsValid() ) halo.Enabled = false;
	}

	Doo.Block IMapInput.BuildInput( string input, string parameter, bool hasUser ) => input.ToLowerInvariant() switch
	{
		"lighton" => this.Call( nameof( TurnOn ) ),
		"lightoff" => this.Call( nameof( TurnOff ) ),
		_ => null
	};
}
