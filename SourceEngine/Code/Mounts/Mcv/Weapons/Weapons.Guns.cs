using System;

namespace Source1.Mcv;

/// <summary>Makes the prefabs of guns and launchers.</summary>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The pose of the holder's body and the weapon bar slot of an ordinary gun.</summary>
	readonly record struct GunClass( string Hold, WeaponBucket Bucket );

	/// <summary>Null unless a script's weapon type is that of an ordinary gun.</summary>
	static GunClass? FindGunClass( string type ) => type switch
	{
		"pistol" or "revolver" or "machinepistol" => new( "pistol", WeaponBucket.Sidearm ),
		"submachinegun" => new( "smg", WeaponBucket.Primary ),
		"rifle" or "carbine" or "battlerifle" or "boltactionrifle" or "machinegun" => new( "rifle", WeaponBucket.Primary ),
		"sniperrifle" or "ptrd" => new( "rifle", WeaponBucket.ShotgunOrPrecision ),
		"shotgun" => new( "shotgun", WeaponBucket.ShotgunOrPrecision ),
		_ => null
	};

	/// <summary>Whether a weapon is an ordinary gun, which fires bullets from a magazine.</summary>
	internal static bool IsGun( WeaponScriptData data ) =>
		data is { ClipSize: > 0, PlayerDamage: > 0, CycleTime: > 0 } && FindGunClass( data.WeaponType?.ToLowerInvariant() ) is not null;

	IEnumerable<EntityDefinition> MakeGun( Blueprint blueprint, GunClass gunClass )
	{
		var hold = blueprint.IsPair ? WeaponHolds.DualPistols : gunClass.Hold;
		return MakeSet<Firearm>( blueprint, gunClass.Bucket, hold, weapon =>
		{
			ConfigureGun( weapon, blueprint.Data );
			// Firearm.GetNpcSpread has the spread of each gun in a soldier's hands. The engine's default would triple it.
			weapon.Npc = GunNpcUsage( blueprint.Type, weapon.PrimaryAutomatic, weapon.Npc ) with { SpreadScale = 1 };
			if ( blueprint.Grenade is not { } grenade ) return;
			// In the game, an underbarrel launcher is an item of its own that comes with the rifle. A rifle grenade is put on the rifle.
			if ( IsUnderbarrelLauncher( grenade ) )
			{
				weapon.LauncherWeapon = grenade;
				return;
			}
			weapon.GrenadeScriptName = "weapon_" + grenade;
			weapon.GrenadeClipSet = WeaponViewModel.ClipSets.RifleGrenade;
			SetRound( weapon, GetGrenadeRound( grenade ) );
		} );
	}

	static void ConfigureGun( Firearm weapon, WeaponScriptData data )
	{
		weapon.PrimaryAutomatic = data.FullAuto == true;
		weapon.MuzzleFlashParticle = data.Flash;
		weapon.Ballistics = weapon.Ballistics with { SpreadBase = Vector2.One * data.HipSpread };
		ConfigureViewKick( weapon, data );
		if ( data.TracerFrequency > 0 ) weapon.TracerFrequency = data.TracerFrequency;
	}

	/// <summary>How soldiers use each type of gun: the range at which they open fire and the rounds in a burst.</summary>
	static BaseCombatWeapon.NpcUsage GunNpcUsage( string type, bool automatic, BaseCombatWeapon.NpcUsage use ) => type switch
	{
		"machinegun" => use with { MaxRange = 4096, BurstMin = 6, BurstMax = 16 },
		"sniperrifle" or "ptrd" => use with { MaxRange = 8192, BurstMin = 1, BurstMax = 2 },
		"boltactionrifle" => use with { MaxRange = 4096, BurstMin = 1, BurstMax = 2 },
		"shotgun" => use with { MaxRange = 800, BurstMin = 1, BurstMax = 3 },
		"pistol" or "revolver" or "machinepistol" => use with { MaxRange = 1500 },
		"submachinegun" => use with { MaxRange = 2048 },
		_ => automatic ? use with { MaxRange = 4096 } : use with { MaxRange = 4096, BurstMin = 1, BurstMax = 4 }
	};

	/// <summary>What a launcher fires.</summary>
	/// <param name="Trail">The particle effect behind the round.</param>
	/// <param name="ExplosionType">As in <see cref="BlastEffects.FindParticle"/>.</param>
	/// <param name="ExplosionSound">Null for the default one.</param>
	readonly record struct LauncherRound( string Model, string Trail, string ExplosionType = null, string ExplosionSound = null,
		Launcher.RoundTypes Type = Launcher.RoundTypes.Explosive );

	/// <summary>Models of what the launchers and rifle grenades of add-ons fire, by the weapon's name.</summary>
	readonly Dictionary<string, string> _addOnRounds = new( StringComparer.OrdinalIgnoreCase );

	static void SetRound( Firearm weapon, LauncherRound round ) =>
		(weapon.RoundModel, weapon.RoundTrail, weapon.ExplosionType, weapon.ExplosionSound) =
			(round.Model, round.Trail, round.ExplosionType, round.ExplosionSound);

	/// <summary>The prefabs of a weapon that fires projectiles.</summary>
	/// <param name="clips">The set of animations that the viewmodel uses.</param>
	IEnumerable<EntityDefinition> MakeLauncher( Blueprint blueprint, WeaponBucket bucket, string hold, LauncherRound round,
		WeaponViewModel.ClipSets clips = default ) =>
		MakeSet<Launcher>( blueprint, bucket, hold, weapon =>
		{
			ConfigureGun( weapon, blueprint.Data );
			weapon.PrimaryAutomatic = false;
			weapon.Round = round.Type;
			SetRound( weapon, round with { Model = _addOnRounds.GetValueOrDefault( blueprint.Name, round.Model ) } );
			weapon.Npc = ThrowNpcUsage( weapon.Npc, 4096 );
		}, clips );

	IEnumerable<EntityDefinition> MakeCrossbow( Blueprint blueprint )
	{
		// The crossbow's script names a flare gun's muzzle flash, which its animations never ask for.
		var data = blueprint.Data;
		data.Flash = data.AimedFlash = data.WorldMuzzleParticle = null;
		return MakeLauncher( blueprint, WeaponBucket.ShotgunOrPrecision, "rifle",
			new( "models/weapons/crossbow_bolt.mdl", "weapon_crossbow_bolt_trail", Type: Launcher.RoundTypes.Bolt ) );
	}

	IEnumerable<EntityDefinition> MakeFlareGun( Blueprint blueprint )
	{
		var trail = blueprint.RulesName == "m8" ? "env_flare_us_trail" : "env_flare_trail";
		return MakeLauncher( blueprint, WeaponBucket.Equipment, "pistol",
			new( ShellModelFolder + "flare.mdl", trail, Type: Launcher.RoundTypes.Flare ) );
	}

	IEnumerable<EntityDefinition> MakeRocketLauncher( Blueprint blueprint ) =>
		MakeLauncher( blueprint, WeaponBucket.Explosive, "rpg", GetRocket( blueprint.RulesName ) );

	static LauncherRound GetRocket( string launcher ) => launcher switch
	{
		"kolos" => new( ShellModelFolder + "kolos_rocket.mdl", "kolos_missile_trail", "kolosmissile", "KolosMissileExplosionEffect.Sound" ),
		"xm202" => new( ShellModelFolder + "m202_rocket.mdl", "rpg_missile_trail", "xm202rocket", "XM202MissileExplosionEffect.Sound" ),
		"bazooka" => new( ShellModelFolder + "bazooka_rocket.mdl", "rpg_missile_trail", "rpgrocket" ),
		"panzerschreck" => new( ShellModelFolder + "panzerschreck_rocket.mdl", "rpg_missile_trail", "rpgrocket" ),
		"m72" => new( ShellModelFolder + "m72_rocket.mdl", "rpg_missile_trail", "rpgrocket" ),
		"rpg2" => new( ShellModelFolder + "rpg2_rocket.mdl", "rpg_missile_trail", "rpgrocket" ),
		_ => new( ShellModelFolder + "rpg7_rocket.mdl", "rpg_missile_trail", "rpgrocket" )
	};

	/// <summary>
	/// The prefabs of an underbarrel launcher, a rifle grenade or a standalone grenade launcher. The standalone ones (China Lake, M79) fire
	/// the M203's round.
	/// </summary>
	IEnumerable<EntityDefinition> MakeGrenadeLauncher( Blueprint blueprint )
	{
		if ( blueprint.Type == "riflegrenade" ) return Make( "rifle", blueprint.Name, WeaponViewModel.ClipSets.RifleGrenade );
		return IsUnderbarrelLauncher( blueprint.Name )
			? Make( "shotgun", blueprint.Name, WeaponViewModel.ClipSets.Underbarrel )
			: Make( "shotgun", "m203", default );

		IEnumerable<EntityDefinition> Make( string hold, string grenade, WeaponViewModel.ClipSets clips ) =>
			MakeLauncher( blueprint, WeaponBucket.Explosive, hold, GetGrenadeRound( grenade ), clips );
	}

	/// <summary>The name of the separate weapon that is a rifle's underbarrel launcher or rifle grenade. Null for other weapons.</summary>
	static string FindGrenadeWeapon( string name, ISet<string> classes )
	{
		var grenade = name switch
		{
			"m16a1_m203" => "m203",
			"m16_xm148" => "xm148",
			"akm_gp25" => "gp25",
			_ => name + "_riflegrenade"
		};
		return classes.Contains( "weapon_" + grenade ) ? grenade : null;
	}

	static bool IsUnderbarrelLauncher( string grenade ) => grenade is "m203" or "xm148" or "gp25";

	LauncherRound GetGrenadeRound( string grenade )
	{
		if ( !IsUnderbarrelLauncher( grenade ) )
			return new( RifleGrenadeModel( grenade ), "vietnam_weaponeffect_riflegrenade", "handgrenade", "BaseGrenade.Explode" );
		var model = grenade == "gp25" ? "gren_vog25.mdl" : "gren.mdl";
		return new( ShellModelFolder + model, "vietnam_weaponeffect_ubgrenade", "underbarrelgrenade" );
	}

	/// <summary>The model for the name of a rifle grenade, which starts with that of its rifle.</summary>
	string RifleGrenadeModel( string name ) => _addOnRounds.GetValueOrDefault( name ) ?? ShellModelFolder + name.Split( '_' )[0] switch
	{
		"g43" or "kar98k" or "vz24" => "shell_rg_ger.mdl",
		"m14" or "m14l" or "m1903" or "m1c" or "m1g" or "m2c" or "mas36" or "mas49" => "shell_rg_us.mdl",
		_ => "shell_rg_vc.mdl"
	};
}
