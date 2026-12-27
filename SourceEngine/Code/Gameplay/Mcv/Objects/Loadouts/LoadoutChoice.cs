namespace Source1.Mcv;

/// <summary>What one soldier carries: a class, and for each slot the script name of a weapon, or null for nothing.</summary>
internal sealed record LoadoutChoice( string Role, string Primary, string Secondary, string Melee,
	string Explosive1, string Explosive2, string Equipment, string Accessory )
{
	/// <summary>Reads what a player has sent or saved. Null if the text is anything else.</summary>
	internal static LoadoutChoice Parse( string text ) =>
		!string.IsNullOrEmpty( text ) && Json.TryDeserialize<LoadoutChoice>( text, out var loadout ) ? loadout : null;
}
