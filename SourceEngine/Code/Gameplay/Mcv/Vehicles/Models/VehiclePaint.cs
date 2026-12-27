using System;

namespace Source1.Mcv;

/// <summary>
/// The color of a vehicle, which players can change in the editor's inspector or in the Sandbox game's menu on the vehicle (hold C and
/// click it). Only the paint takes it: most of the game's textures mark that in their alpha ($blendtintbybasealpha). Where they don't, the
/// painted panels have a material of their own in the vehicle's model.
/// </summary>
[Title( "Vehicle Paint" )]
[Category( "Military Conflict: Vietnam" )]
[Icon( "format_paint" )]
public sealed class VehiclePaint : Component
{
	/// <summary>Added to a material's name for the one that only its painted panels have.</summary>
	internal const string PanelSuffix = "_paint";

	/// <summary>The color of the vehicle's paint. The color that the vehicle comes in leaves the game's own paint as it is.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Group( "Paint" )]
	public Color PaintColor { get; set; } = Color.White;

	/// <summary>The color that the vehicle comes in.</summary>
	[Property, Hide] public Color OriginalColor { get; set; } = Color.White;
	/// <summary>The color of the paint in the texture that is tinted.</summary>
	[Property, Hide] public Color TextureColor { get; set; } = Color.White;
	/// <summary>The material that has the paint, without its folder.</summary>
	[Property, Hide] public string MaterialName { get; set; }
	/// <summary>Path of the material that is used instead once the vehicle is painted, if there is one.</summary>
	[Property, Hide] public string RepaintMaterial { get; set; }

	Color? _appliedColor;
	Material _paintedMaterial;
	ModelRenderer _renderer;

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer || _appliedColor == PaintColor && _renderer.IsValid() ) return;
		_renderer = GetComponent<ModelRenderer>();
		if ( !_renderer.IsValid() || _renderer.Model is not { IsError: false } ) return;
		_appliedColor = PaintColor;
		var materials = _renderer.Materials;
		for ( var i = 0; i < materials.Count; i++ )
		{
			if ( materials.GetOriginal( i ) is not { } original || !original.IsValid() ) continue;
			var name = System.IO.Path.GetFileNameWithoutExtension( original.Name );
			if ( !name.Equals( MaterialName, StringComparison.OrdinalIgnoreCase ) ) continue;
			materials.SetOverride( i, (Color32)PaintColor == (Color32)OriginalColor ? null : GetPaintedMaterial( original ) );
		}
	}

	/// <summary>
	/// The paint's material in the vehicle's color. The shader takes a tint as linear light, as it does the material's own $color2.
	/// </summary>
	Material GetPaintedMaterial( Material original )
	{
		if ( !_paintedMaterial.IsValid() )
		{
			var source = RepaintMaterial is null ? null : Sandbox.Material.Load( RepaintMaterial );
			_paintedMaterial = (source.IsValid() ? source : original).CreateCopy();
		}
		// The shader multiplies the tint by the texture, so the texture's own color is divided out.
		var (color, texture) = (((Color32)PaintColor).ToColor( srgb: true ), ((Color32)TextureColor).ToColor( srgb: true ));
		_paintedMaterial.Set( "g_vSourceColorTint", new Color( color.r / texture.r, color.g / texture.g, color.b / texture.b ) );
		return _paintedMaterial;
	}
}
