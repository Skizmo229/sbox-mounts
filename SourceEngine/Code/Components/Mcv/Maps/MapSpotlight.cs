using System;

namespace Source1;

/// <summary>
/// Source's point_spotlight: a beam with a halo at its lamp. The beam is a strip that turns to the viewer and fades out where it meets the
/// world. The halo shows while the lamp faces the viewer. Close to the beam's axis the strip fades and the halo grows.
/// </summary>
public sealed class MapSpotlight : Component, IMapInput
{
	/// <summary>
	/// Source's scale for the halo of every point_spotlight: half its width in inches, away from the beam's axis. The halo has the beam's
	/// color after <see cref="Brightness"/>, not the lamp's full color.
	/// </summary>
	const float HaloScale = 60;
	/// <summary>Half the side of the square that tests the lamp's visibility, in inches. Source's estimate always ends here.</summary>
	const float HaloProxySize = 8;

	/// <summary>The mount that has the sprites of the beam and the halo, such as mcv.</summary>
	[Property] public string Mount { get; set; }
	/// <summary>Length of the beam in inches if nothing stops it.</summary>
	[Property] public float Length { get; set; } = 500;
	/// <summary>Distance from the beam's axis to its edge, in inches.</summary>
	[Property] public float Width { get; set; } = 50;
	/// <summary>Color of the light.</summary>
	[Property] public Color Tint { get; set; } = Color.White;
	/// <summary>Whether the lamp is on.</summary>
	[Property] public bool StartOn { get; set; }
	/// <summary>Lets the beam go through the world instead of ending at it.</summary>
	[Property] public bool IgnoreSolid { get; set; }
	/// <summary>Scales the color. Source SDK 2013 uses 64 of 255, Military Conflict: Vietnam the entity's renderamt.</summary>
	[Property] public float Brightness { get; set; } = 64 / 255f;

	/// <summary>Distance from the beam's axis below which the strip fades and the halo grows.</summary>
	float BeamFadeDistance => Width * 4;

	LineRenderer _beam;
	ModelRenderer _halo;
	/// <summary>Where the lamp was and where it pointed when the beam was last laid out.</summary>
	Vector3 _beamOrigin, _beamForward;
	/// <summary>As last drawn, or -1 before that.</summary>
	float _beamStrength = -1;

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
		// The sprite's own material reads the texture without sRGB conversion, as in Source
		if ( MountedEffects.BeamTexture( "sprites/glow_test02", Mount ) is not { } texturing ) return;
		_beam = AddComponent<LineRenderer>( false );
		_beam.UseVectorPoints = true;
		_beam.VectorPoints = [WorldPosition, WorldPosition];
		// Source and LineRenderer both measure a beam's width from its axis
		_beam.Width = Width;
		_beam.Additive = true;
		_beam.Opaque = false;
		_beam.CastShadows = false;
		_beam.Lighting = false;
		_beam.Texturing = texturing;
	}

	void AddHalo()
	{
		if ( MountedEffects.SpriteTexture( "sprites/light_glow03", Mount ) is not { } glowTexture ) return;
		_halo = AddComponent<ModelRenderer>( false );
		_halo.Model = Model.Plane;
		_halo.RenderType = ModelRenderer.ShadowRenderType.Off;
		var material = Material.FromShader( "shaders/source1/glow.shader" );
		material.Attributes.Set( "translucent", 1 );
		_halo.MaterialOverride = material;
		_halo.Attributes.Set( "GlowTexture", glowTexture );
		// A square of a fixed size in the world, as in Source
		_halo.Attributes.Set( "GlowMode", 0 );
		// The shader dims the halo by how much of this square is visible, like Source's visibility query
		_halo.Attributes.Set( "GlowProxySize", HaloProxySize );
	}

	protected override void OnUpdate()
	{
		if ( !StartOn || Scene.Camera is not { } camera ) return;
		var origin = WorldPosition;
		var forward = WorldRotation.Forward;
		if ( origin != _beamOrigin || forward != _beamForward ) LayOutBeam( origin, forward );

		var eye = camera.WorldPosition;
		var offset = eye - origin;
		var axisDistance = (offset - forward * Vector3.Dot( offset, forward )).Length;
		if ( _beam.IsValid() ) UpdateBeam( axisDistance );
		if ( _halo.IsValid() ) UpdateHalo( axisDistance, Vector3.Dot( forward, offset.Normal ) );
	}

	void UpdateBeam( float axisDistance )
	{
		// glow_test02's lampbeam proxy would also dim the beam by the viewing angle, but the game draws beams without an entity, so the
		// proxy never runs on them
		var strength = 1f;
		if ( axisDistance < BeamFadeDistance ) strength *= Math.Clamp( Remap( axisDistance, BeamFadeDistance, Width, 1, 0 ), 0, 1 );
		if ( MathF.Abs( strength - _beamStrength ) > 0.002f )
		{
			_beamStrength = strength;
			var tint = (Tint * (Brightness * strength)).WithAlpha( 1 );
			_beam.Color = new Gradient( new Gradient.ColorFrame( 0, tint ), new Gradient.ColorFrame( 1, Color.Black ) );
		}
		var shown = _beamStrength > 0;
		if ( _beam.Enabled != shown ) _beam.Enabled = shown;
	}

	/// <summary>At full strength within 60 degrees of the beam's axis, and gone at 90. The shader also dims a hidden lamp.</summary>
	void UpdateHalo( float axisDistance, float facingCosine )
	{
		var fade = facingCosine > 0 ? facingCosine * 2 : 0;
		var strength = Math.Clamp( fade * fade, 0, 1 );
		var shown = strength > 0;
		if ( _halo.Enabled != shown ) _halo.Enabled = shown;
		if ( !shown ) return;
		var scale = Math.Clamp( Remap( axisDistance, BeamFadeDistance, Width * 0.5f, 1, 2 ), 1, 2 ) * HaloScale;
		_halo.Attributes.Set( "GlowSize", new Vector2( scale * 2 ) );
		_halo.Attributes.Set( "GlowTint", (Tint * (Brightness * strength)).WithAlpha( 1 ) );
	}

	void LayOutBeam( Vector3 origin, Vector3 forward )
	{
		_beamOrigin = origin;
		_beamForward = forward;
		if ( !_beam.IsValid() ) return;
		// Source fades the beam out over the length that is left
		var end = origin + forward * Length;
		if ( !IgnoreSolid && Scene.Trace.Ray( origin, end ).WithTag( "world" ).Run() is { Hit: true } hit ) end = hit.EndPosition;
		_beam.VectorPoints = [origin, end];
	}

	/// <summary>Source's RemapVal. Goes on past both ends.</summary>
	static float Remap( float value, float fromStart, float fromEnd, float toStart, float toEnd )
	{
		if ( fromStart == fromEnd ) return value >= fromEnd ? toEnd : toStart;
		return toStart + (toEnd - toStart) * (value - fromStart) / (fromEnd - fromStart);
	}

	public void TurnOn() => StartOn = true;

	public void TurnOff()
	{
		StartOn = false;
		if ( _beam.IsValid() ) _beam.Enabled = false;
		if ( _halo.IsValid() ) _halo.Enabled = false;
	}

	Doo.Block IMapInput.BuildInput( string input, string parameter, bool hasUser ) => input.ToLowerInvariant() switch
	{
		"lighton" => this.Call( nameof( TurnOn ) ),
		"lightoff" => this.Call( nameof( TurnOff ) ),
		_ => null
	};
}
