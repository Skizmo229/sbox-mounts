using System;

namespace Source1.Mcv;

/// <summary>
/// What medical and ammunition boxes do for people. The amounts of health are the game's, where everyone has 100 at most.
/// </summary>
// Without this attribute, the machines of other players can't find the [Rpc.Broadcast] method below.
[Library]
static class SupplyRules
{
	/// <summary>Health for using a box or morphine from the hand.</summary>
	internal const float KitHealth = 50;

	/// <summary>Everyone alive whom boxes can help: players and this game's soldiers.</summary>
	internal static IEnumerable<GameObject> FindPeople( Scene scene )
	{
		var players = scene.GetAllComponents<PlayerController>().Select( player => player.GameObject );
		var soldiers = scene.GetAllComponents<ISoldier>().OfType<Component>().Select( soldier => soldier.GameObject );
		return players.Concat( soldiers ).Where( person => Npcs.HealthOf( person ) is { Health: > 0 } );
	}

	/// <summary>Whether either of the two is an NPC that fights the other. Players are never enemies of each other here.</summary>
	internal static bool AreEnemies( GameObject one, GameObject other )
	{
		return Hates( one, other ) || Hates( other, one );

		static bool Hates( GameObject npc, GameObject target ) =>
			npc.GetComponent<CombatNpc>()?.GetDisposition( target ) == Sandbox.Npcs.Disposition.Hostile;
	}

	/// <summary>Whether someone is alive and has less than a fraction of their full health.</summary>
	internal static bool IsHurt( GameObject target, float fraction = 1 ) =>
		Npcs.HealthOf( target ) is { Health: > 0 } health && health.Health < health.MaxHealth * fraction;

	/// <summary>Heals someone and starts their <see cref="HealthRegeneration"/>. False if they aren't hurt.</summary>
	/// <param name="percent">Of their full health.</param>
	internal static bool Heal( GameObject target, float percent )
	{
		if ( !IsHurt( target ) ) return false;
		var health = Npcs.HealthOf( target );
		health.Health = Math.Min( health.Health + percent * health.MaxHealth / 100, health.MaxHealth );
		HealthRegeneration.StartFor( target );
		return true;
	}

	/// <summary>None is for weapons that boxes don't refill.</summary>
	enum Kinds { None, Gun, Launcher, Grenade }

	/// <summary>One kind of ammunition that someone carries.</summary>
	readonly record struct AmmoPool( Weapon Weapon, Kinds Kind, BaseAmmoResource Ammo )
	{
		/// <summary>How many more rounds the reserve can take.</summary>
		internal int Room => Math.Max( Ammo.MaxReserve - Weapon.Inventory.GetAmmo( Ammo ), 0 );

		/// <summary>Adds as many rounds to the reserve as fit. Returns how many that were.</summary>
		internal int Add( int rounds )
		{
			rounds = Math.Min( rounds, Room );
			if ( rounds > 0 ) Weapon.Inventory.SetAmmo( Ammo, Weapon.Inventory.GetAmmo( Ammo ) + rounds );
			return rounds;
		}
	}

	/// <summary>The ammunition that someone carries and that boxes can refill.</summary>
	static IEnumerable<AmmoPool> CarriedAmmo( GameObject target )
	{
		if ( target?.GetComponent<BaseInventoryComponent>() is not { } inventory ) return [];
		return inventory.Items.OfType<Weapon>().SelectMany( AmmoOf )
			.Where( pool => pool.Kind != Kinds.None && pool.Weapon.UsesAmmo && pool.Ammo is { MaxReserve: > 0 } );
	}

	/// <summary>A rifle that also fires grenades uses two kinds. Its grenades count as a launcher's.</summary>
	static IEnumerable<AmmoPool> AmmoOf( Weapon weapon )
	{
		if ( weapon is not Firearm { GrenadeScriptName: not null } gun ) return [new( weapon, KindOf( weapon ), weapon.PrimaryAmmoType )];
		return [new( weapon, KindOf( weapon ), gun.MagazineAmmo ), new( weapon, Kinds.Launcher, gun.GrenadeAmmo )];
	}

	static Kinds KindOf( Weapon weapon ) => (weapon.Setup.Data as WeaponScriptData)?.WeaponType?.ToLowerInvariant() switch
	{
		"pistol" or "revolver" or "machinepistol" or "submachinegun" or "rifle" or "carbine" or "battlerifle" or "boltactionrifle"
			or "sniperrifle" or "shotgun" or "machinegun" or "ptrd" or "crossbow" or "flaregun" or "c4" => Kinds.Gun,
		"rocketlauncher" or "grenadelauncher" or "riflegrenade" => Kinds.Launcher,
		"grenade" or "smokegrenade" => Kinds.Grenade,
		_ => Kinds.None
	};

	/// <param name="hasExplosives">Whether the box has grenades and rockets too. Only someone else's box does.</param>
	internal static bool NeedsRounds( GameObject target, bool hasExplosives )
	{
		if ( target?.GetComponent<ISoldier>() is { } soldier ) return hasExplosives && soldier.LacksGrenades;
		return CarriedAmmo( target ).Any( pool => (hasExplosives || pool.Kind == Kinds.Gun) && pool.Room > 0 );
	}

	/// <summary>Whether someone has less than half of the spare rounds for one of their guns.</summary>
	internal static bool IsLowOnAmmo( GameObject target ) =>
		CarriedAmmo( target ).Any( pool => pool.Kind == Kinds.Gun && pool.Room > pool.Ammo.MaxReserve * 0.5f );

	/// <summary>Why an ammunition box gives a player nothing, as a message for them.</summary>
	internal static string ExplainNoAmmo( GameObject target )
	{
		var kinds = CarriedAmmo( target ).Select( pool => pool.Kind ).ToHashSet();
		if ( kinds.Contains( Kinds.Gun ) ) return "Your guns have all the ammunition you can carry.";
		return kinds.Count > 0 ? "Rockets and grenades only come from others' boxes." : "You have no gun that takes this ammunition.";
	}

	/// <summary>Fills the reserve of all guns, which is what one's own box does. False if they were full.</summary>
	internal static bool RefillGuns( GameObject target ) =>
		CarriedAmmo( target ).Where( pool => pool.Kind == Kinds.Gun ).ToArray().Sum( pool => pool.Add( int.MaxValue ) ) > 0;

	/// <summary>Gives a magazine for each gun, as far as the rounds go. Returns how many rounds that took.</summary>
	internal static int GiveMagazines( GameObject target, int rounds )
	{
		var given = 0;
		foreach ( var pool in CarriedAmmo( target ).ToArray() )
			if ( pool.Kind == Kinds.Gun ) given += pool.Add( Math.Min( MagazineOf( pool.Weapon ), rounds - given ) );
		return given;

		static int MagazineOf( Weapon weapon ) =>
			weapon.UsesPrimaryClip ? (weapon as Firearm)?.MagazineSize ?? weapon.PrimaryClipSize : 1;
	}

	/// <summary>
	/// Gives up to <paramref name="rounds"/> for each gun and, with explosives, one round for each launcher and grenade. Soldiers only get
	/// their grenades back. False if they needed nothing.
	/// </summary>
	internal static bool GiveBox( GameObject target, int rounds, bool hasExplosives )
	{
		if ( target.GetComponent<ISoldier>() is { } soldier ) return hasExplosives && soldier.RestockGrenades();
		return CarriedAmmo( target ).ToArray().Sum( pool => pool.Add( RoundsFor( pool.Kind ) ) ) > 0;

		int RoundsFor( Kinds kind )
		{
			if ( kind == Kinds.Gun ) return rounds;
			return hasExplosives ? 1 : 0;
		}
	}

	/// <summary>Tells a player why they get nothing, with the game's sound for it.</summary>
	internal static void Refuse( PlayerController player, string reason )
	{
		PlaySound( "Player.UseDeny", player.EyeTransform.Position );
		Hint.ShowTo( player, reason );
	}

	/// <summary>Plays one of the game's sounds at a place, for everyone.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	internal static void PlaySound( string name, Vector3 position )
	{
		if ( !Application.IsDedicatedServer && Sounds.Sound( name, McvMount.Ident ) is { } sound ) Sound.Play( sound, position );
	}
}
