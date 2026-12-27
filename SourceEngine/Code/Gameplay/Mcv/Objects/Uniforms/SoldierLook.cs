namespace Source1.Mcv;

/// <summary>How a soldier looks: the model, which has the face, and what is on it.</summary>
internal sealed record SoldierLook( string ModelPath, Outfit Outfit )
{
	/// <summary>Reads what a player has sent or saved. Null if the text is anything else.</summary>
	internal static SoldierLook Parse( string modelPath, string outfitJson )
	{
		if ( string.IsNullOrEmpty( modelPath ) || string.IsNullOrEmpty( outfitJson ) ) return null;
		return Json.TryDeserialize<Outfit>( outfitJson, out var outfit ) && outfit is not null ? new( modelPath, outfit ) : null;
	}
}
