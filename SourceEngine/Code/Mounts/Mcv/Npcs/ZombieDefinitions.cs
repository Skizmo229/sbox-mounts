namespace Source1.Mcv;

/// <summary>The zombies of the game's zombie mode. Their numbers are in <see cref="ZombieSkillSettings"/>.</summary>
[Library]
public static class ZombieDefinitions
{
	const string ModelFolder = "models/zombies/";
	const string AnimalFolder = "models/props_critters/";

	/// <summary>Bandanas, straw hats and helmets of the Viet Cong.</summary>
	static readonly string[] HordeHats =
	[
		.. new[]
		{
			"bandana1", "bandana2", "coolie_01", "coolie_02", "coolie_03",
			"helmetvc_01", "helmetvc_02", "helmetvc_03", "helmetvc_04"
		}.Select( hat => $"{ModelFolder}hats/hat_{hat}.mdl" )
	];
	static readonly string[] AmericanHelmets = [.. Enumerable.Range( 1, 4 ).Select( i => $"{ModelFolder}hats/hat_helmetus_0{i}.mdl" )];

	[Entities.Definitions]
	public static IEnumerable<EntityDefinition> All()
	{
		if ( !Gameplay.Npcs ) yield break;
		yield return new ZombieKind( "horde", "Zombie Horde", "The common kind, in six bodies and nine hats" )
		{
			SettingsKey = "", SoundName = "Horde",
			Model = $"{ModelFolder}vc_zombie01a.mdl",
			Defaults = new( Health: 80, RunSpeed: 225, WalkSpeed: 125, AttackDamage: 6, SwingRange: 42, Reach: 42 ),
			Configure = ( p, zombie, _ ) =>
			{
				string[] bodies = ["01a", "01b", "02a", "02b", "03a", "03b"];
				zombie.ModelChoices = [.. bodies.Select( body => $"{ModelFolder}vc_zombie{body}.mdl" )];
				zombie.HatChoices = [.. HordeHats];
				// In the game, all of the horde wear the same white cloth.
				zombie.RandomClothesColor = true;
			}
		}.CreateDefinition();

		yield return new ZombieKind( "armor", "Zombie Armor", "Takes twice as much, and may drop supplies" )
		{
			SettingsKey = "armor", SoundName = "Horde",
			Model = $"{ModelFolder}us_zombie01.mdl",
			Defaults = new( Health: 160, RunSpeed: 215, WalkSpeed: 120, AttackDamage: 8, SwingRange: 42, Reach: 64 ),
			Configure = ( p, zombie, settings ) =>
			{
				zombie.HatChoices = [.. AmericanHelmets];
				zombie.HatChance = 0.75f;
				zombie.MedicDropChance = settings["armor_spawn_medic_chance", 0.075f];
				zombie.AmmoDropChance = settings["armor_spawn_support_chance", 0.1f];
			}
		}.CreateDefinition();

		yield return new ZombieKind( "punji", "Zombie Punji", "Throws spikes, and charges when it's badly hurt" )
		{
			SettingsKey = "ranged", SoundName = "Punji",
			Model = $"{ModelFolder}us_zombie02.mdl",
			Defaults = new( Health: 200, RunSpeed: 215, WalkSpeed: 115, AttackDamage: 16, SwingRange: 42, Reach: 42 ),
			Configure = ( p, zombie, settings ) =>
			{
				zombie.MeleeHitSound = "Vietnam_Zombie_Punji.Punch";
				var spikes = p.Root.AddComponent<ZombieSpikes>();
				spikes.Damage = settings["ranged_bolt_damage", 16];
				spikes.SpikeSpeed = settings["ranged_bolt_velocity", 1220];
				spikes.ChargeSpeed = settings["ranged_charge_speed_lowhealth", 255];
			}
		}.CreateDefinition();

		yield return new ZombieKind( "gunner", "Zombie Gunner", "Fires an M60 from the hip" )
		{
			SettingsKey = "gun", SoundName = "Gunner",
			Model = $"{ModelFolder}us_zombie03.mdl",
			Defaults = new( Health: 520, RunSpeed: 185, WalkSpeed: 105, AttackDamage: 22, SwingRange: 32, Reach: 80 ),
			ThumbnailZoom = 1.13f,
			Configure = ( p, zombie, settings ) =>
			{
				zombie.MeleeHitSound = "Vietnam_Zombie_Gunner.GunBash";
				zombie.AmmoDropChance = settings["gun_drop_ammo_chance", 0.5f];
				p.Root.AddComponent<ZombieGun>().Cooldown = settings["gun_refire_cooldown_time", 5];
			}
		}.CreateDefinition();

		yield return new ZombieKind( "havoc", "Zombie Havoc", "A giant with a machine gun" )
		{
			SettingsKey = "havok", SoundName = "Havok",
			Model = $"{ModelFolder}us_zombie06.mdl",
			Defaults = new( Health: 1360, RunSpeed: 195, WalkSpeed: 110, AttackDamage: 36, SwingRange: 42, Reach: 80 ),
			BodySize = new( 40, 86 ), ThumbnailZoom = 1.78f,
			Configure = ( p, zombie, settings ) =>
			{
				zombie.MeleeHitSound = "Vietnam_Zombie_Havok.GunBash";
				zombie.EyeHeight = 78;
				zombie.AmmoDropChance = settings["havok_drop_ammo_chance", 0.75f];
				// An M1919A6, with the numbers of the weapon's script in the game.
				var gun = p.Root.AddComponent<ZombieGun>();
				gun.Cooldown = settings["havok_refire_cooldown_time", 6];
				(gun.Damage, gun.RoundsPerMinute, gun.FireSound) = (5, 450, "Weapon_Turrets_M2Browning.Single");
			}
		}.CreateDefinition();

		yield return new ZombieKind( "bloat", "Zombie Bloat", "Throws up and leaves gas behind" )
		{
			SettingsKey = "bloat", SoundName = "Bloat",
			Model = $"{ModelFolder}us_zombie04.mdl",
			Defaults = new( Health: 460, RunSpeed: 140, WalkSpeed: 110, AttackDamage: 15, SwingRange: 40, Reach: 40 ),
			BodySize = new( 36, 78 ),
			Configure = ( p, zombie, settings ) =>
			{
				var vomit = p.Root.AddComponent<ZombieVomit>();
				vomit.Damage = settings["bloat_vomit_damage", 5];
				vomit.Cooldown = settings["bloat_vomit_timer", 18];
				vomit.BlindDuration = settings["bloat_vomit_duration", 6];
				vomit.Reach = settings["bloat_vomit_trigger_dist", 96];
				vomit.ConeAngle = settings["bloat_vomit_cone_radius", 50];
				var gas = p.Root.AddComponent<ZombieGas>();
				gas.Cooldown = settings["bloat_fart_timer", 13];
				gas.Radius = settings["bloat_fart_radius", 96];
				gas.CloudLifetime = settings["bloat_fart_cloud_lifetime", 15];
				AttachEffects( p, "vietnam_zombies_fat_idlestink flag" );
			}
		}.CreateDefinition();

		yield return new ZombieKind( "orange", "Zombie Orange", "Throws up and leaks Agent Orange" )
		{
			SettingsKey = "orange", SoundName = "Bloat",
			Model = $"{ModelFolder}us_zombie05.mdl",
			Defaults = new( Health: 1265, RunSpeed: 130, WalkSpeed: 90, AttackDamage: 33, SwingRange: 42, Reach: 64 ),
			BodySize = new( 40, 86 ), ThumbnailZoom = 1.08f,
			Configure = ( p, zombie, settings ) =>
			{
				zombie.EyeHeight = 72;
				var vomit = p.Root.AddComponent<ZombieVomit>();
				vomit.Damage = settings["orange_vomit_damage", 7];
				vomit.Cooldown = settings["orange_vomit_timer", 16];
				vomit.SpewDuration = settings["orange_vomit_attack_duration", 4];
				vomit.BlindDuration = settings["orange_vomit_effect_duration", 6];
				vomit.Reach = settings["orange_vomit_trigger_dist", 96];
				vomit.ConeAngle = settings["orange_vomit_cone_radius", 40];
				vomit.ParticleEffect = "vietnam_zombies_fat_orange_vomit";
				vomit.BlindColor = new( 0.75f, 0.33f, 0.03f, 0.75f );
				var leak = p.Root.AddComponent<ZombieSlimeTrail>();
				leak.Damage = settings["orange_blob_damage", 15];
				leak.PoolLifetime = settings["orange_blob_vaporize_time", 21];
				AttachEffects( p, "vietnam_zombies_fat_orange_idlestink flag", "vietnam_zombies_fat_orange_idle_barrelleak flag" );
			}
		}.CreateDefinition();

		yield return new ZombieKind( "napalm", "Zombie Napalm", "On fire, and sets you on fire" )
		{
			SettingsKey = "burning", SoundName = "Napalm",
			Model = $"{ModelFolder}vc_zombie04.mdl",
			Defaults = new( Health: 180, RunSpeed: 255, WalkSpeed: 155, AttackDamage: 10, SwingRange: 30, Reach: 160 ),
			ThumbnailZoom = 1.6f,
			Configure = ( p, zombie, settings ) =>
			{
				zombie.MeleeHitSound = "Vietnam_Zombie_Napalm.Punch";
				zombie.Fireproof = true;
				zombie.EyeHeight = 48;
				AddFire( p, settings, "burning", damage: 1, burnTime: 2 );
				AttachEffects( p, "vietnam_zombies_firezombie_smoldering flag" );
			}
		}.CreateDefinition();

		yield return new ZombieKind( "kamikaze", "Zombie Kamikaze", "Lights its dynamite and runs at you" )
		{
			SettingsKey = "bomber", SoundName = "Kamikaze",
			Model = $"{ModelFolder}vc_zombie05.mdl",
			Defaults = new( Health: 120, RunSpeed: 210, WalkSpeed: 155, AttackDamage: 8, SwingRange: 42, Reach: 42 ),
			Configure = ( p, zombie, settings ) =>
			{
				var dynamite = p.Root.AddComponent<ZombieDynamite>();
				dynamite.Damage = settings["bomber_damage", 42];
				dynamite.Radius = settings["bomber_radius", 224];
				dynamite.RushSpeed = settings["bomber_charge_speed_suicide", 315];
			}
		}.CreateDefinition();

		yield return new ZombieKind( "slasher", "Zombie Slasher", "Cuts again and again with a sickle" )
		{
			SettingsKey = "slasher", SoundName = "Slasher",
			Model = $"{ModelFolder}vc_zombie06.mdl",
			Defaults = new( Health: 180, RunSpeed: 245, WalkSpeed: 145, AttackDamage: 5, SwingRange: 32, Reach: 72 ),
			ThumbnailZoom = 1.49f,
			Configure = ( p, zombie, settings ) =>
			{
				// This kind's setting has another name than those of all others.
				zombie.MeleeRange = settings["slasher_attack_range_melee", 72];
				zombie.MeleeHitSound = "Vietnam_Zombie_Slasher.SlashHit";
				zombie.MeleeMissSound = "Vietnam_Zombie_Slasher.SlashMiss";
			}
		}.CreateDefinition();

		yield return new ZombieKind( "screamer", "Zombie Screamer", "Its scream hurts everyone around" )
		{
			SettingsKey = "screamer", SoundName = "Screamer",
			Model = $"{ModelFolder}vc_zombie07.mdl",
			Defaults = new( Health: 420, RunSpeed: 245, WalkSpeed: 165, AttackDamage: 25, SwingRange: 56, Reach: 42 ),
			AttackVoiceLine = "AttackShort", ThumbnailZoom = 1.1f,
			Configure = ( p, zombie, settings ) =>
			{
				zombie.MeleeHitSound = "Vietnam_Zombie_Screamer.Punch";
				var scream = p.Root.AddComponent<ZombieScream>();
				scream.Radius = settings["screamer_scream_radius", 320];
				scream.DamageInterval = settings["screamer_scream_interval_damage", 0.2f];
				scream.DamageDuration = settings["screamer_scream_duration_damage", 2.5f];
			}
		}.CreateDefinition();

		// The animals. Their clips are named and marked like those of the human zombies, so the same behaviors work for them.

		yield return new ZombieKind( "hound", "Zombie Hound", "Runs you down and leaps at your throat" )
		{
			SettingsKey = "dog", SoundName = "Dog",
			Model = $"{AnimalFolder}zombie_dog.mdl",
			Defaults = new( Health: 45, RunSpeed: 315, WalkSpeed: 150, AttackDamage: 8, SwingRange: 20, Reach: 160 ),
			BodySize = new( 36, 40 ), IdleClip = "idle", SwingRange = 20, ThumbnailZoom = 2.23f,
			Configure = ( p, zombie, _ ) =>
			{
				zombie.EyeHeight = 30;
				zombie.MeleeHitSound = "Vietnam_Zombie_Dog.Bite";
				// One skin has fur and the other is bald.
				zombie.SkinChoices = [0, 1];
			}
		}.CreateDefinition();

		yield return new ZombieKind( "hound_burning", "Zombie Burning Hound", "A hound on fire, which sets you on fire" )
		{
			SettingsKey = "dog_burning", SoundName = "Dog",
			Model = $"{AnimalFolder}zombie_dog.mdl",
			Defaults = new( Health: 40, RunSpeed: 315, WalkSpeed: 150, AttackDamage: 8, SwingRange: 20, Reach: 160 ),
			BodySize = new( 36, 40 ), IdleClip = "idle", SwingRange = 20, ThumbnailZoom = 2.23f,
			Configure = ( p, zombie, settings ) =>
			{
				zombie.EyeHeight = 30;
				zombie.MeleeHitSound = "Vietnam_Zombie_Dog.Bite";
				zombie.Fireproof = true;
				zombie.SkinChoices = [2];
				zombie.BodyGroups = new() { ["flame"] = 1 };
				AddFire( p, settings, "dog_burning", damage: 3, burnTime: 4 );
			}
		}.CreateDefinition();

		yield return new ZombieKind( "buffalo", "Zombie Buffalo", "Gores whoever it reaches, and charges from afar" )
		{
			SettingsKey = "buffalo", SoundName = "Buffalo",
			Model = $"{AnimalFolder}zombie_buffalo.mdl",
			Defaults = new( Health: 2300, RunSpeed: 200, WalkSpeed: 100, AttackDamage: 42, SwingRange: 42, Reach: 108 ),
			BodySize = new( 60, 64 ), IdleClip = "idle", ThumbnailZoom = 2.32f,
			Configure = ( p, zombie, settings ) =>
			{
				// The words of these two settings' names are the other way around.
				zombie.RunSpeed = zombie.MoveSpeed = settings["run_speed_buffalo", 200];
				zombie.WalkSpeed = settings["walk_speed_buffalo", 100];
				zombie.EyeHeight = 52;
				zombie.MeleeHitSound = "Vietnam_Zombie_Buffalo.Ram";
				zombie.MeleeHullHalfSize = new( 20, 20, 24 );
			}
		}.CreateDefinition();

		yield return new ZombieKind( "rat", "Zombie Rat", "Small and quick; it bursts after a while" )
		{
			SettingsKey = "rat", SoundName = "Rat",
			Model = $"{AnimalFolder}zombie_rat.mdl",
			Defaults = new( Health: 8, RunSpeed: 255, WalkSpeed: 110, AttackDamage: 2, SwingRange: 108, Reach: 108 ),
			BodySize = new( 14, 14 ), IdleClip = "idle", SwingRange = 16, ThumbnailZoom = 4.05f,
			Configure = ( p, zombie, settings ) =>
			{
				zombie.FitsUnderTripwires = true;
				zombie.EyeHeight = 8;
				zombie.MeleeHitSound = "Vietnam_Zombie_Rat.Bite";
				zombie.MeleeHullHalfSize = new( 8, 8, 8 );
				zombie.SkinChoices = [0, 1];
				p.Root.AddComponent<ZombieSelfDestruct>().Delay = settings["rat_explode_time", 45];
			}
		}.CreateDefinition();

		yield return new ZombieKind( "elephant", "Zombie Elephant", "Slow and huge; it gives birth to rats" )
		{
			SettingsKey = "elephant", SoundName = "Elephant",
			Model = $"{AnimalFolder}zombie_elephant.mdl",
			Defaults = new( Health: 7475, RunSpeed: 70, WalkSpeed: 70, AttackDamage: 192, SwingRange: 96, Reach: 96 ),
			BodySize = new( 110, 112 ), IdleClip = "idle", ThumbnailZoom = 1.7f,
			Configure = ( p, zombie, settings ) =>
			{
				zombie.EyeHeight = 100;
				zombie.MeleeHitSound = "Vietnam_Zombie_Elephant.TuskHit";
				zombie.MeleeHullHalfSize = new( 24, 24, 32 );
				zombie.StaggerHealthFraction = 1;
				zombie.FallsOverOnDeath = true;
				p.Root.AddComponent<ZombieRatSpawner>().Interval = settings["elephant_spawn_rat_timer", 3.5f];
			}
		}.CreateDefinition();
	}

	/// <param name="key">The kind's name in the settings.</param>
	static void AddFire( EntityPrefab p, ZombieSkillSettings settings, string key, float damage, float burnTime )
	{
		var fire = p.Root.AddComponent<ZombieFire>();
		fire.Damage = settings[$"{key}_flame_damage", damage];
		fire.DamageInterval = settings[$"{key}_flame_damage_interval", 0.2f];
		fire.BurnTime = settings[$"{key}_ignite_damage_lifetime", burnTime];
	}

	static void AttachEffects( EntityPrefab p, params string[] effects ) =>
		p.Root.AddComponent<ZombieEffects>().AttachedEffects = [.. effects];
}
