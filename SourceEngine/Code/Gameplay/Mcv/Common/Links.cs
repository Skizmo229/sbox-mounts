namespace Source1.Mcv;

// What one part of the game's gameplay knows of another without needing it: a folder beside this one can be deleted, and whoever looks for
// these in the others then finds none.

/// <summary>A gun that a box of ammunition refills when it's set down against it.</summary>
internal interface ITakesAmmunition
{
	/// <summary>False when it's full already.</summary>
	bool Resupply();
}

/// <summary>A vehicle of the game's, which a shell that hits it hurts by how well the shell pierces.</summary>
internal interface IArmored
{
	void Pierce( float damage, GameObject attacker, Vector3 position );
}

/// <summary>A seat that whoever sits in it looks out of one way.</summary>
internal interface IOutlook
{
	GameObject Outlook { get; }
}

/// <summary>An NPC who gets into a vehicle after the player they follow.</summary>
internal interface IRidesAlong;

/// <summary>An NPC who can't see through smoke.</summary>
internal interface IBlindInSmoke;

/// <summary>Someone who may be small enough to run under a tripwire.</summary>
internal interface IPassesWires
{
	bool PassesWires { get; }
}

/// <summary>The clothes that make a player look like one of the game's soldiers.</summary>
internal interface IUniform
{
	bool IsWorn { get; }
	/// <summary>The soldier that is seen in place of the player's body, once it's there.</summary>
	SkinnedModelRenderer Body { get; }
	/// <summary>The colour of the uniform, or white for the game's own.</summary>
	Color Dye { get; }

	/// <summary>What a player has on, or null for their own clothes.</summary>
	static IUniform Of( GameObject player ) => player?.GetComponent<IUniform>() is { IsWorn: true } uniform ? uniform : null;
}

/// <summary>The one menu of this mount's that can be on the screen, which everything else drawn there makes room for.</summary>
internal static class OpenMenu
{
	internal static Component Current { get; set; }
	internal static bool IsThere => Current.IsValid();
}
