namespace Source1.Mcv;

/// <summary>A weapon whose player can change the skin of its model, as with the smoke grenades and a few guns.</summary>
interface ISkinChoice
{
	/// <summary>Number of the skin that the weapon has now.</summary>
	int ChosenSkin { get; }
}
