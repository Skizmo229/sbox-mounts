using System;

namespace Source1.Mcv;

/// <summary>
/// What medical and ammunition boxes do for people. The amounts of health are the game's, for someone who has a hundred at the most.
/// </summary>
// Without the attribute, the games of other players can't find the method below that the host calls on them.
[Library]
static class Aid
{
	/// <summary>The health that a box or morphine gives to the one who uses it from their hands.</summary>
	internal const float Kit = 50;
	/// <summary>The kinds of weapon that boxes tell apart. None is for a weapon that boxes don't refill.</summary>
	enum Kinds { None, Gun, Launcher, Grenade }

	static Kinds KindOf( Weapon weapon ) => (weapon.Setup.Data as ScriptWeapon)?.WeaponType?.ToLowerInvariant() switch
	{
		"pistol" or "revolver" or "machinepistol" or "submachinegun" or "rifle" or "carbine" or "battlerifle" or "boltactionrifle"
			or "sniperrifle" or "shotgun" or "machinegun" or "ptrd" or "crossbow" or "flaregun" or "c4" => Kinds.Gun,
		"rocketlauncher" or "grenadelauncher" or "riflegrenade" => Kinds.Launcher,
		"grenade" or "smokegrenade" => Kinds.Grenade,
		_ => Kinds.None
	};

	/// <summary>Everyone alive whom boxes can help: the players and the game's own soldiers.</summary>
	internal static IEnumerable<GameObject> People( Scene scene )
	{
		var players = scene.GetAllComponents<PlayerController>().Select( player => player.GameObject );
		var soldiers = scene.GetAllComponents<IFighter>().OfType<Component>().Select( soldier => soldier.GameObject );
		return players.Concat( soldiers ).Where( person => Npcs.HealthOf( person ) is { Health: > 0 } );
	}

	/// <summary>Whether one of two people fights the other. Players among themselves don't count as enemies.</summary>
	internal static bool AreEnemies( GameObject one, GameObject other )
	{
		return Hates( one, other ) || Hates( other, one );

		static bool Hates( GameObject npc, GameObject target ) =>
			npc.GetComponent<CombatNpc>()?.GetDisposition( target ) == Sandbox.Npcs.Disposition.Hostile;
	}

	/// <summary>Whether someone is alive and has less than a share of their full health.</summary>
	internal static bool IsHurt( GameObject target, float share = 1 ) =>
		Npcs.HealthOf( target ) is { Health: > 0 } health && health.Health < health.MaxHealth * share;

	/// <summary>
	/// Heals someone by a percentage of their full health, and lets their health go on rising afterward. False if they aren't hurt.
	/// </summary>
	internal static bool Heal( GameObject target, float amount )
	{
		if ( !IsHurt( target ) ) return false;
		var health = Npcs.HealthOf( target );
		health.Health = Math.Min( health.Health + amount * health.MaxHealth / 100, health.MaxHealth );
		Recovery.Begin( target );
		return true;
	}

	/// <summary>The weapons that someone carries and that boxes can refill, with the kind and the ammunition of each.</summary>
	static IEnumerable<(Weapon Weapon, Kinds Kind, BaseAmmoResource Ammo)> Carried( GameObject target )
	{
		if ( target?.GetComponent<BaseInventoryComponent>() is not { } inventory ) return [];
		return inventory.Items.OfType<Weapon>().SelectMany( Pools )
			.Where( item => item.Kind != Kinds.None && item.Weapon.UsesAmmo && item.Ammo is { MaxReserve: > 0 } );
	}

	/// <summary>
	/// The kinds of ammunition for one weapon. A rifle that also fires grenades has two, and its grenades count as a launcher's.
	/// </summary>
	static IEnumerable<(Weapon Weapon, Kinds Kind, BaseAmmoResource Ammo)> Pools( Weapon weapon )
	{
		if ( weapon is not Firearm { GrenadeScript: not null } gun ) return [(weapon, KindOf( weapon ), weapon.PrimaryAmmoType)];
		return [(weapon, KindOf( weapon ), gun.GunAmmo), (weapon, Kinds.Launcher, gun.GrenadeAmmo)];
	}

	/// <summary>How many more rounds of a kind an inventory can take.</summary>
	static int Room( BaseInventoryComponent inventory, BaseAmmoResource ammo ) =>
		Math.Max( ammo.MaxReserve - inventory.GetAmmo( ammo ), 0 );

	/// <summary>Adds rounds to the reserve for a weapon, as far as they fit. Returns how many did.</summary>
	static int Add( Weapon weapon, BaseAmmoResource ammo, int rounds )
	{
		rounds = Math.Min( rounds, Room( weapon.Inventory, ammo ) );
		if ( rounds > 0 ) weapon.Inventory.SetAmmo( ammo, weapon.Inventory.GetAmmo( ammo ) + rounds );
		return rounds;
	}

	/// <summary>Whether a box would give someone anything.</summary>
	/// <param name="target">The player or soldier.</param>
	/// <param name="explosives">
	/// Whether the box also has grenades and rockets. Someone else's box does, but one's own has nothing that explodes.
	/// </param>
	internal static bool NeedsRounds( GameObject target, bool explosives )
	{
		if ( target?.GetComponent<IFighter>() is { } soldier ) return explosives && soldier.LacksGrenades;
		return Carried( target ).Any( item =>
			(explosives || item.Kind == Kinds.Gun) && Room( item.Weapon.Inventory, item.Ammo ) > 0 );
	}

	/// <summary>Whether someone has a gun with less than half of the spare rounds they can carry for it.</summary>
	internal static bool IsLow( GameObject target ) => Carried( target ).Any( item =>
		item.Kind == Kinds.Gun && Room( item.Weapon.Inventory, item.Ammo ) > item.Ammo.MaxReserve * 0.5f );

	/// <summary>Why an ammunition box gives a player nothing, in words for them.</summary>
	internal static string FullMessage( GameObject target )
	{
		var kinds = Carried( target ).Select( item => item.Kind ).ToHashSet();
		if ( kinds.Contains( Kinds.Gun ) ) return "Your guns have all the ammunition you can carry.";
		return kinds.Count > 0 ? "Rockets and grenades only come from others' boxes." : "You have no gun that takes this ammunition.";
	}

	/// <summary>
	/// Fills the reserve of every gun someone carries, which is all that their own box does. False if there was nothing to fill.
	/// </summary>
	internal static bool Refill( GameObject target ) => Carried( target ).Where( item => item.Kind == Kinds.Gun ).ToArray()
		.Sum( item => Add( item.Weapon, item.Ammo, int.MaxValue ) ) > 0;

	/// <summary>
	/// Gives someone a magazine for each of their guns, as far as <paramref name="rounds"/> goes. Returns how many rounds that took.
	/// </summary>
	internal static int GiveMagazines( GameObject target, int rounds )
	{
		var given = 0;
		foreach ( var (weapon, kind, ammo) in Carried( target ).ToArray() )
			if ( kind == Kinds.Gun ) given += Add( weapon, ammo, Math.Min( MagazineOf( weapon ), rounds - given ) );
		return given;

		static int MagazineOf( Weapon weapon ) =>
			weapon.UsesPrimaryClip ? (weapon as Firearm)?.MagazineSize ?? weapon.PrimaryClipSize : 1;
	}

	/// <summary>
	/// Gives someone a whole box: up to <paramref name="rounds"/> for each of their guns, and one more round for everything that explodes
	/// if the box has <paramref name="explosives"/>. Soldiers only get their grenades back. False if they needed nothing.
	/// </summary>
	internal static bool GiveBox( GameObject target, int rounds, bool explosives )
	{
		if ( target.GetComponent<IFighter>() is { } soldier ) return explosives && soldier.Restock();
		return Carried( target ).ToArray().Sum( item => Add( item.Weapon, item.Ammo, RoundsFor( item.Kind ) ) ) > 0;

		int RoundsFor( Kinds kind )
		{
			if ( kind == Kinds.Gun ) return rounds;
			return explosives ? 1 : 0;
		}
	}

	/// <summary>Tells a player why they get nothing, with the sound for a refusal.</summary>
	internal static void Refuse( PlayerController player, string why )
	{
		PlaySound( "Player.UseDeny", player.EyeTransform.Position );
		Hint.Tell( player, why );
	}

	/// <summary>Plays one of the game's sounds at a place, on every machine.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	internal static void PlaySound( string name, Vector3 position )
	{
		if ( !Application.IsDedicatedServer && Sounds.Sound( name, "mcv" ) is { } sound ) Sound.Play( sound, position );
	}
}
