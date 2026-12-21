namespace Source1.Mcv;

/// <summary>A gun whose model comes in more than one skin, which use and attack2 change between.</summary>
public partial class Firearm : ISkinChoice
{
	/// <summary>The skin it was changed to, or less than nothing for the one its script gives.</summary>
	[Sync] public int SkinChoice { get; set; } = -1;

	int ISkinChoice.ChosenSkin => SkinChoice >= 0 ? SkinChoice : Script?.Skin ?? 0;

	/// <summary>Whether its script names more than one skin to choose from.</summary>
	bool HasSkins => Script is { SkinNames.Length: > 1 };

	void NextSkin( ScriptWeapon script )
	{
		var names = script.SkinNames;
		SkinChoice = (((ISkinChoice)this).ChosenSkin + 1) % names.Length;
		Hint.Show( Scene, $"{names[SkinChoice]} skin" );
	}
}
