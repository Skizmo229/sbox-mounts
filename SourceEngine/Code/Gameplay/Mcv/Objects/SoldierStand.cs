using System;

namespace Source1.Mcv;

/// <summary>
/// Something that equips players as soldiers of one of the game's armies. Whoever presses use on it gets a menu to choose from.
/// </summary>
public abstract class SoldierStand : Component, Component.IPressable
{
	/// <summary>The classes of soldier. They differ in their weapons, their gear, and the hats and uniforms that they can have.</summary>
	public enum Classes { Any, Assault, Medic, Gunner, Sniper, Engineer, Radioman }

	/// <summary>The army, by the name that <see cref="Mcv.Army"/> has for it.</summary>
	[Property] public string Side { get; set; }
	/// <summary>The only class that can be chosen here, or Any for all of them.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost )] public Classes Class { get; set; }

	/// <summary>
	/// How much farther than their reach the host lets a player be from the stand, in inches. They may have moved since they chose.
	/// </summary>
	const float Leeway = 64;

	internal Army Army => Army.Of( Side );
	/// <summary>The class by its name in the game's files, or null for any.</summary>
	internal string Role => Class == Classes.Any ? null : Class.ToString().ToLowerInvariant();

	/// <summary>Opens the menu for the player at this screen, or closes it if it is open.</summary>
	private protected abstract void Open( PlayerController player );
	/// <summary>What the screen says to a player who looks at the stand.</summary>
	private protected abstract IPressable.Tooltip Prompt { get; }

	static PlayerController PlayerOf( IPressable.Event e ) => e.Source?.GetComponentInParent<PlayerController>();

	/// <summary>Whether a player is near enough to use the stand.</summary>
	/// <param name="leeway">How much farther away they may be, in inches.</param>
	internal bool IsInReach( PlayerController player, float leeway = 0 )
	{
		var eye = player.EyeTransform.Position;
		return eye.Distance( GameObject.GetBounds().ClosestPoint( eye ) ) <= player.ReachLength + leeway;
	}

	bool IPressable.CanPress( IPressable.Event e ) => PlayerOf( e ).IsValid();

	// Without this, the prompt would be drawn over the open menu.
	IPressable.Tooltip? IPressable.GetTooltip( IPressable.Event e ) => OpenMenu.IsThere ? null : Prompt;

	bool IPressable.Press( IPressable.Event e )
	{
		Open( PlayerOf( e ) );
		return true;
	}

	/// <summary>
	/// The player who asks the host for something. Null if someone asks in another player's name, or is too far from the stand.
	/// </summary>
	private protected PlayerController Caller( GameObject source )
	{
		if ( source?.Root.GetComponent<PlayerController>() is not { } player ) return null;
		var isTheirs = Rpc.Caller is null || player.Network.Owner == Rpc.Caller;
		return isTheirs && IsInReach( player, Leeway ) ? player : null;
	}
}
