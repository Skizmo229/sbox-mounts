using System;
using System.Runtime.CompilerServices;

namespace Source1;

/// <summary>How far away the map shows a prop. The game makes it more and more see-through over the last stretch, and so does this.</summary>
[Title( "Source Prop Fade" ), Category( "Source Engine" )]
public sealed class PropFade : Component
{
	/// <summary>From here on it's gone.</summary>
	[Property] public float Distance { get; set; }
	/// <summary>Up to here it's whole. Without a stretch between the two it goes all at once.</summary>
	[Property] public float Start { get; set; }

	const float Steps = 64;
	static readonly ConditionalWeakTable<Material, Material> SeeThrough = new();
	ModelRenderer _renderer;
	SceneObject _drawn;
	Vector3? _place;
	float _shown = 1;
	bool _swapped;

	/// <summary>Someone who joins gets the renderer as the host has it, which may be half gone there.</summary>
	protected override void OnEnabled()
	{
		if ( GetComponentInChildren<ModelRenderer>( true ) is not { } renderer ) return;
		for ( var i = 0; i < renderer.Materials.Count; i++ )
			if ( renderer.Materials.HasOverride( i ) ) renderer.Materials.SetOverride( i, null );
	}

	internal void Look( Vector3 eye, float zoom )
	{
		if ( !_renderer.IsValid() ) _renderer = GetComponentInChildren<ModelRenderer>( true );
		if ( _renderer?.SceneObject is not { } prop || !prop.IsValid() ) return;
		if ( prop != _drawn ) (_drawn, _shown, _swapped) = (prop, 1, false);
		var place = _place ?? WorldPosition;
		if ( GameObject.IsStatic ) _place = place;
		var shown = Share( place.DistanceSquared( eye ) * zoom * zoom );
		if ( prop.RenderingEnabled != shown > 0 ) prop.RenderingEnabled = shown > 0;
		if ( shown == _shown ) return;
		_shown = shown;
		if ( shown <= 0 ) return;
		Swap( shown < 1 );
		prop.ColorTint = _renderer.Tint.WithAlphaMultiplied( shown );
	}

	/// <summary>How much of it is there at a distance, by the game's own rule: it goes with the square of the distance.</summary>
	float Share( float squared )
	{
		var end = Distance * Distance;
		if ( squared >= end ) return 0;
		var start = Start < 0 ? Math.Max( Distance + Start, 0 ) : Start;
		if ( start >= Distance || squared <= start * start ) return 1;
		return MathF.Ceiling( (end - squared) / (end - start * start) * Steps ) / Steps;
	}

	void Swap( bool seeThrough )
	{
		if ( _swapped == seeThrough || _renderer.Model is not { IsError: false } model ) return;
		_swapped = seeThrough;
		var materials = string.IsNullOrEmpty( _renderer.MaterialGroup ) ? [.. model.Materials] : model.GetMaterials( _renderer.MaterialGroup ).ToArray();
		for ( var i = 0; i < materials.Length; i++ )
			if ( materials[i] is { } material && SourceMaterialBuilder.IsSurfaceShader( material ) && material.GetFeature( "F_TRANSLUCENT" ) == 0 && material.GetFeature( "F_ADDITIVE_BLEND" ) == 0 )
				_renderer.Materials.SetOverride( i, seeThrough ? SeeThrough.GetValue( material, MakeSeeThrough ) : null );
	}

	static Material MakeSeeThrough( Material original )
	{
		var material = original.CreateCopy();
		var cutout = original.GetFeature( "F_ALPHA_TEST" ) != 0;
		material.SetFeature( "F_ALPHA_TEST", 0 );
		material.SetFeature( "F_TRANSLUCENT", 1 );
		// Only a cutout's texture says what is there. In others that channel holds something else, such as how much shines.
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

/// <summary>Leaves out the props that are too far away to be seen, and brings them back.</summary>
public sealed class PropFades : GameObjectSystem<PropFades>
{
	public PropFades( Scene scene ) : base( scene ) => Listen( Stage.FinishUpdate, 70, Look, nameof( PropFades ) );

	void Look()
	{
		if ( Application.IsDedicatedServer || !Game.IsPlaying || Scene.Camera is not { IsValid: true } camera ) return;
		var eye = camera.WorldPosition;
		// Through a scope everything is nearer.
		var zoom = Math.Min( MathF.Tan( camera.FieldOfView.DegreeToRadian() / 2 ) / MathF.Tan( Preferences.FieldOfView.DegreeToRadian() / 2 ), 1 );
		foreach ( var fade in Scene.GetAll<PropFade>() ) fade.Look( eye, zoom );
	}
}
