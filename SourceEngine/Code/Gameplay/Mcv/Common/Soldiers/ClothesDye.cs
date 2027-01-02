namespace Source1.Mcv;

/// <summary>
/// The color of the clothes on a model of a zombie or a civilian that a player has spawned. It can be changed in the Sandbox game's menu on
/// the model (hold C and click it). The menu's own tint colors skin and blood as well.
/// </summary>
[Title( "Clothes" ), Category( "Military Conflict: Vietnam" ), Icon( "checkroom" )]
public sealed class ClothesDye : Component
{
	/// <summary>White leaves the game's own color.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Group( "Clothes" )] public Color ClothesColor { get; set; } = Color.White;

	Color _appliedColor = Color.White;
	Model _appliedModel;

	protected override void OnUpdate()
	{
		if ( Application.IsDedicatedServer || GetComponent<ModelRenderer>() is not { IsValid: true } renderer ) return;
		if ( renderer.Model == _appliedModel && ClothesColor == _appliedColor ) return;
		(_appliedModel, _appliedColor) = (renderer.Model, ClothesColor);
		ClothDye.Apply( renderer, ClothesColor, MountContent.Of( renderer.Model ) );
	}
}
