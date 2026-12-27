using System;

namespace Source1.Mcv;

/// <summary>
/// Skins of mounted models. Each is a material group named after the skin's number in the game's file: "Skin 0", "Skin 1" and so on.
/// </summary>
internal static class ModelSkins
{
	const string Prefix = "Skin ";

	internal static string NameOf( int skin ) => $"{Prefix}{skin}";

	internal static bool TryParse( string materialGroup, out int skin )
	{
		skin = 0;
		return materialGroup?.StartsWith( Prefix, StringComparison.Ordinal ) == true
			&& int.TryParse( materialGroup.AsSpan( Prefix.Length ), out skin );
	}

	/// <summary>Puts a skin on, or the model's first one if it doesn't have that skin.</summary>
	internal static void Set( SkinnedModelRenderer renderer, int skin )
	{
		var groups = Enumerable.Range( 0, renderer.Model.MaterialGroupCount ).Select( renderer.Model.GetMaterialGroupName ).ToArray();
		renderer.MaterialGroup = groups.Contains( NameOf( skin ) ) ? NameOf( skin ) : groups.FirstOrDefault();
	}
}
