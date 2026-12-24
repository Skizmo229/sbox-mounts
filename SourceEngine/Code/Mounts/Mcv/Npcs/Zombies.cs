using System;
using System.Globalization;
using System.Text.RegularExpressions;
using Sandbox.Npcs.Layers;
using Source1.Mcv;

namespace Source1.Mcv;

/// <summary>The zombies of the game's zombie mode, with the numbers from the game's file cfg/zombie_skill.cfg.</summary>
[Library]
public static class MilitaryConflictVietnamZombies
{
	/// <summary>Where the models of the zombies and their hats are.</summary>
	const string Folder = "models/zombies/";

	/// <summary>The hats of the horde: bandanas, straw hats and helmets of the Viet Cong.</summary>
	static readonly string[] Hats =
	[
		.. new[]
		{
			"bandana1", "bandana2", "coolie_01", "coolie_02", "coolie_03",
			"helmetvc_01", "helmetvc_02", "helmetvc_03", "helmetvc_04"
		}.Select( hat => $"{Folder}hats/hat_{hat}.mdl" )
	];
	/// <summary>The American helmets.</summary>
	static readonly string[] Helmets = [.. Enumerable.Range( 1, 4 ).Select( i => $"{Folder}hats/hat_helmetus_0{i}.mdl" )];

	/// <summary>The settings in the installed game's cfg/zombie_skill.cfg. If one is missing, the number given here is used.</summary>
	sealed class Settings
	{
		readonly Dictionary<string, float> _values = new( StringComparer.OrdinalIgnoreCase );

		/// <summary>
		/// Reads the file. Every line has the name of a setting and its number, either of which can be in quotation marks.
		/// </summary>
		internal static Settings Read()
		{
			var settings = new Settings();
			if ( Sandbox.Mounting.Directory.Get( Rounds.Mount ) is not SourceGameMount mount
				|| !mount.TryOpenContentFile( "cfg/zombie_skill.cfg", out var stream ) ) return settings;
			using var reader = new System.IO.StreamReader( stream );
			while ( reader.ReadLine() is { } line )
			{
				var match = Regex.Match( line, "^\\s*\"?(\\w+)\"?\\s+\"?([-+0-9.]+)\"?" );
				if ( match.Success
					&& float.TryParse( match.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var value ) )
					settings._values[match.Groups[1].Value] = value;
			}
			return settings;
		}

		/// <summary>A setting by its name without "zombie_", or the other number if the file doesn't have it.</summary>
		internal float this[string name, float otherwise] => _values.TryGetValue( $"zombie_{name}", out var value ) ? value : otherwise;
	}

	/// <summary>One kind of zombie.</summary>
	/// <param name="key">The name of the kind in the settings. Empty for the common kind.</param>
	/// <param name="model">The model, by its name if it is in the folder of the zombies, or else by its path without ".mdl".</param>
	/// <param name="cries">The name of the kind in the names of its sounds.</param>
	/// <param name="otherwise">The numbers for settings that the installed game doesn't have. Range is how near the zombie must be to
	/// swing. Reach is how far a swing goes, and how near the zombie must be to lunge. In inches, and in inches a second.</param>
	/// <param name="configure">Adds what only this kind can do.</param>
	/// <param name="size">The width and height of the body, in inches.</param>
	/// <param name="swing">How near the zombie must be to swing, in inches, in place of the setting.</param>
	/// <param name="facing">Which way the model in the file points, in degrees from ahead.</param>
	/// <param name="zoom">How large the zombie is in the spawn menu's picture. See <see cref="MenuPicture"/>.</param>
	static EntityDefinition Kind( string name, string title, string description, string key, string model, string cries,
		(float Health, float Run, float Walk, float Damage, float Range, float Reach) otherwise,
		Action<EntityPrefab, Zombie, Settings> configure = null, Vector2? size = null, string attackCry = "Attack",
		string idle = "idle01", float? swing = null, float facing = 0, float zoom = MenuPicture.BeingZoom ) =>
		new( Rounds.Mount, EntityKind.Npc, $"zombie_{name}", title, ZombiePicture.ModelFor( $"zombie_{name}", FileOf( model ) ), idle )
		{
			ModelPath = FileOf( model ),
			Description = description,
			Build = p =>
			{
				var settings = Settings.Read();
				var zombie = p.Npc<Zombie>();
				zombie.Cries = $"Vietnam_Zombie_{cries}";
				// The settings have other names for the health of two kinds.
				var healthKey = key switch { "" => "regular", "havok" => "havoc", _ => key };
				zombie.Health = zombie.MaxHealth = settings[$"health_{healthKey}", otherwise.Health];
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
				// The claws reach as far as in the game, but no swing is longer than an arm with a weapon. The setting has
				// greater numbers for kinds that lunge.
				var reach = settings[$"{attack}attack_melee_range", otherwise.Reach];
				zombie.MeleeRange = Math.Min( reach, 80 );

				var body = size ?? new( 32, 72 );
				p.Navigation( radius: body.x * 0.5f, height: body.y );
				p.Box( body.x, body.y );
				var senses = p.Root.GetComponent<SensesLayer>( true );
				senses.SightRange = 4096;

				p.Root.AddComponent<ZombieRise>();
				p.Root.AddComponent<ZombieFlinch>();
				// The parts are asked in this order, so whatever a kind can do comes before its claws.
				configure?.Invoke( p, zombie, settings );
				var claws = p.Root.AddComponent<ZombieClaws>();
				claws.Range = swing ?? settings[$"{attack}attack_range", otherwise.Range];
				claws.LungeRange = reach;
				claws.AttackCry = attackCry;
				(MenuPicture.Being with { Zoom = zoom }).Set( p.Root, facing );
			}
		};

	/// <summary>The path of a zombie's model. Only the animals' models are in another folder.</summary>
	static string FileOf( string model ) => model.Contains( '/' ) ? $"{model}.mdl" : $"{Folder}{model}.mdl";

	/// <summary>Gives a zombie effects that it has around it all the time.</summary>
	static void Wear( this EntityPrefab p, params string[] effects ) => p.Root.AddComponent<ZombieEffects>().Worn = [.. effects];

	/// <summary>All zombies, for the spawn menu.</summary>
	[Entities.Definitions]
	public static IEnumerable<EntityDefinition> All()
	{
		if ( !Gameplay.Npcs ) yield break;
		// The human zombies.
		yield return Kind( "horde", "Zombie Horde", "The common kind, in six bodies and nine hats",
			key: "", model: "vc_zombie01a", cries: "Horde",
			(Health: 80, Run: 225, Walk: 125, Damage: 6, Range: 42, Reach: 42), ( p, zombie, _ ) =>
		{
			zombie.Bodies = [.. new[] { "01a", "01b", "02a", "02b", "03a", "03b" }.Select( body => $"{Folder}vc_zombie{body}.mdl" )];
			zombie.Hats = [.. Hats];
			// The game has all of the horde in the same white cloth. Here each has clothes of a random color.
			zombie.RandomClothes = true;
		} );

		yield return Kind( "armor", "Zombie Armor", "Takes twice as much, and may drop supplies",
			key: "armor", model: "us_zombie01", cries: "Horde",
			(Health: 160, Run: 215, Walk: 120, Damage: 8, Range: 42, Reach: 64), ( p, zombie, settings ) =>
		{
			zombie.Hats = [.. Helmets];
			zombie.HatChance = 0.75f;
			zombie.MedicDrop = settings["armor_spawn_medic_chance", 0.075f];
			zombie.AmmoDrop = settings["armor_spawn_support_chance", 0.1f];
		} );

		yield return Kind( "punji", "Zombie Punji", "Throws spikes, and charges when it's badly hurt",
			key: "ranged", model: "us_zombie02", cries: "Punji",
			(Health: 200, Run: 215, Walk: 115, Damage: 16, Range: 42, Reach: 42), ( p, zombie, settings ) =>
		{
			zombie.MeleeHitSound = "Vietnam_Zombie_Punji.Punch";
			var spikes = p.Root.AddComponent<ZombieSpikes>();
			spikes.Damage = settings["ranged_bolt_damage", 16];
			spikes.Velocity = settings["ranged_bolt_velocity", 1220];
			spikes.ChargeSpeed = settings["ranged_charge_speed_lowhealth", 255];
		} );

		yield return Kind( "gunner", "Zombie Gunner", "Fires an M60 from the hip",
			key: "gun", model: "us_zombie03", cries: "Gunner",
			(Health: 520, Run: 185, Walk: 105, Damage: 22, Range: 32, Reach: 80), ( p, zombie, settings ) =>
		{
			zombie.MeleeHitSound = "Vietnam_Zombie_Gunner.GunBash";
			zombie.AmmoDrop = settings["gun_drop_ammo_chance", 0.5f];
			p.Root.AddComponent<ZombieGun>().Cooldown = settings["gun_refire_cooldown_time", 5];
		} );

		yield return Kind( "havoc", "Zombie Havoc", "A giant with a machine gun",
			key: "havok", model: "us_zombie06", cries: "Havok",
			(Health: 1360, Run: 195, Walk: 110, Damage: 36, Range: 42, Reach: 80), ( p, zombie, settings ) =>
		{
			zombie.MeleeHitSound = "Vietnam_Zombie_Havok.GunBash";
			zombie.EyeHeight = 78;
			zombie.AmmoDrop = settings["havok_drop_ammo_chance", 0.75f];
			// Its gun is the M1919A6, with the numbers of the weapon's script in the game.
			var gun = p.Root.AddComponent<ZombieGun>();
			gun.Cooldown = settings["havok_refire_cooldown_time", 6];
			(gun.Damage, gun.RoundsPerMinute, gun.FireSound) = (5, 450, "Weapon_Turrets_M2Browning.Single");
		}, size: new( 40, 86 ) );

		yield return Kind( "bloat", "Zombie Bloat", "Throws up and leaves gas behind",
			key: "bloat", model: "us_zombie04", cries: "Bloat",
			(Health: 460, Run: 140, Walk: 110, Damage: 15, Range: 40, Reach: 40), ( p, zombie, settings ) =>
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
		}, size: new( 36, 78 ) );

		yield return Kind( "orange", "Zombie Orange", "Throws up and leaks Agent Orange",
			key: "orange", model: "us_zombie05", cries: "Bloat",
			(Health: 1265, Run: 130, Walk: 90, Damage: 33, Range: 42, Reach: 64), ( p, zombie, settings ) =>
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
		}, size: new( 40, 86 ) );

		yield return Kind( "napalm", "Zombie Napalm", "On fire, and sets you on fire",
			key: "burning", model: "vc_zombie04", cries: "Napalm",
			(Health: 180, Run: 255, Walk: 155, Damage: 10, Range: 30, Reach: 160), ( p, zombie, settings ) =>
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

		yield return Kind( "kamikaze", "Zombie Kamikaze", "Lights its dynamite and runs at you",
			key: "bomber", model: "vc_zombie05", cries: "Kamikaze",
			(Health: 120, Run: 210, Walk: 155, Damage: 8, Range: 42, Reach: 42), ( p, zombie, settings ) =>
		{
			var dynamite = p.Root.AddComponent<ZombieDynamite>();
			dynamite.Damage = settings["bomber_damage", 42];
			dynamite.Radius = settings["bomber_radius", 224];
			dynamite.RushSpeed = settings["bomber_charge_speed_suicide", 315];
		} );

		yield return Kind( "slasher", "Zombie Slasher", "Cuts again and again with a sickle",
			key: "slasher", model: "vc_zombie06", cries: "Slasher",
			(Health: 180, Run: 245, Walk: 145, Damage: 5, Range: 32, Reach: 72), ( p, zombie, settings ) =>
		{
			// The settings have another name for the reach of this kind than for all others.
			zombie.MeleeRange = settings["slasher_attack_range_melee", 72];
			zombie.MeleeHitSound = "Vietnam_Zombie_Slasher.SlashHit";
			zombie.MeleeMissSound = "Vietnam_Zombie_Slasher.SlashMiss";
		} );

		yield return Kind( "screamer", "Zombie Screamer", "Its scream hurts everyone around",
			key: "screamer", model: "vc_zombie07", cries: "Screamer",
			(Health: 420, Run: 245, Walk: 165, Damage: 25, Range: 56, Reach: 42), ( p, zombie, settings ) =>
		{
			zombie.MeleeHitSound = "Vietnam_Zombie_Screamer.Punch";
			var scream = p.Root.AddComponent<ZombieScream>();
			scream.Radius = settings["screamer_scream_radius", 320];
			scream.Interval = settings["screamer_scream_interval_damage", 0.2f];
			scream.Length = settings["screamer_scream_duration_damage", 2.5f];
		}, attackCry: "AttackShort" );

		// The animals of the zombie mode. Their clips have the same names as those of the human zombies, so the claws, the flinches and the
		// climbing out of the ground work for them too.
		const string Critters = "models/props_critters/";

		yield return Kind( "hound", "Zombie Hound", "Runs you down and leaps at your throat",
			key: "dog", model: $"{Critters}zombie_dog", cries: "Dog",
			(Health: 45, Run: 315, Walk: 150, Damage: 8, Range: 20, Reach: 160), ( p, zombie, _ ) =>
		{
			zombie.EyeHeight = 30;
			zombie.MeleeHitSound = "Vietnam_Zombie_Dog.Bite";
			// One skin has fur and the other is bald.
			zombie.Skins = [0, 1];
		}, size: new( 36, 40 ), idle: "idle", facing: -90, zoom: 1.65f, swing: 20 );

		yield return Kind( "hound_burning", "Zombie Burning Hound", "A hound on fire, which sets you on fire",
			key: "dog_burning", model: $"{Critters}zombie_dog", cries: "Dog",
			(Health: 40, Run: 315, Walk: 150, Damage: 8, Range: 20, Reach: 160), ( p, zombie, settings ) =>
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
		}, size: new( 36, 40 ), idle: "idle", facing: -90, zoom: 1.65f, swing: 20 );

		yield return Kind( "buffalo", "Zombie Buffalo", "Gores whoever it reaches, and charges from afar",
			key: "buffalo", model: $"{Critters}zombie_buffalo", cries: "Buffalo",
			(Health: 2300, Run: 200, Walk: 100, Damage: 42, Range: 42, Reach: 108), ( p, zombie, settings ) =>
		{
			// The settings of its speeds have the words of their names the other way around.
			zombie.RunSpeed = zombie.MoveSpeed = settings["run_speed_buffalo", 200];
			zombie.WalkSpeed = settings["walk_speed_buffalo", 100];
			zombie.EyeHeight = 52;
			zombie.MeleeHitSound = "Vietnam_Zombie_Buffalo.Ram";
			zombie.MeleeHullHalfSize = new( 20, 20, 24 );
		}, size: new( 60, 64 ), idle: "idle", facing: -90, zoom: 1.75f );

		yield return Kind( "rat", "Zombie Rat", "Small and quick; it bursts after a while",
			key: "rat", model: $"{Critters}zombie_rat", cries: "Rat",
			(Health: 8, Run: 255, Walk: 110, Damage: 2, Range: 108, Reach: 108), ( p, zombie, settings ) =>
		{
			zombie.PassesWires = true;
			zombie.EyeHeight = 8;
			zombie.MeleeHitSound = "Vietnam_Zombie_Rat.Bite";
			zombie.MeleeHullHalfSize = new( 8, 8, 8 );
			zombie.Skins = [0, 1];
			p.Root.AddComponent<ZombieFuse>().Delay = settings["rat_explode_time", 45];
		}, size: new( 14, 14 ), idle: "idle", facing: -90, zoom: 2.15f, swing: 16 );

		yield return Kind( "elephant", "Zombie Elephant", "Slow and huge; it gives birth to rats",
			key: "elephant", model: $"{Critters}zombie_elephant", cries: "Elephant",
			(Health: 7475, Run: 70, Walk: 70, Damage: 192, Range: 96, Reach: 96), ( p, zombie, settings ) =>
		{
			zombie.EyeHeight = 100;
			zombie.MeleeHitSound = "Vietnam_Zombie_Elephant.TuskHit";
			zombie.MeleeHullHalfSize = new( 24, 24, 32 );
			zombie.StaggerShare = 1;
			zombie.Topples = true;
			p.Root.AddComponent<ZombieBirth>().Interval = settings["elephant_spawn_rat_timer", 3.5f];
		}, size: new( 110, 112 ), idle: "idle", facing: -90, zoom: 1.95f );
	}
}
