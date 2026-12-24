namespace Source1.Mcv;

// The interfaces through which the parts of this mount's gameplay meet: Weapons, Npcs, Objects and Vehicles, each a folder beside this one.
// One part implements an interface and another one asks for it, so neither names the other's classes. If a part's folder is deleted,
// whoever asks finds nothing and goes on. ITeamMember in Teams.cs and IPushShare in Weapon.Mcv.cs are two more.

/// <summary>
/// A gun that takes ammunition from a box set down against it. Implemented by MountedGun and VehicleTurret (Vehicles), and asked for by
/// SupplyBox (Weapons).
/// </summary>
internal interface ITakesAmmunition
{
	/// <summary>Refills the gun. Returns false when it was already full.</summary>
	bool Resupply();
}

/// <summary>
/// A vehicle of this mount, which takes more damage from a shell that pierces its armor well. Implemented by VehicleHealth (Vehicles), and
/// asked for by <see cref="ExplosiveRound"/>.
/// </summary>
internal interface IArmored
{
	/// <summary>Damages the vehicle where a shell hit it.</summary>
	/// <param name="damage">The shell's piercing damage (<see cref="ExplosiveRound.Piercing"/>).</param>
	/// <param name="attacker">Who fired the shell.</param>
	/// <param name="position">Where the shell hit.</param>
	void Pierce( float damage, GameObject attacker, Vector3 position );
}

/// <summary>
/// A seat whose sitter always looks the same way. Implemented by VehicleSeat (Vehicles), and asked for by SoldierAnimator (Npcs), which
/// aims a seated soldier's gun that way.
/// </summary>
internal interface IOutlook
{
	/// <summary>The point that whoever sits there looks at, or null for a seat without one.</summary>
	GameObject Outlook { get; }
}

/// <summary>
/// Marks an NPC who gets into a vehicle after the player they follow. Implemented by Soldier (Npcs), and asked for by VehicleCrew
/// (Vehicles).
/// </summary>
internal interface IRidesAlong;

/// <summary>
/// Marks an NPC who can't see through smoke. Implemented by Soldier and Zombie (Npcs), and asked for by <see cref="SmokeSight"/>.
/// </summary>
internal interface IBlindInSmoke;

/// <summary>
/// An NPC who may be small enough to run under a tripwire without setting it off. Implemented by Zombie and Animal (Npcs), and asked for by
/// Mine (Weapons).
/// </summary>
internal interface IPassesWires
{
	/// <summary>Whether the NPC is that small.</summary>
	bool PassesWires { get; }
}

/// <summary>
/// The uniform that makes a player look like one of the game's soldiers. Implemented by PlayerSoldier (Objects). Soldier (Npcs) asks for it
/// to tell friend from enemy, WeaponViewModel (Weapons) to show the uniform's arms, and GasMaskView (Weapons) because a soldier's body has
/// a gas mask of its own.
/// </summary>
internal interface IUniform
{
	/// <summary>Whether the player has a uniform on.</summary>
	bool IsWorn { get; }
	/// <summary>The soldier that is seen in place of the player's body. Null until it is loaded.</summary>
	SkinnedModelRenderer Body { get; }
	/// <summary>The color that the uniform is dyed, or white for the game's own color.</summary>
	Color Dye { get; }

	/// <summary>The uniform that a player has on, or null for a player in their own clothes.</summary>
	static IUniform Of( GameObject player ) => player?.GetComponent<IUniform>() is { IsWorn: true } uniform ? uniform : null;
}

/// <summary>
/// The one menu of this mount that can be on the screen at a time. Set by StandMenu (Objects), and read by SoldierStand (Objects) and
/// WeaponCard (Weapons), which hide what they draw while a menu is open.
/// </summary>
internal static class OpenMenu
{
	/// <summary>The menu that was opened last.</summary>
	internal static Component Current { get; set; }
	/// <summary>Whether that menu is still open.</summary>
	internal static bool IsThere => Current.IsValid();
}
