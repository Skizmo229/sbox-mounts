namespace Source1.Mcv;

/// <summary>A gun whose model has more than one skin. The player changes the skin with use + attack2.</summary>
public partial class Firearm : ISkinChoice
{
	/// <summary>Number of the skin that the player chose, or -1 for the script's.</summary>
	[Sync] public int SkinChoice { get; set; } = -1;
	int ISkinChoice.ChosenSkin => SkinChoice >= 0 ? SkinChoice : Script?.Skin ?? 0;
	bool HasSkins => Script is { SkinNames.Length: > 1 };

	void NextSkin( WeaponScriptData script )
	{
		var names = script.SkinNames;
		SkinChoice = (((ISkinChoice)this).ChosenSkin + 1) % names.Length;
		Hint.Show( Scene, $"{names[SkinChoice]} skin" );
	}
}
