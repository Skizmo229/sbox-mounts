using System;
using System.Runtime.CompilerServices;

namespace Source1;

/// <summary>
/// Hides a prop beyond the distance that the map gives it. Over the last stretch before that the prop gets more and more see-through, as in
/// the game.
/// </summary>
[Title( "Source Prop Fade" ), Category( "Source Engine" )]
public sealed class PropFade : Component
{
	/// <summary>The distance from the viewer beyond which the prop is gone, in inches.</summary>
	[Property] public float Distance { get; set; }
	/// <summary>
	/// The distance up to which the prop is whole, in inches. A negative number counts back from <see cref="Distance"/>. If it isn't below
	/// <see cref="Distance"/>, the prop disappears all at once.
	/// </summary>
	[Property] public float Start { get; set; }

	/// <summary>How many steps of opacity a prop fades in, so that it isn't updated every frame.</summary>
	const float Steps = 64;
	/// <summary>The see-through copy of each material that a fading prop needed.</summary>
	static readonly ConditionalWeakTable<Material, Material> SeeThrough = new();
	ModelRenderer _renderer;
	/// <summary>The scene object that the three fields below are about. The engine can replace it.</summary>
	SceneObject _drawn;
	/// <summary>Position of a prop that never moves.</summary>
	Vector3? _place;
	/// <summary>The opacity that the prop was last drawn with, from 0 to 1.</summary>
	float _shown = 1;
	/// <summary>Whether the prop has its see-through materials on.</summary>
	bool _swapped;

	/// <summary>
	/// Takes off any see-through materials. A player who joins gets the renderer as the host has it, and the prop may be fading there.
	/// </summary>
	protected override void OnEnabled()
	{
		if ( GetComponentInChildren<ModelRenderer>( true ) is not { } renderer ) return;
		for ( var i = 0; i < renderer.Materials.Count; i++ )
			if ( renderer.Materials.HasOverride( i ) ) renderer.Materials.SetOverride( i, null );
	}

	/// <summary>Shows, fades or hides the prop for a viewer.</summary>
	/// <param name="eye">Where the viewer looks from.</param>
	/// <param name="zoom">What to multiply distances by: 1, or less through a scope.</param>
	internal void UpdateFor( Vector3 eye, float zoom )
	{
		if ( !_renderer.IsValid() ) _renderer = GetComponentInChildren<ModelRenderer>( true );
		if ( _renderer?.SceneObject is not { } prop || !prop.IsValid() ) return;
		if ( prop != _drawn ) (_drawn, _shown, _swapped) = (prop, 1, false);
		var place = _place ?? WorldPosition;
		if ( GameObject.IsStatic ) _place = place;
		var shown = Opacity( place.DistanceSquared( eye ) * zoom * zoom );
		if ( prop.RenderingEnabled != shown > 0 ) prop.RenderingEnabled = shown > 0;
		if ( shown == _shown ) return;
		_shown = shown;
		if ( shown <= 0 ) return;
		Swap( shown < 1 );
		prop.ColorTint = _renderer.Tint.WithAlphaMultiplied( shown );
	}

	/// <summary>The prop's opacity at a squared distance. By the game's own rule it falls evenly with the square of the distance.</summary>
	float Opacity( float squared )
	{
		var end = Distance * Distance;
		if ( squared >= end ) return 0;
		var start = Start < 0 ? Math.Max( Distance + Start, 0 ) : Start;
		if ( start >= Distance || squared <= start * start ) return 1;
		return MathF.Ceiling( (end - squared) / (end - start * start) * Steps ) / Steps;
	}

	/// <summary>Puts the see-through copies of the prop's solid materials on, or takes them off.</summary>
	void Swap( bool seeThrough )
	{
		if ( _swapped == seeThrough || _renderer.Model is not { IsError: false } model ) return;
		_swapped = seeThrough;
		var materials = string.IsNullOrEmpty( _renderer.MaterialGroup )
			? [.. model.Materials]
			: model.GetMaterials( _renderer.MaterialGroup ).ToArray();
		for ( var i = 0; i < materials.Length; i++ )
			if ( materials[i] is { } material && SourceMaterialBuilder.IsSurfaceShader( material )
				&& material.GetFeature( "F_TRANSLUCENT" ) == 0 && material.GetFeature( "F_ADDITIVE_BLEND" ) == 0 )
				_renderer.Materials.SetOverride( i, seeThrough ? SeeThrough.GetValue( material, MakeSeeThrough ) : null );
	}

	static Material MakeSeeThrough( Material original )
	{
		var material = original.CreateCopy();
		var cutout = original.GetFeature( "F_ALPHA_TEST" ) != 0;
		material.SetFeature( "F_ALPHA_TEST", 0 );
		material.SetFeature( "F_TRANSLUCENT", 1 );
		// Only a cutout's texture has opacity in its alpha. In other textures alpha holds something else, such as how shiny the surface is.
		material.Set( "g_flSourceUseBaseAlpha", cutout );
		material.Attributes.Set( "alphatest", 0 );
		material.Attributes.Set( "translucent", 1 );
		return material;
	}

	protected override void OnDisabled()
	{
		if ( !_drawn.IsValid() || !_renderer.IsValid() ) return;
		Swap( false );
		_drawn.ColorTint = _renderer.Tint;
		_drawn.RenderingEnabled = _renderer.Enabled;
		_shown = 1;
	}
}

/// <summary>Updates every <see cref="PropFade"/> of a scene once a frame, for this player's view.</summary>
public sealed class PropFades : GameObjectSystem<PropFades>
{
	public PropFades( Scene scene ) : base( scene ) => Listen( Stage.FinishUpdate, 70, UpdateFades, nameof( PropFades ) );

	void UpdateFades()
	{
		if ( Application.IsDedicatedServer || !Game.IsPlaying || Scene.Camera is not { IsValid: true } camera ) return;
		var eye = camera.WorldPosition;
		// A narrower view than the player's usual one, as through a scope, brings everything nearer.
		var zoom = Math.Min(
			MathF.Tan( camera.FieldOfView.DegreeToRadian() / 2 ) / MathF.Tan( Preferences.FieldOfView.DegreeToRadian() / 2 ), 1 );
		foreach ( var fade in Scene.GetAll<PropFade>() ) fade.UpdateFor( eye, zoom );
	}
}
