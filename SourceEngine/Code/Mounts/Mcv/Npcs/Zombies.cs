using System;
using System.Globalization;
using System.Text.RegularExpressions;
using Sandbox.Npcs.Layers;
using Source1.Mcv;

namespace Source1.Mcv;

/// <summary>The zombies of the game's zombie mode, with the numbers that its cfg/zombie_skill.cfg gives them.</summary>
[Library]
public static class MilitaryConflictVietnamZombies
{
	const string Folder = "models/zombies/";

	static readonly string[] Hats = [
		.. new[] { "bandana1", "bandana2", "coolie_01", "coolie_02", "coolie_03", "helmetvc_01", "helmetvc_02", "helmetvc_03", "helmetvc_04" }.Select( hat => $"{Folder}hats/hat_{hat}.mdl" )];
	static readonly string[] Helmets = [.. Enumerable.Range( 1, 4 ).Select( i => $"{Folder}hats/hat_helmetus_0{i}.mdl" )];

	/// <summary>The settings as the installed game has them. Whatever is missing keeps the number given here.</summary>
	sealed class Settings
	{
		readonly Dictionary<string, float> _values = new( StringComparer.OrdinalIgnoreCase );

		internal static Settings Read()
		{
			var settings = new Settings();
			if ( Sandbox.Mounting.Directory.Get( Rounds.Mount ) is not SourceGameMount mount || !mount.TryOpenContentFile( "cfg/zombie_skill.cfg", out var stream ) ) return settings;
			using var reader = new System.IO.StreamReader( stream );
			while ( reader.ReadLine() is { } line )
				if ( Regex.Match( line, "^\\s*\"?(\\w+)\"?\\s+\"?([-+0-9.]+)\"?" ) is { Success: true } match && float.TryParse( match.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var value ) )
					settings._values[match.Groups[1].Value] = value;
			return settings;
		}

		internal float this[string name, float otherwise] => _values.TryGetValue( $"zombie_{name}", out var value ) ? value : otherwise;
	}

	/// <param name="key">What the settings call this kind.</param>
	static EntityDefinition Kind( string name, string title, string description, string key, string model, string cries,
		(float Health, float Run, float Walk, float Damage, float Range, float Reach) otherwise, Action<EntityPrefab, Zombie, Settings> configure = null, Vector2? size = null, string attackCry = "Attack",
		string idle = "idle01", float? swing = null ) =>
		new( Rounds.Mount, EntityKind.Npc, $"zombie_{name}", title, model.Contains( '/' ) ? $"{model}.mdl" : $"{Folder}{model}.mdl", idle )
		{
			Description = description,
			Build = p =>
			{
				var settings = Settings.Read();
				var zombie = p.Npc<Zombie>();
				zombie.Cries = $"Vietnam_Zombie_{cries}";
				zombie.Health = zombie.MaxHealth = settings[$"health_{(key == "" ? "regular" : key switch { "havok" => "havoc", _ => key })}", otherwise.Health];
				var prefix = key == "" ? "" : $"{key}_";
				zombie.RunSpeed = zombie.MoveSpeed = settings[$"{prefix}run_speed", otherwise.Run];
				zombie.WalkSpeed = settings[$"{prefix}walk_speed", otherwise.Walk];
				var attack = key == "" ? "regular_" : prefix;
				zombie.AttackDamage = settings[$"{attack}attack_damage", otherwise.Damage];
				zombie.Idle = idle;
				zombie.Move = idle == "idle01" ? "walk01" : "walk";
				zombie.Attack = null;
				zombie.EyeHeight = 64;
				zombie.BloodImpactParticle = "greenblood_impact_red_01";
				zombie.MeleeHitSound = "Vietnam_Zombie_Generic.Punch";
				zombie.MeleeHullHalfSize = new( 12, 12, 16 );
				// The claws reach as far as the game's do, and no swing is longer than an arm and a weapon.
				var reach = settings[$"{attack}attack_melee_range", otherwise.Reach];
				zombie.MeleeRange = Math.Min( reach, 80 );

				var body = size ?? new( 32, 72 );
				p.Navigation( radius: body.x * 0.5f, height: body.y );
				p.Box( body.x, body.y );
				var senses = p.Root.GetComponent<SensesLayer>( true );
				senses.SightRange = 4096;

				p.Root.AddComponent<ZombieRise>();
				p.Root.AddComponent<ZombieFlinch>();
				// Asked in this order, so whatever a kind can do comes before its claws.
				configure?.Invoke( p, zombie, settings );
				var claws = p.Root.AddComponent<ZombieClaws>();
				claws.Range = swing ?? settings[$"{attack}attack_range", otherwise.Range];
				claws.LungeRange = reach;
				claws.AttackCry = attackCry;
			}
		};

	static void Wear( this EntityPrefab p, params string[] effects ) => p.Root.AddComponent<ZombieEffects>().Worn = [.. effects];

	[Entities.Definitions]
	public static IEnumerable<EntityDefinition> All()
	{
		if ( !Gameplay.Npcs ) yield break;
		yield return Kind( "horde", "Zombie Horde", "The common kind, in six bodies and nine hats", "", "vc_zombie01a", "Horde", (80, 225, 125, 6, 42, 42), ( p, zombie, _ ) =>
		{
			zombie.Bodies = [.. new[] { "01a", "01b", "02a", "02b", "03a", "03b" }.Select( body => $"{Folder}vc_zombie{body}.mdl" )];
			zombie.Hats = [.. Hats];
			// The game paints them all in the same white cloth. Ours come in colours of their own.
			zombie.RandomClothes = true;
		} );

		yield return Kind( "armor", "Zombie Armor", "Takes twice as much, and may drop supplies", "armor", "us_zombie01", "Horde", (160, 215, 120, 8, 42, 64), ( p, zombie, settings ) =>
		{
			zombie.Hats = [.. Helmets];
			zombie.HatChance = 0.75f;
			zombie.MedicDrop = settings["armor_spawn_medic_chance", 0.075f];
			zombie.AmmoDrop = settings["armor_spawn_support_chance", 0.1f];
		} );

		yield return Kind( "punji", "Zombie Punji", "Throws spikes, and charges when it's badly hurt", "ranged", "us_zombie02", "Punji", (200, 215, 115, 16, 42, 42), ( p, zombie, settings ) =>
		{
			zombie.MeleeHitSound = "Vietnam_Zombie_Punji.Punch";
			var spikes = p.Root.AddComponent<ZombieSpikes>();
			spikes.Damage = settings["ranged_bolt_damage", 16];
			spikes.Velocity = settings["ranged_bolt_velocity", 1220];
			spikes.ChargeSpeed = settings["ranged_charge_speed_lowhealth", 255];
		} );

		yield return Kind( "gunner", "Zombie Gunner", "Fires an M60 from the hip", "gun", "us_zombie03", "Gunner", (520, 185, 105, 22, 32, 80), ( p, zombie, settings ) =>
		{
			zombie.MeleeHitSound = "Vietnam_Zombie_Gunner.GunBash";
			zombie.AmmoDrop = settings["gun_drop_ammo_chance", 0.5f];
			p.Root.AddComponent<ZombieGun>().Cooldown = settings["gun_refire_cooldown_time", 5];
		} );

		yield return Kind( "havoc", "Zombie Havoc", "A giant with a machine gun", "havok", "us_zombie06", "Havok", (1360, 195, 110, 36, 42, 80), ( p, zombie, settings ) =>
		{
			zombie.MeleeHitSound = "Vietnam_Zombie_Havok.GunBash";
			zombie.EyeHeight = 78;
			zombie.AmmoDrop = settings["havok_drop_ammo_chance", 0.75f];
			// Its gun is the M1919A6 of the game's scripts.
			var gun = p.Root.AddComponent<ZombieGun>();
			gun.Cooldown = settings["havok_refire_cooldown_time", 6];
			(gun.Damage, gun.RoundsPerMinute, gun.FireSound) = (5, 450, "Weapon_Turrets_M2Browning.Single");
		}, new( 40, 86 ) );

		yield return Kind( "bloat", "Zombie Bloat", "Throws up and leaves gas behind", "bloat", "us_zombie04", "Bloat", (460, 140, 110, 15, 40, 40), ( p, zombie, settings ) =>
		{
			var vomit = p.Root.AddComponent<ZombieVomit>();
			vomit.Damage = settings["bloat_vomit_damage", 5];
			vomit.Cooldown = settings["bloat_vomit_timer", 18];
			vomit.BlindTime = settings["bloat_vomit_duration", 6];
			vomit.Reach = settings["bloat_vomit_trigger_dist", 96];
			vomit.Cone = settings["bloat_vomit_cone_radius", 50];
			var gas = p.Root.AddComponent<ZombieGas>();
			gas.Cooldown = settings["bloat_fart_timer", 13];
			gas.Radius = settings["bloat_fart_radius", 96];
			gas.CloudTime = settings["bloat_fart_cloud_lifetime", 15];
			p.Wear( "vietnam_zombies_fat_idlestink flag" );
		}, new( 36, 78 ) );

		yield return Kind( "orange", "Zombie Orange", "Throws up and leaks Agent Orange", "orange", "us_zombie05", "Bloat", (1265, 130, 90, 33, 42, 64), ( p, zombie, settings ) =>
		{
			zombie.EyeHeight = 72;
			var vomit = p.Root.AddComponent<ZombieVomit>();
			vomit.Damage = settings["orange_vomit_damage", 7];
			vomit.Cooldown = settings["orange_vomit_timer", 16];
			vomit.Length = settings["orange_vomit_attack_duration", 4];
			vomit.BlindTime = settings["orange_vomit_effect_duration", 6];
			vomit.Reach = settings["orange_vomit_trigger_dist", 96];
			vomit.Cone = settings["orange_vomit_cone_radius", 40];
			vomit.Particle = "vietnam_zombies_fat_orange_vomit";
			vomit.Tint = new( 0.75f, 0.33f, 0.03f, 0.75f );
			var leak = p.Root.AddComponent<ZombieLeak>();
			leak.Damage = settings["orange_blob_damage", 15];
			leak.Lifetime = settings["orange_blob_vaporize_time", 21];
			p.Wear( "vietnam_zombies_fat_orange_idlestink flag", "vietnam_zombies_fat_orange_idle_barrelleak flag" );
		}, new( 40, 86 ) );

		yield return Kind( "napalm", "Zombie Napalm", "On fire, and sets you on fire", "burning", "vc_zombie04", "Napalm", (180, 255, 155, 10, 30, 160), ( p, zombie, settings ) =>
		{
			zombie.MeleeHitSound = "Vietnam_Zombie_Napalm.Punch";
			zombie.FireProof = true;
			zombie.EyeHeight = 48;
			var fire = p.Root.AddComponent<ZombieFire>();
			fire.Damage = settings["burning_flame_damage", 1];
			fire.Interval = settings["burning_flame_damage_interval", 0.2f];
			fire.BurnTime = settings["burning_ignite_damage_lifetime", 2];
			p.Wear( "vietnam_zombies_firezombie_smoldering flag" );
		} );

		yield return Kind( "kamikaze", "Zombie Kamikaze", "Lights its dynamite and runs at you", "bomber", "vc_zombie05", "Kamikaze", (120, 210, 155, 8, 42, 42), ( p, zombie, settings ) =>
		{
			var dynamite = p.Root.AddComponent<ZombieDynamite>();
			dynamite.Damage = settings["bomber_damage", 42];
			dynamite.Radius = settings["bomber_radius", 224];
			dynamite.RushSpeed = settings["bomber_charge_speed_suicide", 315];
		} );

		yield return Kind( "slasher", "Zombie Slasher", "Cuts again and again with a sickle", "slasher", "vc_zombie06", "Slasher", (180, 245, 145, 5, 32, 72), ( p, zombie, settings ) =>
		{
			// The settings call its reach something else than everyone else's.
			zombie.MeleeRange = settings["slasher_attack_range_melee", 72];
			zombie.MeleeHitSound = "Vietnam_Zombie_Slasher.SlashHit";
			zombie.MeleeMissSound = "Vietnam_Zombie_Slasher.SlashMiss";
		} );

		yield return Kind( "screamer", "Zombie Screamer", "Its scream hurts everyone around", "screamer", "vc_zombie07", "Screamer", (420, 245, 165, 25, 56, 42), ( p, zombie, settings ) =>
		{
			zombie.MeleeHitSound = "Vietnam_Zombie_Screamer.Punch";
			var scream = p.Root.AddComponent<ZombieScream>();
			scream.Radius = settings["screamer_scream_radius", 320];
			scream.Interval = settings["screamer_scream_interval_damage", 0.2f];
			scream.Length = settings["screamer_scream_duration_damage", 2.5f];
		}, attackCry: "AttackShort" );

		// The animals of the zombie mode. Their clips follow the humanoids' names, so the claws, flinches and rising serve them too.
		const string Critters = "models/props_critters/";

		yield return Kind( "hound", "Zombie Hound", "Runs you down and leaps at your throat", "dog", $"{Critters}zombie_dog", "Dog", (45, 315, 150, 8, 20, 160), ( p, zombie, _ ) =>
		{
			zombie.EyeHeight = 30;
			zombie.MeleeHitSound = "Vietnam_Zombie_Dog.Bite";
			// Its fur, or the bald skin.
			zombie.Skins = [0, 1];
		}, new( 36, 40 ), idle: "idle", swing: 20 );

		yield return Kind( "hound_burning", "Zombie Burning Hound", "A hound on fire, which sets you on fire", "dog_burning", $"{Critters}zombie_dog", "Dog", (40, 315, 150, 8, 20, 160), ( p, zombie, settings ) =>
		{
			zombie.EyeHeight = 30;
			zombie.MeleeHitSound = "Vietnam_Zombie_Dog.Bite";
			zombie.FireProof = true;
			zombie.Skins = [2];
			zombie.Parts = new() { ["flame"] = 1 };
			var fire = p.Root.AddComponent<ZombieFire>();
			fire.Damage = settings["dog_burning_flame_damage", 3];
			fire.Interval = settings["dog_burning_flame_damage_interval", 0.2f];
			fire.BurnTime = settings["dog_burning_ignite_damage_lifetime", 4];
		}, new( 36, 40 ), idle: "idle", swing: 20 );

		yield return Kind( "buffalo", "Zombie Buffalo", "Gores whoever it reaches, and charges from afar", "buffalo", $"{Critters}zombie_buffalo", "Buffalo", (2300, 200, 100, 42, 42, 108), ( p, zombie, settings ) =>
		{
			// Its settings name its speeds the other way round from everyone else's.
			zombie.RunSpeed = zombie.MoveSpeed = settings["run_speed_buffalo", 200];
			zombie.WalkSpeed = settings["walk_speed_buffalo", 100];
			zombie.EyeHeight = 52;
			zombie.MeleeHitSound = "Vietnam_Zombie_Buffalo.Ram";
			zombie.MeleeHullHalfSize = new( 20, 20, 24 );
		}, new( 60, 64 ), idle: "idle" );

		yield return Kind( "rat", "Zombie Rat", "Small and quick; it bursts after a while", "rat", $"{Critters}zombie_rat", "Rat", (8, 255, 110, 2, 108, 108), ( p, zombie, settings ) =>
		{
			zombie.PassesWires = true;
			zombie.EyeHeight = 8;
			zombie.MeleeHitSound = "Vietnam_Zombie_Rat.Bite";
			zombie.MeleeHullHalfSize = new( 8, 8, 8 );
			zombie.Skins = [0, 1];
			p.Root.AddComponent<ZombieFuse>().Delay = settings["rat_explode_time", 45];
		}, new( 14, 14 ), idle: "idle", swing: 16 );

		yield return Kind( "elephant", "Zombie Elephant", "Slow and huge; it gives birth to rats", "elephant", $"{Critters}zombie_elephant", "Elephant", (7475, 70, 70, 192, 96, 96), ( p, zombie, settings ) =>
		{
			zombie.EyeHeight = 100;
			zombie.MeleeHitSound = "Vietnam_Zombie_Elephant.TuskHit";
			zombie.MeleeHullHalfSize = new( 24, 24, 32 );
			zombie.StaggerShare = 1;
			zombie.Topples = true;
			p.Root.AddComponent<ZombieBirth>().Interval = settings["elephant_spawn_rat_timer", 3.5f];
		}, new( 110, 112 ), idle: "idle" );
	}
}
