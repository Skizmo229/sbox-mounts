using System;

namespace Source1.Mcv;

/// <summary>
/// What the weapons add to the mount: a prefab for every weapon script of the game, and the things on maps and in the hands of players that
/// belong to weapons.
/// </summary>
public sealed partial class MilitaryConflictVietnam
{
	internal override ViewModel AddWeaponViewModel( GameObject root ) => root.AddComponent<WeaponViewModel>();

	/// <summary>The box that a map's item for ammunition becomes, or what the shared code has for other items.</summary>
	internal override (string Model, Func<GameObject, Component> Configure)? MapPickup( string className )
	{
		if ( !Gameplay.Weapons ) return base.MapPickup( className );
		return className switch
		{
			"item_ammobox_us" => ("models/weapons/w_box.mdl", go => SupplyBox.Place( go, false )),
			"item_ammobox_vc" => ("models/weapons/w_vcammobox.mdl", go => SupplyBox.Place( go, false )),
			_ => base.MapPickup( className )
		};
	}

	/// <summary>Turns a map's scenery into a box that can be used if it has the model of one.</summary>
	internal override Func<GameObject, Component> PropUse( Model model ) =>
		Gameplay.Weapons && SupplyBox.HealsAs( model ) is { } heals ? go => SupplyBox.Place( go, heals, SupplyBox.Sources.Prop ) : null;

	internal override string WeaponHoldName( string name, SourceModelWeaponData script ) =>
		HumanWeaponPose.HoldName( script?.PlayerAnimationExtension );

	/// <summary>The body that was checked last, and whether it fits.</summary>
	Model _checkedBody;
	bool _bodyFits;

	/// <summary>
	/// Whether the poses for this game's weapons fit a body. They are made for the skeleton of the human, so any body with the same arms
	/// will do.
	/// </summary>
	internal override bool FitsWeaponHolds( Model body )
	{
		if ( body == _checkedBody ) return _bodyFits;
		_checkedBody = body;
		var human = Model.Load( "models/citizen_human/human.vmdl" );
		return _bodyFits = body is { IsError: false } && ArmBones.All( name => HaveSameBone( body, human, name ) );
	}

	/// <summary>The bones that the poses for weapons move.</summary>
	static readonly string[] ArmBones =
	[
		"spine_2", "clavicle_R", "arm_upper_R", "arm_lower_R", "hand_R", "hold_R", "arm_lower_L", "hand_L", "hold_L"
	];

	/// <summary>Whether two models both have a bone, in the same place on the bone it hangs from.</summary>
	static bool HaveSameBone( Model one, Model other, string name )
	{
		if ( one.Bones.GetBone( name ) is not { } first || other.Bones.GetBone( name ) is not { } second ) return false;
		return first.LocalTransform.Position.Distance( second.LocalTransform.Position ) < 0.1f
			&& first.LocalTransform.Rotation.Distance( second.LocalTransform.Rotation ) < 1;
	}

	internal override bool AnchorsWeaponHold( Model body ) => FitsWeaponHolds( body );

	/// <summary>The models of the M1 Garand and the flamethrowers have a hand bone, which is nowhere near the grip.</summary>
	internal override bool IgnoresHandBones => true;

	/// <summary>
	/// How the holder's body holds a gun of a type, and its place in the weapon bar. Null for a type that isn't an ordinary gun.
	/// </summary>
	static (string Hold, WeaponBucket Bucket)? Family( string type ) => type switch
	{
		"pistol" or "revolver" or "machinepistol" => ("pistol", WeaponBucket.Sidearm),
		"submachinegun" => ("smg", WeaponBucket.Primary),
		"rifle" or "carbine" or "battlerifle" or "boltactionrifle" or "machinegun" => ("rifle", WeaponBucket.Primary),
		"sniperrifle" or "ptrd" => ("rifle", WeaponBucket.ShotgunOrPrecision),
		"shotgun" => ("shotgun", WeaponBucket.ShotgunOrPrecision),
		_ => null
	};

	partial void AddWeapons( IEnumerable<SourceModelWeaponData> scripts, List<EntityDefinition> entities )
	{
		var weapons = ScriptedWeapons( scripts ).ToArray();
		entities.AddRange( weapons );
		var types = scripts.OfType<ScriptWeapon>()
			.ToDictionary( data => data.ClassName["weapon_".Length..], data => data.WeaponType?.ToLowerInvariant() );
		_listed = weapons.Where( entity => entity.Kind == EntityKind.Weapon )
			.ToLookup( entity => HeadingOf( entity.Name, types.GetValueOrDefault( entity.Name ) ) );
	}

	/// <summary>All weapons, by their heading in the spawn menu.</summary>
	ILookup<string, EntityDefinition> _listed;

	/// <summary>The headings of the page of weapons, in its order.</summary>
	static readonly string[] Headings =
	[
		"Rifles", "Carbines", "Battle Rifles", "Bolt-Action Rifles", "Sniper Rifles", "Submachine Guns", "Machine Guns", "Shotguns",
		"Pistols", "Revolvers", "Machine Pistols", "Pairs of Guns", "Launchers", "Rifle Grenades", "Flamethrowers and Chainsaws",
		"Grenades", "Charges and Mines", "Melee", "Equipment"
	];

	/// <summary>The heading for a weapon, by its name and the type in its script.</summary>
	static string HeadingOf( string name, string type )
	{
		if ( name.StartsWith( "dual_", StringComparison.Ordinal ) ) return "Pairs of Guns";
		return type switch
		{
			"rifle" => "Rifles",
			"carbine" => "Carbines",
			"battlerifle" => "Battle Rifles",
			"boltactionrifle" => "Bolt-Action Rifles",
			"sniperrifle" or "ptrd" => "Sniper Rifles",
			"submachinegun" => "Submachine Guns",
			"machinegun" => "Machine Guns",
			"shotgun" => "Shotguns",
			"pistol" => "Pistols",
			"revolver" => "Revolvers",
			"machinepistol" => "Machine Pistols",
			"rocketlauncher" or "grenadelauncher" or "crossbow" => "Launchers",
			"riflegrenade" => "Rifle Grenades",
			"flamethrower" or "chainsaw" => "Flamethrowers and Chainsaws",
			"grenade" or "smokegrenade" or "incendiary" => "Grenades",
			"c4" or "mine" => "Charges and Mines",
			"melee" or "fists" => "Melee",
			_ => "Equipment"
		};
	}

	partial void ListWeapons( List<SpawnPage> pages )
	{
		if ( _listed is null ) return;
		var sections = Headings.Select( heading => Section( heading, _listed[heading].OrderBy( entity => entity.Title ) ) );
		pages.Add( new( "weapons", "Weapons", "All of the game's weapons, by type", "target", [.. sections] ) );
	}

	/// <summary>The prefabs of all weapons, and of the boxes to spawn.</summary>
	IEnumerable<EntityDefinition> ScriptedWeapons( IEnumerable<SourceModelWeaponData> scripts )
	{
		yield return Css.Prefabs.Effects.Explosion( Ident, "explosion", "BaseExplosionEffect.Sound", 350 );
		foreach ( var box in SupplyBoxes() ) yield return box with { Title = $"Supplies: {box.Title}" };
		var classes = scripts.Select( data => data.ClassName ).ToHashSet( StringComparer.OrdinalIgnoreCase );
		var titles = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase );
		foreach ( var data in scripts.OfType<ScriptWeapon>() )
		{
			var name = data.ClassName["weapon_".Length..];
			titles[name] = WeaponFacts?.Name( data ) ?? name.Replace( '_', ' ' ).ToUpperInvariant();
		}
		foreach ( var data in scripts.OfType<ScriptWeapon>() )
		{
			var name = data.ClassName["weapon_".Length..];
			var title = titles[name];
			// The game has the same name for several weapons. In the spawn menu they get something to tell them apart. In a player's hands
			// they have only the name.
			var variant = titles.Values.Count( other => other == title ) > 1 ? Variant( name, titles ) : null;
			var parts = MakeWeapon( new( data, name, title, GrenadeOf( name, classes ) ) );
			foreach ( var part in parts ?? [] )
				yield return variant is not null && part.Kind == EntityKind.Weapon ? part with { Title = $"{title} ({variant})" } : part;
		}
	}

	/// <summary>The boxes of ammunition and bandages to spawn.</summary>
	IEnumerable<EntityDefinition> SupplyBoxes() =>
	[
		SupplyBox.Item( Ident, "ammobox_us", "Ammunition Box (US)", "models/weapons/w_box.mdl", heals: false ),
		SupplyBox.Item( Ident, "ammobox_vc", "Ammunition Box (Viet Cong)", "models/weapons/w_vcammobox.mdl", heals: false ),
		SupplyBox.Item( Ident, "medicbox_us", "Medical Kit (US)", "models/weapons/w_medicbox.mdl", heals: true ),
		SupplyBox.Item( Ident, "medicbox_vc", "Medical Kit (Viet Cong)", "models/weapons/w_vcmedicbox.mdl", heals: true )
	];

	/// <summary>How a weapon differs from the others with the same name. Null for the plain one.</summary>
	static string Variant( string name, IReadOnlyDictionary<string, string> titles ) => name switch
	{
		"c96_stock" => "Stock",
		"type64p" => "Pistol",
		"type69_rpg" => "Type 69",
		"minigun_zombie" => "Zombies Minigun",
		_ when name.EndsWith( "_zombie", StringComparison.Ordinal ) => "Zombies",
		_ when name.EndsWith( "_us", StringComparison.Ordinal ) => "US",
		_ when name.EndsWith( "_vc", StringComparison.Ordinal ) => "Viet Cong",
		// This says which rifle the grenade goes on. One of the grenades has the name of its rifle, which would say nothing.
		_ when name.EndsWith( "_riflegrenade", StringComparison.Ordinal ) =>
			titles.GetValueOrDefault( name[..name.LastIndexOf( '_' )] ) is { } rifle && rifle != titles[name] ? rifle : "Rifle Grenade",
		_ => null
	};

	/// <summary>Whether a weapon is an ordinary gun, which fires bullets from a magazine.</summary>
	internal static bool IsGun( ScriptWeapon data ) =>
		data is { ClipSize: > 0, PlayerDamage: > 0, CycleTime: > 0 } && Family( data.WeaponType?.ToLowerInvariant() ) is not null;

	/// <summary>
	/// The name of the weapon that is only the grenade that a rifle can also fire: the launcher under its barrel, or its rifle grenade.
	/// Null for a weapon without one.
	/// </summary>
	static string GrenadeOf( string name, ISet<string> classes )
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

	/// <summary>Whether the weapon that is only a grenade is a launcher under a barrel.</summary>
	static bool IsUnderbarrel( string grenade ) => grenade is "m203" or "xm148" or "gp25";

	/// <summary>
	/// The model, the trail and the explosion of the round that a launcher under a barrel or a rifle grenade fires. The sound is null for
	/// the usual one.
	/// </summary>
	static (string Model, string Trail, string Family, string Sound) GrenadeRound( string grenade )
	{
		if ( !IsUnderbarrel( grenade ) )
			return (Rounds + RifleGrenade( grenade ), "vietnam_weaponeffect_riflegrenade", "handgrenade", "BaseGrenade.Explode");
		var model = grenade == "gp25" ? "gren_vog25.mdl" : "gren.mdl";
		return (Rounds + model, "vietnam_weaponeffect_ubgrenade", "underbarrelgrenade", null);
	}

	/// <summary>
	/// What the skins of a weapon's model are called, for the weapons whose skin a player can change. The game has no such choice, so these
	/// names are this mount's own.
	/// </summary>
	static string[] SkinNamesOf( string name ) => name switch
	{
		"css" => ["Black", "White"],
		"m18" or "m18r" => ["Red", "Green", "Yellow", "Violet", "Grey"],
		"swm49" or "dual_swm49" => ["Wood", "Ivory"],
		"m79" => ["Standard", "Tiger stripe"],
		_ => null
	};

	/// <summary>What the prefab of a weapon is made from.</summary>
	/// <param name="Data">The weapon's script.</param>
	/// <param name="Name">The name of the script without weapon_. The prefab has it too.</param>
	/// <param name="Title">The name that players read.</param>
	/// <param name="Grenade">The name of the weapon that is only this rifle's grenade, or null. See <see cref="GrenadeOf"/>.</param>
	sealed record Blueprint( ScriptWeapon Data, string Name, string Title, string Grenade )
	{
		/// <summary>The type of weapon in the script, in lower case.</summary>
		internal string Type => Data.WeaponType?.ToLowerInvariant();
	}

	/// <summary>The prefabs of a weapon and of its viewmodel, or null for a type of weapon that this mount doesn't have.</summary>
	IEnumerable<EntityDefinition> MakeWeapon( Blueprint print )
	{
		var data = print.Data;
		var type = print.Type;
		data.SkinNames ??= SkinNamesOf( print.Name );
		// The crossbow's script names the muzzle flash of a flare gun, but the crossbow's shot never asks for it.
		if ( type == "crossbow" ) data.Flash = data.AimedFlash = data.WorldMuzzleParticle = null;
		if ( IsGun( data ) && Family( type ) is { } family ) return MakeGun( print, family.Hold, family.Bucket );
		return type switch
		{
			"rocketlauncher" => MakeRocketLauncher( print ),
			"grenadelauncher" => data.PrimaryAmmo is null ? null : MakeGrenadeLauncher( print ),
			"riflegrenade" => MakeGrenadeLauncher( print ),
			"crossbow" => MakeLauncher( print, WeaponBucket.ShotgunOrPrecision, "rifle",
				"models/weapons/crossbow_bolt.mdl", "weapon_crossbow_bolt_trail", round: Launcher.RoundTypes.Bolt ),
			"flaregun" => MakeLauncher( print, WeaponBucket.Equipment, "pistol",
				Rounds + "flare.mdl", print.Name == "m8" ? "env_flare_us_trail" : "env_flare_trail", round: Launcher.RoundTypes.Flare ),
			"grenade" => MakeGrenade( print, GrenadeWeapon.Payloads.Frag ),
			"smokegrenade" => MakeGrenade( print, print.Name == "m6a1" ? GrenadeWeapon.Payloads.Gas : GrenadeWeapon.Payloads.Smoke ),
			"incendiary" => MakeGrenade( print, GrenadeWeapon.Payloads.Molotov ),
			"c4" => MakeGrenade( print, GrenadeWeapon.Payloads.Charge ),
			"mine" => MakeSet<MineLayer>( print, WeaponBucket.Explosive, "slam", _ => { } ),
			"melee" => MakeBlade( print ),
			"fists" => WithIconCard( print,
				MakeSet<Melee>( print, WeaponBucket.Melee, WeaponHolds.Fists, weapon => ConfigureKick( weapon, data ) ) ),
			"flamethrower" or "chainsaw" => MakeSprayer( print ),
			"equipment" => MakeEquipment( print ),
			_ => null
		};
	}

	/// <summary>The prefabs of a weapon with one of this mount's classes, and of its viewmodel.</summary>
	/// <param name="print">What it's made from.</param>
	/// <param name="bucket">Its place in the weapon bar.</param>
	/// <param name="hold">How the holder's body holds it.</param>
	/// <param name="configure">Sets what is special about this weapon.</param>
	/// <param name="clips">The set of the viewmodel's clips that it plays.</param>
	IEnumerable<EntityDefinition> MakeSet<T>( Blueprint print, WeaponBucket bucket, string hold, Action<T> configure,
		WeaponViewModel.ClipSets clips = default ) where T : Weapon, new() =>
		EntityPrefab.WeaponSet<T>( Ident, bucket, print.Name, print.Title, print.Data.WorldModel, print.Data.ViewModel, weapon =>
		{
			weapon.DisplayName = print.Title;
			weapon.HoldType = hold;
			weapon.AddComponent<WeaponWeight>().Real = print.Data.Mass;
			weapon.AddComponent<WeaponOptions>();
			PictureOf( print ).Set( weapon.GameObject );
			configure( weapon );
		}, view => ConfigureView( view, print.Data, clips ) )
		.Select( part => part.Kind == EntityKind.Weapon ? part with { PreviewModel = WeaponPictureLoader.PathOf( print.Name ) } : part );

	/// <summary>How the spawn menu takes its picture of a weapon.</summary>
	static MenuPicture PictureOf( Blueprint print )
	{
		if ( print.Name.StartsWith( "dual_", StringComparison.Ordinal ) ) return MenuPicture.Pair;
		return print.Type switch
		{
			"pistol" or "revolver" or "flaregun" => MenuPicture.Pistol,
			"grenade" or "smokegrenade" or "incendiary" or "c4" or "mine" or "fists" => MenuPicture.Thing,
			// A mask from the front
			"equipment" when print.Name.StartsWith( "gasmask", StringComparison.Ordinal ) =>
				MenuPicture.Thing with { Pitch = 4, Yaw = 195 },
			"equipment" when print.Name.StartsWith( "medicbox", StringComparison.Ordinal ) => MenuPicture.MedicalKit,
			"equipment" => MenuPicture.Thing,
			_ => MenuPicture.Gun
		};
	}

	IEnumerable<EntityDefinition> MakeGun( Blueprint print, string hold, WeaponBucket bucket )
	{
		if ( print.Name.StartsWith( "dual_", StringComparison.Ordinal ) ) hold = WeaponHolds.DualPistols;
		return MakeSet<Firearm>( print, bucket, hold, weapon =>
		{
			ConfigureGun( weapon, print.Data );
			weapon.Npc = NpcUse( print.Type, weapon.PrimaryAutomatic, weapon.Npc );
			if ( print.Grenade is not { } grenade ) return;
			// In the game, a player carries the launcher under a barrel as an item of its own. A rifle grenade is put on the rifle.
			if ( IsUnderbarrel( grenade ) )
			{
				weapon.LauncherWeapon = grenade;
				return;
			}
			weapon.GrenadeScript = "weapon_" + grenade;
			weapon.GrenadeClips = WeaponViewModel.ClipSets.RifleGrenade;
			(weapon.RoundModel, weapon.RoundTrail, weapon.BlastFamily, weapon.BlastSound) = GrenadeRound( grenade );
		} );
	}

	/// <summary>The prefabs of a weapon that fires a round that flies.</summary>
	/// <param name="print">What it's made from.</param>
	/// <param name="bucket">Its place in the weapon bar.</param>
	/// <param name="hold">How the holder's body holds it.</param>
	/// <param name="model">The model of the round.</param>
	/// <param name="trail">The particle effect behind the round.</param>
	/// <param name="family">The game's name for the kind of explosion.</param>
	/// <param name="sound">The sound of the explosion, or null for the usual one.</param>
	/// <param name="round">The kind of round.</param>
	/// <param name="clips">The set of the viewmodel's clips that it plays.</param>
	IEnumerable<EntityDefinition> MakeLauncher( Blueprint print, WeaponBucket bucket, string hold, string model, string trail,
		string family = null, string sound = null, Launcher.RoundTypes round = default, WeaponViewModel.ClipSets clips = default ) =>
		MakeSet<Launcher>( print, bucket, hold, weapon =>
		{
			ConfigureGun( weapon, print.Data );
			weapon.PrimaryAutomatic = false;
			weapon.Round = round;
			(weapon.RoundModel, weapon.RoundTrail, weapon.BlastFamily, weapon.BlastSound) = (model, trail, family, sound);
			weapon.Npc = NpcThrow( weapon.Npc, 4096 );
		}, clips );

	IEnumerable<EntityDefinition> MakeRocketLauncher( Blueprint print ) => print.Name switch
	{
		"kolos" => MakeLauncher( print, WeaponBucket.Explosive, "rpg", Rounds + "kolos_rocket.mdl", "kolos_missile_trail",
			"kolosmissile", "KolosMissileExplosionEffect.Sound" ),
		"xm202" => MakeLauncher( print, WeaponBucket.Explosive, "rpg", Rounds + "m202_rocket.mdl", "rpg_missile_trail",
			"xm202rocket", "XM202MissileExplosionEffect.Sound" ),
		_ => MakeLauncher( print, WeaponBucket.Explosive, "rpg", Rounds + Rocket( print.Name ), "rpg_missile_trail", "rpgrocket" )
	};

	/// <summary>The model of the rocket that a launcher fires.</summary>
	static string Rocket( string name ) => name switch
	{
		"bazooka" => "bazooka_rocket.mdl",
		"panzerschreck" => "panzerschreck_rocket.mdl",
		"m72" => "m72_rocket.mdl",
		"rpg2" => "rpg2_rocket.mdl",
		_ => "rpg7_rocket.mdl"
	};

	/// <summary>
	/// The prefabs of a weapon that is only a launcher under a barrel, only a rifle grenade, or a grenade launcher by itself. The China
	/// Lake and the M79s are launchers by themselves, and fire the round that the M203 under a barrel does.
	/// </summary>
	IEnumerable<EntityDefinition> MakeGrenadeLauncher( Blueprint print )
	{
		var isRifleGrenade = print.Type == "riflegrenade";
		var isUnderbarrel = IsUnderbarrel( print.Name );
		var (model, trail, family, sound) = GrenadeRound( isRifleGrenade || isUnderbarrel ? print.Name : "m203" );
		WeaponViewModel.ClipSets clips = default;
		if ( isRifleGrenade ) clips = WeaponViewModel.ClipSets.RifleGrenade;
		else if ( isUnderbarrel ) clips = WeaponViewModel.ClipSets.Underbarrel;
		var hold = isRifleGrenade ? "rifle" : "shotgun";
		return MakeLauncher( print, WeaponBucket.Explosive, hold, model, trail, family, sound, clips: clips );
	}

	/// <summary>The prefabs of anything that is thrown.</summary>
	IEnumerable<EntityDefinition> MakeGrenade( Blueprint print, GrenadeWeapon.Payloads payload ) =>
		MakeSet<GrenadeWeapon>( print, WeaponBucket.Explosive, "grenade", weapon =>
		{
			weapon.Payload = payload;
			// The M18's smokes are spread over two scripts, with gray in one of them and the colors in the other.
			weapon.SmokeScripts = print.Name is "m18" or "m18r" ? ["weapon_m18r", "weapon_m18"] : null;
			weapon.ProjectileModel = print.Data.WorldModel;
			weapon.ProjectileDamage = print.Data.ExplosionDamage;
			weapon.ExplosionRadius = print.Data.ExplosionRadius;
			weapon.Npc = NpcThrow( weapon.Npc, 2048 );
		} );

	IEnumerable<EntityDefinition> MakeBlade( Blueprint print ) => MakeSet<Melee>( print, WeaponBucket.Melee, "melee", weapon =>
	{
		ConfigureKick( weapon, print.Data );
		weapon.Npc = weapon.Npc with
		{
			MinRange = 0,
			// This is measured from the feet of one to the feet of the other, so it has the width of a body on top of the reach. If it were
			// any more, soldiers would stand and swing at the air.
			MaxRange = print.Data.MeleeRange + 26,
			BurstMin = 1,
			BurstMax = 2,
			RestMin = 0.5f,
			RestMax = 1.2f
		};
	} );

	/// <summary>The prefabs of a flamethrower or of the chainsaw.</summary>
	IEnumerable<EntityDefinition> MakeSprayer( Blueprint print ) => MakeSet<Sprayer>( print, WeaponBucket.Explosive, "shotgun", weapon =>
	{
		ConfigureGun( weapon, print.Data );
		weapon.PrimaryAutomatic = true;
		weapon.Cuts = print.Type == "chainsaw";
		weapon.Npc = weapon.Npc with { MaxRange = weapon.Cuts ? 72 : 440, BurstMin = 10, BurstMax = 25 };
	} );

	/// <summary>The prefabs of a thing that isn't a weapon, or null for one that this mount doesn't have.</summary>
	IEnumerable<EntityDefinition> MakeEquipment( Blueprint print )
	{
		if ( print.Name.StartsWith( "binoculars", StringComparison.Ordinal ) ) return MakeBinoculars( print );
		if ( print.Name.StartsWith( "gasmask", StringComparison.Ordinal ) ) return MakeGasMask( print );
		return print.Name switch
		{
			"ammobox_us" or "ammobox_vc" => MakeSupplies( weapon => weapon.Drops = true ),
			"medicbox_us" or "medicbox_vc" => MakeSupplies( weapon => weapon.Drops = weapon.Heals = true ),
			"morphine" => WithIconCard( print, MakeSupplies( weapon => weapon.Heals = true ) ),
			_ => null
		};

		IEnumerable<EntityDefinition> MakeSupplies( Action<Supplies> configure ) =>
			MakeSet( print, WeaponBucket.Equipment, "slam", configure );
	}

	IEnumerable<EntityDefinition> MakeBinoculars( Blueprint print ) => MakeSet<Binoculars>( print, WeaponBucket.Equipment, "slam", weapon =>
	{
		ConfigureGun( weapon, print.Data );
		weapon.PrimaryAutomatic = false;
		weapon.ChangesStrike = print.Name is "binoculars_us" or "binoculars_vc";
		weapon.Support = print.Name switch
		{
			// The game's hint for the American ones says to call an air strike, and the one for the Viet Cong's an artillery strike.
			"binoculars_us" => Strike.Kinds.Napalm,
			"binoculars_vc" => Strike.Kinds.Artillery,
			"binoculars_artillery" => Strike.Kinds.Artillery,
			"binoculars_barrage" => Strike.Kinds.Barrage,
			"binoculars_napalm" => Strike.Kinds.Napalm,
			"binoculars_phosphorus" => Strike.Kinds.Phosphorus,
			_ => Strike.Kinds.None
		};
		weapon.UsesAmmo = weapon.Support != Strike.Kinds.None && !weapon.ChangesStrike;
	} );

	IEnumerable<EntityDefinition> MakeGasMask( Blueprint print ) => MakeSet<GasMask>( print, WeaponBucket.Equipment, "slam",
		weapon => weapon.UsesAmmo = weapon.PrimaryAutomatic = false );

	/// <summary>Has the spawn menu picture a weapon by the game's own icon on a card, if there is a card for it.</summary>
	IEnumerable<EntityDefinition> WithIconCard( Blueprint print, IEnumerable<EntityDefinition> parts ) => parts.Select( part =>
		part.Kind == EntityKind.Weapon && HasIconCard( print.Name ) ? part with { PreviewModel = IconCard( print.Name ) } : part );

	/// <summary>The model of the grenade that a rifle fires, by the name of the weapon that is only the grenade.</summary>
	static string RifleGrenade( string name ) => name.Split( '_' )[0] switch
	{
		"g43" or "kar98k" or "vz24" => "shell_rg_ger.mdl",
		"m14" or "m14l" or "m1903" or "m1c" or "m1g" or "m2c" or "mas36" or "mas49" => "shell_rg_us.mdl",
		_ => "shell_rg_vc.mdl"
	};

	static void ConfigureGun( Firearm weapon, ScriptWeapon data )
	{
		weapon.PrimaryAutomatic = data.FullAuto == true;
		weapon.MuzzleFlashParticle = data.Flash;
		weapon.Ballistics = weapon.Ballistics with { SpreadBase = Vector2.One * data.Spread };
		ConfigureKick( weapon, data );
		if ( data.TracerFrequency > 0 ) weapon.TracerFrequency = data.TracerFrequency;
	}

	static void ConfigureKick( Weapon weapon, ScriptWeapon data )
	{
		// Each shot slides the view (see Firearm.KickView). Only rifle grenades and blades jolt it as well.
		weapon.RecoilPitch = weapon.RecoilYaw = weapon.PunchRoll = Vector2.Zero;
		weapon.PunchResponse = Source1.Weapon.PunchResponses.AddImpulse;
		if ( data.Shake.Scale > 0 ) (weapon.ShakeAmplitude, weapon.ShakeFrequency, weapon.ShakeDuration) = data.Shake;
	}

	static void ConfigureView( ViewModel model, ScriptWeapon data, WeaponViewModel.ClipSets clips )
	{
		if ( model is not WeaponViewModel view ) return;
		view.WeaponClass = data.ClassName;
		view.UseEmptyReload = true;
		view.Parts = new( data.Parts );
		view.ClipSet = clips;
		// The first attachment of these models is for the camera, not for the muzzle. The second muzzle is that of a launcher under the
		// barrel, or of a silencer.
		var hasSilencer = data.Parts.GetValueOrDefault( "mk22_variants" ) > 0
			&& !data.ClassName.StartsWith( "weapon_dual_", StringComparison.OrdinalIgnoreCase );
		view.MuzzleAttachment = clips == WeaponViewModel.ClipSets.Underbarrel || hasSilencer ? "muzzle2" : "muzzle";
		view.ShellAttachment = "eject";
	}

	/// <summary>
	/// Sets how much soldiers' hits hurt. The game's guns kill in two or three hits. Soldiers' hits hurt less, as those of Counter-Strike's
	/// bots do, so that a firefight lasts.
	/// </summary>
	internal override void ApplyWeaponDefaults( BaseCombatWeapon weapon, WeaponSetup setup, string worldModel )
	{
		base.ApplyWeaponDefaults( weapon, setup, worldModel );
		setup.NpcDamageScale = Css.Rules.NpcDamageScale;
	}

	/// <summary>
	/// How soldiers use what they throw or launch: one at a time, and at up to <paramref name="range"/> units.
	/// </summary>
	static BaseCombatWeapon.NpcUsage NpcThrow( BaseCombatWeapon.NpcUsage use, float range ) =>
		use with { MinRange = 0, MaxRange = range, BurstMin = 1, BurstMax = 1 };

	/// <summary>
	/// How soldiers use each type of gun: the distance at which they open fire, in units, and how many rounds they fire in one burst.
	/// </summary>
	static BaseCombatWeapon.NpcUsage NpcUse( string type, bool automatic, BaseCombatWeapon.NpcUsage use ) => type switch
	{
		"machinegun" => use with { MaxRange = 4096, BurstMin = 6, BurstMax = 16 },
		"sniperrifle" or "ptrd" => use with { MaxRange = 8192, BurstMin = 1, BurstMax = 2 },
		"boltactionrifle" => use with { MaxRange = 4096, BurstMin = 1, BurstMax = 2 },
		"shotgun" => use with { MaxRange = 800, BurstMin = 1, BurstMax = 3 },
		"pistol" or "revolver" or "machinepistol" => use with { MaxRange = 1500 },
		"submachinegun" => use with { MaxRange = 2048 },
		_ => automatic ? use with { MaxRange = 4096 } : use with { MaxRange = 4096, BurstMin = 1, BurstMax = 4 }
	};
}
