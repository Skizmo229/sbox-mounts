namespace Source1.Mcv;

/// <summary>
/// Something that equips players as soldiers of one of the game's armies: a <see cref="UniformLocker"/> or a <see cref="LoadoutCrate"/>.
/// Whoever presses use on it gets a menu (<see cref="StationMenu"/>), which asks the host for what they chose.
/// </summary>
public abstract class EquipmentStation : Component, Component.IPressable
{
	/// <summary>The classes of soldier. They differ in their weapons, their gear, and the hats and uniforms that they can have.</summary>
	public enum Classes { Any, Assault, Medic, Gunner, Sniper, Engineer, Radioman }

	/// <summary>Added to the players' reach on the host, in inches, because they may have moved since they chose.</summary>
	const float ReachTolerance = 64;

	/// <summary>The army, by its <see cref="Mcv.Army.Id"/>.</summary>
	[Property] public string ArmyId { get; set; }
	/// <summary>The only class that can be chosen here, or Any for all of them.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost )] public Classes Class { get; set; }

	internal Army Army => Army.Find( ArmyId );
	/// <summary>The class by its name in the game's files, or null for any.</summary>
	internal string Role => Class == Classes.Any ? null : Class.ToString().ToLowerInvariant();

	private protected abstract void ToggleMenu( PlayerController player );
	/// <summary>For a player who looks at the station.</summary>
	private protected abstract IPressable.Tooltip Prompt { get; }

	static PlayerController FindPlayer( IPressable.Event e ) => e.Source?.GetComponentInParent<PlayerController>();

	bool IPressable.CanPress( IPressable.Event e ) => FindPlayer( e ).IsValid();

	// The prompt would be drawn over an open menu.
	IPressable.Tooltip? IPressable.GetTooltip( IPressable.Event e ) => ActiveMenu.IsOpen ? null : Prompt;

	bool IPressable.Press( IPressable.Event e )
	{
		ToggleMenu( FindPlayer( e ) );
		return true;
	}

	internal bool IsInReach( PlayerController player ) => PlayerRequest.IsInReach( player, GameObject );

	/// <summary>For the host. Null if someone asks in another player's name or is too far away.</summary>
	/// <param name="source">The player's object, as sent by their machine.</param>
	private protected PlayerController GetValidCaller( GameObject source ) =>
		PlayerRequest.FindSender( source ) is { } player && PlayerRequest.IsInReach( player, GameObject, ReachTolerance ) ? player : null;
}
