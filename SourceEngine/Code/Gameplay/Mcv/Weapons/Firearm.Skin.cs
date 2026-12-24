namespace Source1.Mcv;

/// <summary>A gun whose model comes in more than one skin. The player changes the skin with use and attack2.</summary>
public partial class Firearm : ISkinChoice
{
	/// <summary>The number of the skin that the player chose, or -1 for the one that the gun's script gives it.</summary>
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
