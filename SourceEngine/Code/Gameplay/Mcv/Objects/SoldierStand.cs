using System;

namespace Source1.Mcv;

/// <summary>Something that fits players out as soldiers of one of the game's armies. Whoever presses use on it gets a menu to choose from.</summary>
public abstract class SoldierStand : Component, Component.IPressable
{
	/// <summary>The classes of soldier, who differ in their weapons, their gear, and the hats and uniforms they may have.</summary>
	public enum Classes { Any, Assault, Medic, Gunner, Sniper, Engineer, Radioman }

	/// <summary>The army, by its name in <see cref="Mcv.Army"/>.</summary>
	[Property] public string Side { get; set; }
	/// <summary>The class of soldier that it's for.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost )] public Classes Class { get; set; }

	/// <summary>How much further away the host still takes someone to be there, as they may have moved since they chose.</summary>
	const float Leeway = 64;

	internal Army Army => Army.Of( Side );
	/// <summary>The class by its name in the game's files, or null for any.</summary>
	internal string Role => Class == Classes.Any ? null : Class.ToString().ToLowerInvariant();

	/// <summary>Opens the menu for the player at this screen, or closes it.</summary>
	private protected abstract void Open( PlayerController player );
	private protected abstract IPressable.Tooltip Prompt { get; }

	static PlayerController PlayerOf( IPressable.Event e ) => e.Source?.GetComponentInParent<PlayerController>();

	internal bool IsInReach( PlayerController player, float leeway = 0 )
	{
		var eye = player.EyeTransform.Position;
		return eye.Distance( GameObject.GetBounds().ClosestPoint( eye ) ) <= player.ReachLength + leeway;
	}

	bool IPressable.CanPress( IPressable.Event e ) => PlayerOf( e ).IsValid();

	// The prompt would be drawn over the menu.
	IPressable.Tooltip? IPressable.GetTooltip( IPressable.Event e ) => OpenMenu.IsThere ? null : Prompt;

	bool IPressable.Press( IPressable.Event e )
	{
		Open( PlayerOf( e ) );
		return true;
	}

	/// <summary>The player who asks the host for something, if it's their own and they are there.</summary>
	private protected PlayerController Caller( GameObject source ) => source?.Root.GetComponent<PlayerController>() is { } player
		&& (Rpc.Caller is null || player.Network.Owner == Rpc.Caller) && IsInReach( player, Leeway ) ? player : null;
}
