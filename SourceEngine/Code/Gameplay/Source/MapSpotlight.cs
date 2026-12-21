using System;

namespace Source1;

/// <summary>
/// Source's point_spotlight, drawn the way Source draws a beam with a halo: a strip that faces the viewer and fades out where the beam meets
/// the world, and a glow at the lamp when it faces the viewer. Near the beam's line the strip gives way to a larger glow.
/// </summary>
public sealed class MapSpotlight : Component, IMapInput
{
	// Source gives every one of these beams a brightness (64 of 255 in SDK 2013, the entity's renderamt in MCV), its halo the beam's own color
	// (MCV's DrawBeamWithHalo scales the halo from the brightness-scaled color, not the lamp's full one), a halo scale of 60
	// and a visibility proxy that its own estimate always takes to the largest size, 8
	const float HaloScale = 60;
	const float HaloProxySize = 8;

	[Property] public string Mount { get; set; }
	[Property] public float Length { get; set; } = 500;
	[Property] public float Width { get; set; } = 50;
	[Property] public Color Tint { get; set; } = Color.White;
	[Property] public bool StartOn { get; set; }
	[Property] public bool IgnoreSolid { get; set; }
	/// <summary>How bright the beam is against its colour: MCV takes the entity's renderamt, Source SDK 2013 always 64.</summary>
	[Property] public float Brightness { get; set; } = 64 / 255f;

	LineRenderer line;
	ModelRenderer halo;
	Vector3 placedAt, placedForward;
	float beamShade = -1;

	protected override void OnStart()
	{
		if ( Application.IsDedicatedServer ) return;
		try
		{
			// Through the sprite's own material, which reads the texture without sRGB conversion, as Source's sprites do
			if ( MountedEffects.BeamTexture( "sprites/glow_test02", Mount ) is { } texturing )
			{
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
			if ( MountedEffects.SpriteTexture( "sprites/light_glow03", Mount ) is { } glowTexture )
			{
				halo = AddComponent<ModelRenderer>( false );
				halo.Model = Model.Plane;
				halo.RenderType = ModelRenderer.ShadowRenderType.Off;
				var material = Material.FromShader( "shaders/source1/glow.shader" );
				material.Attributes.Set( "translucent", 1 );
				halo.MaterialOverride = material;
				halo.Attributes.Set( "GlowTexture", glowTexture );
				// A quad of a fixed size in the world, as Source's halo is
				halo.Attributes.Set( "GlowMode", 0 );
				// Dimmed by how much of the lamp's proxy square the graphics card finds in front of the scene, as Source's query does
				halo.Attributes.Set( "GlowProxySize", HaloProxySize );
			}
		}
		catch ( Exception e ) when ( e is FileNotFoundException or InvalidDataException or NotSupportedException )
		{
			Log.Trace( $"Map spotlight could not load: {e.Message}" );
		}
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
		var threshold = Width * 4;

		if ( line.IsValid() )
		{
			// glow_test02's lampbeam proxy would dim the beam the more steeply the viewer looks at the lamp, but the game binds a beam's
			// material with no entity, so the proxy never runs on these beams: Source only dims one as the viewer nears its line
			var shade = 1f;
			if ( distance < threshold ) shade *= Math.Clamp( Remap( distance, threshold, Width, 1, 0 ), 0, 1 );
			if ( MathF.Abs( shade - beamShade ) > 0.002f )
			{
				beamShade = shade;
				var tint = (Tint * (Brightness * shade)).WithAlpha( 1 );
				line.Color = new Gradient( new Gradient.ColorFrame( 0, tint ), new Gradient.ColorFrame( 1, Color.Black ) );
			}
			var shown = beamShade > 0;
			if ( line.Enabled != shown ) line.Enabled = shown;
		}

		if ( halo.IsValid() )
		{
			// Only when the lamp faces the viewer, fully within 60 degrees of its axis; the shader dims it by how much of the lamp can be seen
			var facing = Vector3.Dot( forward, offset.Normal );
			var fade = facing > 0 ? facing * 2 : 0;
			var strength = Math.Clamp( fade * fade, 0, 1 );
			var shown = strength > 0;
			if ( halo.Enabled != shown ) halo.Enabled = shown;
			if ( shown )
			{
				var scale = Math.Clamp( Remap( distance, threshold, Width * 0.5f, 1, 2 ), 1, 2 ) * HaloScale;
				halo.Attributes.Set( "GlowSize", new Vector2( scale * 2 ) );
				halo.Attributes.Set( "GlowTint", (Tint * (Brightness * strength)).WithAlpha( 1 ) );
			}
		}
	}

	void Place( Vector3 origin, Vector3 forward )
	{
		placedAt = origin;
		placedForward = forward;
		if ( !line.IsValid() ) return;
		// Source ends the beam where it meets the world and fades it out over the length it has
		var end = origin + forward * Length;
		if ( !IgnoreSolid && Scene.Trace.Ray( origin, end ).WithTag( "world" ).Run() is { Hit: true } hit ) end = hit.EndPosition;
		line.VectorPoints = [origin, end];
	}

	static float Remap( float value, float a, float b, float c, float d ) => a == b ? (value >= b ? d : c) : c + (d - c) * (value - a) / (b - a);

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
