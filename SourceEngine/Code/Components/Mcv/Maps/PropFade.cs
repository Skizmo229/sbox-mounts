using System;
using System.Runtime.CompilerServices;

namespace Source1;

/// <summary>Hides a prop beyond the distance that the map gives it, and fades it out before that, as the game does.</summary>
[Title( "Source Prop Fade" ), Category( "Source Engine" )]
public sealed class PropFade : Component
{
	/// <summary>Number of opacities in a fade, so that a prop isn't updated every frame.</summary>
	const float OpacitySteps = 64;

	/// <summary>Distance in inches beyond which the prop is hidden.</summary>
	[Property] public float EndDistance { get; set; }
	/// <summary>Where the fade starts. A negative number counts back from the end. If it isn't before the end, there is no fade.</summary>
	[Property] public float StartDistance { get; set; }

	static readonly ConditionalWeakTable<Material, Material> _translucentCopies = new();
	ModelRenderer _renderer;
	/// <summary>What the fields below are about. The engine can replace it.</summary>
	SceneObject _sceneObject;
	Vector3? _staticPosition;
	float _opacity = 1;
	bool _isTranslucent;

	/// <summary>A guest gets the renderer as the host has it, and the prop may be fading there.</summary>
	protected override void OnEnabled()
	{
		if ( GetComponentInChildren<ModelRenderer>( true ) is not { } renderer ) return;
		for ( var i = 0; i < renderer.Materials.Count; i++ )
			if ( renderer.Materials.HasOverride( i ) ) renderer.Materials.SetOverride( i, null );
	}

	/// <param name="distanceScale">1, or less through a scope.</param>
	internal void UpdateFade( Vector3 eye, float distanceScale )
	{
		if ( !_renderer.IsValid() ) _renderer = GetComponentInChildren<ModelRenderer>( true );
		if ( _renderer?.SceneObject is not { } sceneObject || !sceneObject.IsValid() ) return;
		if ( sceneObject != _sceneObject ) (_sceneObject, _opacity, _isTranslucent) = (sceneObject, 1, false);
		var position = _staticPosition ?? WorldPosition;
		if ( GameObject.IsStatic ) _staticPosition = position;
		var opacity = ComputeOpacity( position.DistanceSquared( eye ) * distanceScale * distanceScale );
		if ( sceneObject.RenderingEnabled != opacity > 0 ) sceneObject.RenderingEnabled = opacity > 0;
		if ( opacity == _opacity ) return;
		_opacity = opacity;
		if ( opacity <= 0 ) return;
		SetTranslucent( opacity < 1 );
		sceneObject.ColorTint = _renderer.Tint.WithAlphaMultiplied( opacity );
	}

	/// <summary>By the game's rule, linear in the square of the distance.</summary>
	float ComputeOpacity( float distanceSquared )
	{
		var end = EndDistance * EndDistance;
		if ( distanceSquared >= end ) return 0;
		var start = StartDistance < 0 ? Math.Max( EndDistance + StartDistance, 0 ) : StartDistance;
		if ( start >= EndDistance || distanceSquared <= start * start ) return 1;
		return MathF.Ceiling( (end - distanceSquared) / (end - start * start) * OpacitySteps ) / OpacitySteps;
	}

	void SetTranslucent( bool translucent )
	{
		if ( _isTranslucent == translucent || _renderer.Model is not { IsError: false } model ) return;
		_isTranslucent = translucent;
		var materials = string.IsNullOrEmpty( _renderer.MaterialGroup )
			? [.. model.Materials]
			: model.GetMaterials( _renderer.MaterialGroup ).ToArray();
		for ( var i = 0; i < materials.Length; i++ )
			if ( materials[i] is { } material && SourceMaterialBuilder.IsSurfaceShader( material )
				&& material.GetFeature( "F_TRANSLUCENT" ) == 0 && material.GetFeature( "F_ADDITIVE_BLEND" ) == 0 )
				_renderer.Materials.SetOverride( i, translucent ? _translucentCopies.GetValue( material, CreateTranslucentCopy ) : null );
	}

	static Material CreateTranslucentCopy( Material original )
	{
		var material = original.CreateCopy();
		var isCutout = original.GetFeature( "F_ALPHA_TEST" ) != 0;
		material.SetFeature( "F_ALPHA_TEST", 0 );
		material.SetFeature( "F_TRANSLUCENT", 1 );
		// Only a cutout has its opacity in the alpha. Other textures have something else there, such as how shiny the surface is.
		material.Set( "g_flSourceUseBaseAlpha", isCutout );
		material.Attributes.Set( "alphatest", 0 );
		material.Attributes.Set( "translucent", 1 );
		return material;
	}

	protected override void OnDisabled()
	{
		if ( !_sceneObject.IsValid() || !_renderer.IsValid() ) return;
		SetTranslucent( false );
		_sceneObject.ColorTint = _renderer.Tint;
		_sceneObject.RenderingEnabled = _renderer.Enabled;
		_opacity = 1;
	}
}
