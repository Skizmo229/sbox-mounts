using System;
using Source1.Mcv;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	internal override ViewModel AddWeaponViewModel( GameObject root ) => root.AddComponent<WeaponViewModel>();

	internal override (string Model, Func<GameObject, Component> Configure)? MapPickup( string className ) => !Gameplay.Weapons ? base.MapPickup( className ) : className switch
	{
		"item_ammobox_us" => ("models/weapons/w_box.mdl", go => SupplyBox.Place( go, false )),
		"item_ammobox_vc" => ("models/weapons/w_vcammobox.mdl", go => SupplyBox.Place( go, false )),
		_ => base.MapPickup( className )
	};

	internal override Func<GameObject, Component> PropUse( Model model ) =>
		Gameplay.Weapons && SupplyBox.HealsAs( model ) is { } heals ? go => SupplyBox.Place( go, heals, SupplyBox.Sources.Prop ) : null;

	internal override string WeaponHoldName( string name, SourceModelWeaponData script ) => HumanWeaponPose.HoldName( script?.PlayerAnimationExtension );

	Model _checkedBody;
	bool _bodyFits;

	/// <summary>Players' other bodies move on the same skeleton as the human, if their arms are the same.</summary>
	internal override bool FitsWeaponHolds( Model body )
	{
		if ( body == _checkedBody ) return _bodyFits;
		_checkedBody = body;
		var human = Model.Load( "models/citizen_human/human.vmdl" );
		return _bodyFits = body is { IsError: false } && new[] { "spine_2", "clavicle_R", "arm_upper_R", "arm_lower_R", "hand_R", "hold_R", "arm_lower_L", "hand_L", "hold_L" }
			.All( name => body.Bones.GetBone( name ) is { } bone && human.Bones.GetBone( name ) is { } own
				&& bone.LocalTransform.Position.Distance( own.LocalTransform.Position ) < 0.1f && bone.LocalTransform.Rotation.Distance( own.LocalTransform.Rotation ) < 1 );
	}

	internal override bool AnchorsWeaponHold( Model body ) => FitsWeaponHolds( body );

	/// <summary>
	/// Weapons that the spawn menu pictures by the game's own icon on a card: the fists' models show nothing to make a picture of, and the
	/// morphine's syrette (w_morph, under 4 units long) is a speck in its tile.
	/// </summary>
	static readonly string[] IconCarded = ["fists", "morphine"];
	static string Picture( string name ) => $"materials/panorama/images/icons/equipment/weapon_{name}.svg";
	static string IconCard( string name ) => $"models/weapons/{name}_icon";
	bool HasIconCard( string name ) => IconCarded.Contains( name ) && GetContentPath( Picture( name ) ) is not null;

	private protected override string MountScriptIcon( MountContext context, string script, VmtNode root )
	{
		var file = System.IO.Path.GetFileNameWithoutExtension( script ).ToLowerInvariant();
		var name = file.StartsWith( "weapon_", StringComparison.Ordinal ) ? file["weapon_".Length..] : null;
		if ( name is null || !HasIconCard( name ) ) return null;
		context.Add( ResourceType.Model, IconCard( name ), new IconCardLoader( Picture( name ) ) { Flags = ResourceFlags.DeveloperOnly } );
		// The weapon bar shows the fists' icon too. The morphine's is there to choose in its options.
		if ( name != "fists" ) return null;
		var path = $"{script}.icon.vtex";
		context.Add( ResourceType.Texture, path, new VectorIconLoader( Picture( name ) ) );
		return $"mount://{Ident}/{path}";
	}

	WeaponFacts _weaponFacts;
	internal WeaponFacts WeaponFacts => _weaponFacts ??= WeaponFacts.Read( this );

	internal override SourceModelWeaponData CreateWeaponData( VmtParameters script, VmtNode root ) => ScriptWeapon.Read( script, root );

	static readonly int[] LoadoutYears = [1918, 1941, 1945, 1953, 1963, 1964, 1965, 1966, 1967, 1968, 1969, 1970];
	Dictionary<string, int> _carriers;

	/// <summary>How many more of the Viet Cong's loadouts than the Americans' carry each weapon.</summary>
	Dictionary<string, int> ReadLoadouts()
	{
		var carriers = new Dictionary<string, int>( StringComparer.OrdinalIgnoreCase );
		foreach ( var path in LoadoutYears.SelectMany( year => (string[])[$"resource/loadouts/vietnam_loadout_{year}.txt", $"resource/loadouts/vietnam_loadout_special_{year}.txt"] ) )
		{
			if ( !TryOpenContentFile( path, out var stream ) ) continue;
			using var reader = new System.IO.StreamReader( stream );
			foreach ( var root in ScriptManifest.Parse( reader.ReadToEnd(), path, message => Log.Trace( message ) ) )
				foreach ( var side in root.GetBlock( "weapons" )?.Children ?? [] )
					Count( side, side.Name.Equals( "VC", StringComparison.OrdinalIgnoreCase ) ? 1 : -1 );
		}
		return carriers;

		void Count( VmtNode node, int side )
		{
			foreach ( var child in node.Children )
				if ( child.IsBlock ) Count( child, side );
				else if ( child.Name.StartsWith( "weapon_", StringComparison.OrdinalIgnoreCase ) ) carriers[child.Name] = carriers.GetValueOrDefault( child.Name ) + side;
		}
	}

	/// <summary>Whether a weapon is more the Viet Cong's than the Americans'. One in no loadout goes by the country it's from.</summary>
	bool IsVietnamese( string weapon, string origin )
	{
		_carriers ??= ReadLoadouts();
		var balance = _carriers.GetValueOrDefault( weapon );
		return balance != 0 ? balance > 0 : origin?.TrimStart( '#' ).ToLowerInvariant() is "soviet_union" or "russian_empire" or "china" or "vietnam" or "north_vietnam"
			or "czechslovakia" or "poland" or "polish_peoples_republic" or "nazi_germany" or "japan";
	}

	private protected override SourceModelWeaponData ReadWeaponScript( VmtNode root, string path, SkillConfig skill )
	{
		if ( base.ReadWeaponScript( root, path, skill ) is not { } data ) return null;

		var script = new VmtParameters( root.Values, path );
		// Viewmodels carry no arms of their own. These are for a player who isn't one of the game's soldiers.
		data.SeparateHandsModel = IsVietnamese( data.ClassName, script.String( "origin" ) ) ? SoldierHands.Vietnamese : SoldierHands.American;
		data.PlayerAnimationExtension = script.String( "anim_prefix" );
		if ( script.Float( "DamageGeneric" ) is > 0 and var damage )
			data.ScriptDamage = data.PlayerDamage = data.NpcDamage = damage;
		// Rounds per minute.
		if ( script.Float( "FireRate" ) is > 0 and var rate ) data.CycleTime = 60 / rate;
		if ( script.Integer( "bullets_per_shot" ) is > 0 and var bullets ) data.Bullets = bullets;
		if ( data is ScriptWeapon { Modes: [var first, ..] } ) data.FullAuto = first is FireModes.Auto or FireModes.Slow or FireModes.Fast;

		var magazine = "clip_size";
		if ( data is ScriptWeapon { ClipSize: < 0, SecondaryClipSize: > 0 } launcher )
		{
			// An underbarrel launcher is the second half of its rifle's model, and keeps to that half's fields.
			magazine = "clip2_size";
			(data.ClipSize, data.SecondaryClipSize) = (data.SecondaryClipSize, -1);
			(data.PrimaryAmmo, data.SecondaryAmmo) = (data.SecondaryAmmo, null);
			if ( launcher.AlternateDelay > 0 ) data.CycleTime = launcher.AlternateDelay;
			if ( data.Sounds.Remove( "double_shot", out var shot ) ) data.Sounds["single_shot"] = shot;
		}

		// "30/90" is the magazine, then the reserve. The shared reader keeps only the magazine.
		if ( script.String( magazine )?.Split( '/' ) is [_, var max] && int.TryParse( max, out var reserve ) && reserve > 0 )
		{
			data.PrimaryReserveMax = reserve;
			data.PrimaryAmmo ??= data.ClassName;
			data.DefaultClip = Math.Max( data.ClipSize, 0 ) + reserve;
		}
		return data;
	}

	static (string Hold, WeaponBucket Bucket)? Family( string type ) => type switch
	{
		"pistol" or "revolver" or "machinepistol" => ("pistol", WeaponBucket.Sidearm),
		"submachinegun" => ("smg", WeaponBucket.Primary),
		"rifle" or "carbine" or "battlerifle" or "boltactionrifle" or "machinegun" => ("rifle", WeaponBucket.Primary),
		"sniperrifle" or "ptrd" => ("rifle", WeaponBucket.ShotgunOrPrecision),
		"shotgun" => ("shotgun", WeaponBucket.ShotgunOrPrecision),
		_ => null
	};

	partial void AddWeapons( IEnumerable<SourceModelWeaponData> scripts, List<EntityDefinition> entities ) => entities.AddRange( ScriptedWeapons( scripts ) );

	IEnumerable<EntityDefinition> ScriptedWeapons( IEnumerable<SourceModelWeaponData> scripts )
	{
		yield return Css.Prefabs.Effects.Explosion( Ident, "explosion", "BaseExplosionEffect.Sound", 350 );
		yield return SupplyBox.Item( Ident, "ammobox_us", "Ammunition Box (US)", "models/weapons/w_box.mdl", heals: false );
		yield return SupplyBox.Item( Ident, "ammobox_vc", "Ammunition Box (Viet Cong)", "models/weapons/w_vcammobox.mdl", heals: false );
		yield return SupplyBox.Item( Ident, "medicbox_us", "Medical Kit (US)", "models/weapons/w_medicbox.mdl", heals: true );
		yield return SupplyBox.Item( Ident, "medicbox_vc", "Medical Kit (Viet Cong)", "models/weapons/w_vcmedicbox.mdl", heals: true );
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
			// The spawn menu tells apart those that the game gives one name. In a player's hands they have that name alone.
			var variant = titles.Values.Count( other => other == title ) > 1 ? Variant( name, titles ) : null;
			foreach ( var part in Weapon( data, name, title, GrenadeOf( name, classes ) ) ?? [] )
				yield return variant is not null && part.Kind == EntityKind.Weapon ? part with { Title = $"{title} ({variant})" } : part;
		}
	}

	/// <summary>How a weapon is unlike the others with its name. Null for the plain one.</summary>
	static string Variant( string name, IReadOnlyDictionary<string, string> titles ) => name switch
	{
		"c96_stock" => "Stock",
		"type64p" => "Pistol",
		"type69_rpg" => "Type 69",
		"minigun_zombie" => "Zombies Minigun",
		_ when name.EndsWith( "_zombie", StringComparison.Ordinal ) => "Zombies",
		_ when name.EndsWith( "_us", StringComparison.Ordinal ) => "US",
		_ when name.EndsWith( "_vc", StringComparison.Ordinal ) => "Viet Cong",
		// The rifle it goes on. One of them has its rifle's name.
		_ when name.EndsWith( "_riflegrenade", StringComparison.Ordinal ) => titles.GetValueOrDefault( name[..name.LastIndexOf( '_' )] ) is { } rifle && rifle != titles[name] ? rifle : "Rifle Grenade",
		_ => null
	};

	internal static bool IsGun( ScriptWeapon data ) => data is { ClipSize: > 0, PlayerDamage: > 0, CycleTime: > 0 } && Family( data.WeaponType?.ToLowerInvariant() ) is not null;

	/// <summary>The weapon that's only the grenade a rifle can also fire: the launcher under its barrel, or its rifle grenade.</summary>
	static string GrenadeOf( string name, ISet<string> classes )
	{
		var grenade = name switch { "m16a1_m203" => "m203", "m16_xm148" => "xm148", "akm_gp25" => "gp25", _ => name + "_riflegrenade" };
		return classes.Contains( "weapon_" + grenade ) ? grenade : null;
	}

	static bool IsUnderbarrel( string grenade ) => grenade is "m203" or "xm148" or "gp25";

	/// <summary>The model, trail and explosion of what a launcher under a barrel or a rifle grenade fires.</summary>
	static (string Model, string Trail, string Family, string Sound) GrenadeRound( string grenade ) => IsUnderbarrel( grenade )
		? (Rounds + (grenade == "gp25" ? "gren_vog25.mdl" : "gren.mdl"), "vietnam_weaponeffect_ubgrenade", "underbarrelgrenade", null)
		: (Rounds + RifleGrenade( grenade ), "vietnam_weaponeffect_riflegrenade", "handgrenade", "BaseGrenade.Explode");

	/// <summary>What the skins of a weapon's model are called, for those a player can change between. The game has no such choice, so these are ours.</summary>
	static string[] SkinNamesOf( string name ) => name switch
	{
		"css" => ["Black", "White"],
		"m18" or "m18r" => ["Red", "Green", "Yellow", "Violet", "Grey"],
		"swm49" or "dual_swm49" => ["Wood", "Ivory"],
		"m79" => ["Standard", "Tiger stripe"],
		_ => null
	};

	IEnumerable<EntityDefinition> Weapon( ScriptWeapon data, string name, string title, string grenade )
	{
		data.SkinNames ??= SkinNamesOf( name );
		IEnumerable<EntityDefinition> Set<T>( WeaponBucket bucket, string hold, Action<T> configure, WeaponViewModel.ClipSets clips = default ) where T : Weapon, new() =>
			EntityPrefab.WeaponSet<T>( Ident, bucket, name, title, data.WorldModel, data.ViewModel, weapon =>
			{
				weapon.DisplayName = title;
				weapon.HoldType = hold;
				weapon.AddComponent<WeaponWeight>().Real = data.Mass;
				weapon.AddComponent<WeaponOptions>();
				configure( weapon );
			}, view => ConfigureView( view, data, clips ) );

		IEnumerable<EntityDefinition> Launcher( WeaponBucket bucket, string hold, string model, string trail, string family = null, string sound = null,
			Launcher.RoundTypes round = default, WeaponViewModel.ClipSets clips = default ) => Set<Launcher>( bucket, hold, weapon =>
			{
				ConfigureGun( weapon, data );
				weapon.PrimaryAutomatic = false;
				(weapon.Round, weapon.RoundModel, weapon.RoundTrail, weapon.BlastFamily, weapon.BlastSound) = (round, model, trail, family, sound);
				weapon.Npc = NpcThrow( weapon.Npc, 4096 );
			}, clips );

		IEnumerable<EntityDefinition> Thrown( GrenadeWeapon.Payloads payload ) => Set<GrenadeWeapon>( WeaponBucket.Explosive, "grenade", weapon =>
		{
			weapon.Payload = payload;
			// The M18's smokes are spread over two scripts, grey in one and the colours in the other.
			weapon.SmokeScripts = name is "m18" or "m18r" ? ["weapon_m18r", "weapon_m18"] : null;
			weapon.ProjectileModel = data.WorldModel;
			weapon.ProjectileDamage = data.ExplosionDamage;
			weapon.ExplosionRadius = data.ExplosionRadius;
			weapon.Npc = NpcThrow( weapon.Npc, 2048 );
		} );

		var type = data.WeaponType?.ToLowerInvariant();
		// Its script names a flare gun's flash, which its shot never asks for.
		if ( type == "crossbow" ) data.Flash = data.AimedFlash = data.WorldMuzzleParticle = null;
		if ( IsGun( data ) && Family( type ) is { } family )
			return Set<Firearm>( family.Bucket, name.StartsWith( "dual_", StringComparison.Ordinal ) ? WeaponHolds.DualPistols : family.Hold, weapon =>
			{
				ConfigureGun( weapon, data );
				weapon.Npc = NpcUse( type, weapon.PrimaryAutomatic, weapon.Npc );
				if ( grenade is null ) return;
				// The game carries the launcher under a barrel as an item of its own. A rifle grenade is put on the rifle.
				if ( IsUnderbarrel( grenade ) )
				{
					weapon.LauncherWeapon = grenade;
					return;
				}
				weapon.GrenadeScript = "weapon_" + grenade;
				weapon.GrenadeClips = WeaponViewModel.ClipSets.RifleGrenade;
				(weapon.RoundModel, weapon.RoundTrail, weapon.BlastFamily, weapon.BlastSound) = GrenadeRound( grenade );
			} );

		return type switch
		{
			"rocketlauncher" => name switch
			{
				"kolos" => Launcher( WeaponBucket.Explosive, "rpg", Rounds + "kolos_rocket.mdl", "kolos_missile_trail", "kolosmissile", "KolosMissileExplosionEffect.Sound" ),
				"xm202" => Launcher( WeaponBucket.Explosive, "rpg", Rounds + "m202_rocket.mdl", "rpg_missile_trail", "xm202rocket", "XM202MissileExplosionEffect.Sound" ),
				_ => Launcher( WeaponBucket.Explosive, "rpg", Rounds + name switch
				{
					"bazooka" => "bazooka_rocket.mdl",
					"panzerschreck" => "panzerschreck_rocket.mdl",
					"m72" => "m72_rocket.mdl",
					"rpg2" => "rpg2_rocket.mdl",
					_ => "rpg7_rocket.mdl"
				}, "rpg_missile_trail", "rpgrocket" )
			},
			"grenadelauncher" => data.PrimaryAmmo is null ? null : GrenadeWeaponOnly( "shotgun", IsUnderbarrel( name ) ? WeaponViewModel.ClipSets.Underbarrel : default ),
			"riflegrenade" => GrenadeWeaponOnly( "rifle", WeaponViewModel.ClipSets.RifleGrenade ),
			"crossbow" => Launcher( WeaponBucket.ShotgunOrPrecision, "rifle", "models/weapons/crossbow_bolt.mdl", "weapon_crossbow_bolt_trail", round: Mcv.Launcher.RoundTypes.Bolt ),
			"flaregun" => Launcher( WeaponBucket.Equipment, "pistol", Rounds + "flare.mdl", name == "m8" ? "env_flare_us_trail" : "env_flare_trail", round: Mcv.Launcher.RoundTypes.Flare ),
			"grenade" => Thrown( GrenadeWeapon.Payloads.Frag ),
			"smokegrenade" => Thrown( name == "m6a1" ? GrenadeWeapon.Payloads.Gas : GrenadeWeapon.Payloads.Smoke ),
			"incendiary" => Thrown( GrenadeWeapon.Payloads.Molotov ),
			"c4" => Thrown( GrenadeWeapon.Payloads.Charge ),
			"mine" => Set<MineLayer>( WeaponBucket.Explosive, "slam", _ => { } ),
			"melee" => Set<Melee>( WeaponBucket.Melee, "melee", weapon =>
			{
				ConfigureKick( weapon, data );
				// Measured between their feet, so it has the width of a body on top. Any farther, and soldiers stand and swing at the air.
				weapon.Npc = weapon.Npc with { MinRange = 0, MaxRange = data.MeleeRange + 26, BurstMin = 1, BurstMax = 2, RestMin = 0.5f, RestMax = 1.2f };
			} ),
			"fists" => Carded( Set<Melee>( WeaponBucket.Melee, WeaponHolds.Fists, weapon => ConfigureKick( weapon, data ) ) ),
			"flamethrower" or "chainsaw" => Set<Sprayer>( WeaponBucket.Explosive, "shotgun", weapon =>
			{
				ConfigureGun( weapon, data );
				weapon.PrimaryAutomatic = true;
				weapon.Cuts = type == "chainsaw";
				weapon.Npc = weapon.Npc with { MaxRange = weapon.Cuts ? 72 : 440, BurstMin = 10, BurstMax = 25 };
			} ),
			"equipment" => Equipment(),
			_ => null
		};

		IEnumerable<EntityDefinition> Carded( IEnumerable<EntityDefinition> parts ) =>
			parts.Select( part => part.Kind == EntityKind.Weapon && HasIconCard( name ) ? part with { PreviewModel = IconCard( name ) } : part );

		// China Lake and the M79s are launchers of their own, and fire what goes under a barrel.
		IEnumerable<EntityDefinition> GrenadeWeaponOnly( string hold, WeaponViewModel.ClipSets clips )
		{
			var (model, trail, family, sound) = GrenadeRound( type == "riflegrenade" || IsUnderbarrel( name ) ? name : "m203" );
			return Launcher( WeaponBucket.Explosive, hold, model, trail, family, sound, clips: clips );
		}

		IEnumerable<EntityDefinition> Equipment() => name switch
		{
			_ when name.StartsWith( "binoculars", StringComparison.Ordinal ) => Set<Binoculars>( WeaponBucket.Equipment, "slam", weapon =>
			{
				ConfigureGun( weapon, data );
				weapon.PrimaryAutomatic = false;
				weapon.ChangesStrike = name is "binoculars_us" or "binoculars_vc";
				weapon.Support = name switch
				{
					// The Americans' hint says to call an air strike, the Viet Cong's an artillery strike.
					"binoculars_us" => Strike.Kinds.Napalm,
					"binoculars_vc" => Strike.Kinds.Artillery,
					"binoculars_artillery" => Strike.Kinds.Artillery,
					"binoculars_barrage" => Strike.Kinds.Barrage,
					"binoculars_napalm" => Strike.Kinds.Napalm,
					"binoculars_phosphorus" => Strike.Kinds.Phosphorus,
					_ => Strike.Kinds.None
				};
				weapon.UsesAmmo = weapon.Support != Strike.Kinds.None && !weapon.ChangesStrike;
			} ),
			_ when name.StartsWith( "gasmask", StringComparison.Ordinal ) => Set<GasMask>( WeaponBucket.Equipment, "slam", weapon =>
			{
				weapon.UsesAmmo = weapon.PrimaryAutomatic = false;
				// Its picture is the mask up close from the front. The model stands where a soldier's head would.
				new GameObject( weapon.GameObject, true, "icon" ) { LocalPosition = new( 50, 0, 66 ), LocalRotation = Rotation.FromYaw( 180 ) }
					.AddComponent<ThumbnailCamera>().FieldOfView = 15;
			} ),
			"ammobox_us" or "ammobox_vc" => Set<Supplies>( WeaponBucket.Equipment, "slam", weapon => weapon.Drops = true ),
			"medicbox_us" or "medicbox_vc" => Set<Supplies>( WeaponBucket.Equipment, "slam", weapon => weapon.Drops = weapon.Heals = true ),
			"morphine" => Carded( Set<Supplies>( WeaponBucket.Equipment, "slam", weapon => weapon.Heals = true ) ),
			_ => null
		};
	}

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
		// The view slides with each shot (Firearm.KickView). Only rifle grenades and blades jolt it as well.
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
		// The first attachment of these models is the camera's. The second muzzle is a launcher's under the barrel, or a silencer's.
		view.MuzzleAttachment = clips == WeaponViewModel.ClipSets.Underbarrel || data.Parts.GetValueOrDefault( "mk22_variants" ) > 0
			&& !data.ClassName.StartsWith( "weapon_dual_", StringComparison.OrdinalIgnoreCase ) ? "muzzle2" : "muzzle";
		view.ShellAttachment = "eject";
	}

	/// <summary>The game's guns kill in two or three hits. As with Counter-Strike's bots, soldiers hit for less, so a firefight lasts.</summary>
	internal override void ApplyWeaponDefaults( BaseCombatWeapon weapon, WeaponSetup setup, string worldModel )
	{
		base.ApplyWeaponDefaults( weapon, setup, worldModel );
		setup.NpcDamageScale = Css.Rules.NpcDamageScale;
	}

	/// <summary>What soldiers throw or launch goes one at a time, and nothing that explodes is used close by.</summary>
	static BaseCombatWeapon.NpcUsage NpcThrow( BaseCombatWeapon.NpcUsage use, float range ) => use with { MinRange = 0, MaxRange = range, BurstMin = 1, BurstMax = 1 };

	/// <summary>How far off soldiers open fire with each kind of gun, and how many rounds they let go at once.</summary>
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
