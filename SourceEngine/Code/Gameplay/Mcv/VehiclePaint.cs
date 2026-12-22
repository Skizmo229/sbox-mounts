using System;

namespace Source1.Mcv;

/// <summary>
/// The colour that a vehicle is painted, which a player can change in the editor's inspector, or in the Sandbox game's menu on it (hold C and click it).
/// Only the paint takes it: most of the game's textures mark that in their alpha ($blendtintbybasealpha), and where they don't, the painted panels have
/// a material of their own in the vehicle's model.
/// </summary>
[Title( "Vehicle Paint" )]
[Category( "Military Conflict: Vietnam" )]
[Icon( "format_paint" )]
public sealed class VehiclePaint : Component
{
	/// <summary>As long as it is the one that the vehicle comes in, the game's own paint is left as it is.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Group( "Paint" )] public Color PaintColor { get; set; } = Color.White;

	/// <summary>The colour that it comes in, and the one that the paint has in the texture that takes on others.</summary>
	[Property, Hide] public Color Own { get; set; } = Color.White;
	[Property, Hide] public Color Base { get; set; } = Color.White;
	/// <summary>The material of its paint, by its name alone, and the whole path of the one that is used instead of that once it is painted.</summary>
	[Property, Hide] public string Material { get; set; }
	[Property, Hide] public string Repainted { get; set; }

	/// <summary>What the panels' own material is called after the one that they share with the rest.</summary>
	internal const string PanelSuffix = "_paint";

	Color? _shown;
	Material _painted;
	ModelRenderer _renderer;

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer || _shown == PaintColor && _renderer.IsValid() ) return;
		_renderer = GetComponent<ModelRenderer>();
		if ( !_renderer.IsValid() || _renderer.Model is not { IsError: false } ) return;
		_shown = PaintColor;
		var materials = _renderer.Materials;
		for ( var i = 0; i < materials.Count; i++ )
			if ( materials.GetOriginal( i ) is { } original && original.IsValid() && System.IO.Path.GetFileNameWithoutExtension( original.Name ).Equals( Material, StringComparison.OrdinalIgnoreCase ) )
				materials.SetOverride( i, (Color32)PaintColor == (Color32)Own ? null : Painted( original ) );
	}

	/// <summary>In its colour. The shader reads a tint as linear light, as it does the material's own $color2.</summary>
	Material Painted( Material original )
	{
		if ( !_painted.IsValid() )
		{
			var source = Repainted is null ? null : Sandbox.Material.Load( Repainted );
			_painted = (source.IsValid() ? source : original).CreateCopy();
		}
		var (color, texture) = (((Color32)PaintColor).ToColor( srgb: true ), ((Color32)Base).ToColor( srgb: true ));
		_painted.Set( "g_vSourceColorTint", new Color( color.r / texture.r, color.g / texture.g, color.b / texture.b ) );
		return _painted;
	}
}
