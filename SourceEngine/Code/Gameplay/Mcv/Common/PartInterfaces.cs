namespace Source1.Mcv;

// Where the parts of the gameplay meet: Weapons, Npcs, Objects and Vehicles, each a folder beside this one. One part implements an
// interface and another asks for it, so neither names the other's classes. If a part's folder is deleted, whoever asks finds nothing and
// goes on. ITeamMember in Teams.cs and IPushScaled in SharedClasses/PushScaling.cs are two more.

/// <summary>A gun that takes ammunition from a box set down against it.</summary>
/// <remarks>MountedGun and VehicleTurret (Vehicles), for SupplyBox (Weapons).</remarks>
internal interface ITakesAmmunition
{
	/// <summary>False if the gun was already full.</summary>
	bool Resupply();
}

/// <summary>A vehicle of this mount, which takes extra damage from a shell that hits it.</summary>
/// <remarks>VehicleHealth (Vehicles), for <see cref="ExplosiveRound"/>.</remarks>
internal interface IArmoredVehicle
{
	/// <param name="damage">The shell's <see cref="ExplosiveRound.PiercingDamage"/>.</param>
	void TakePiercingDamage( float damage, GameObject attacker, Vector3 position );
}

/// <summary>A seat whose sitter always looks the same way, and aims a gun that way.</summary>
/// <remarks>VehicleSeat (Vehicles), for SoldierAnimator (Npcs).</remarks>
internal interface IFixedViewSeat
{
	/// <summary>What the sitter looks at, or null for a seat without such a point.</summary>
	GameObject LookTarget { get; }
}

/// <summary>Marks an NPC who gets into a vehicle after the player they follow.</summary>
/// <remarks>Soldier (Npcs), for VehicleCrew (Vehicles).</remarks>
internal interface IVehicleFollower;

/// <summary>Marks an NPC who can't see through smoke.</summary>
/// <remarks>Soldier and Zombie (Npcs), for <see cref="SmokeSightSystem"/>.</remarks>
internal interface IBlindInSmoke;

/// <summary>An NPC who may be small enough to run under a tripwire without setting it off.</summary>
/// <remarks>Zombie and Animal (Npcs), for Mine (Weapons).</remarks>
internal interface ITripwireEvader
{
	bool FitsUnderTripwires { get; }
}

/// <summary>The uniform that makes a player look like one of the game's soldiers.</summary>
/// <remarks>
/// PlayerSoldier (Objects), for two in Weapons: WeaponViewModel shows the uniform's arms, and GasMaskSystem leaves such players out,
/// because a soldier's body has a gas mask of its own.
/// </remarks>
internal interface IUniform
{
	bool IsWorn { get; }
	/// <summary>The soldier in place of the player's body. Null until it is loaded.</summary>
	SkinnedModelRenderer Body { get; }
	/// <summary>White for the game's own color.</summary>
	Color Dye { get; }

	/// <summary>Null for a player in their own clothes.</summary>
	static IUniform FindOn( GameObject player ) => player?.GetComponent<IUniform>() is { IsWorn: true } uniform ? uniform : null;
}
