using System;

namespace Source1.Mcv;

/// <summary>
/// The color that a vehicle is painted, which a player can change in the editor's inspector, or in the Sandbox game's menu on it (hold C
/// and click it). Only the paint takes it: most of the game's textures mark that in their alpha ($blendtintbybasealpha), and where they
/// don't, the painted panels have a material of their own in the vehicle's model.
/// </summary>
[Title( "Vehicle Paint" )]
[Category( "Military Conflict: Vietnam" )]
[Icon( "format_paint" )]
public sealed class VehiclePaint : Component
{
	/// <summary>The color of the vehicle's paint. The color that the vehicle comes in leaves the game's own paint as it is.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Group( "Paint" )]
	public Color PaintColor { get; set; } = Color.White;

	/// <summary>The color that the vehicle comes in.</summary>
	[Property, Hide] public Color Own { get; set; } = Color.White;
	/// <summary>The color of the paint in the texture that takes on other colors.</summary>
	[Property, Hide] public Color Base { get; set; } = Color.White;
	/// <summary>Name of the material that has the paint, without its folder.</summary>
	[Property, Hide] public string Material { get; set; }
	/// <summary>Path of the material that is used instead once the vehicle is painted, if there is one.</summary>
	[Property, Hide] public string Repainted { get; set; }

	/// <summary>What is added to a material's name for the one that only its painted panels have.</summary>
	internal const string PanelSuffix = "_paint";

	/// <summary>The color that is shown.</summary>
	Color? _shown;
	/// <summary>The material in that color.</summary>
	Material _painted;
	ModelRenderer _renderer;

	/// <summary>Paints the vehicle when its color has changed.</summary>
	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer || _shown == PaintColor && _renderer.IsValid() ) return;
		_renderer = GetComponent<ModelRenderer>();
		if ( !_renderer.IsValid() || _renderer.Model is not { IsError: false } ) return;
		_shown = PaintColor;
		var materials = _renderer.Materials;
		for ( var i = 0; i < materials.Count; i++ )
		{
			if ( materials.GetOriginal( i ) is not { } original || !original.IsValid() ) continue;
			var name = System.IO.Path.GetFileNameWithoutExtension( original.Name );
			if ( !name.Equals( Material, StringComparison.OrdinalIgnoreCase ) ) continue;
			materials.SetOverride( i, (Color32)PaintColor == (Color32)Own ? null : Painted( original ) );
		}
	}

	/// <summary>
	/// The material of the paint in the vehicle's color. The shader reads a tint as linear light, as it does the material's own $color2.
	/// </summary>
	Material Painted( Material original )
	{
		if ( !_painted.IsValid() )
		{
			var source = Repainted is null ? null : Sandbox.Material.Load( Repainted );
			_painted = (source.IsValid() ? source : original).CreateCopy();
		}
		// The tint is multiplied by the color that the texture has already.
		var (color, texture) = (((Color32)PaintColor).ToColor( srgb: true ), ((Color32)Base).ToColor( srgb: true ));
		_painted.Set( "g_vSourceColorTint", new Color( color.r / texture.r, color.g / texture.g, color.b / texture.b ) );
		return _painted;
	}
}
