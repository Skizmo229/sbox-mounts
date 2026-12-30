using System;

namespace Source1.Mcv;

/// <summary>
/// The weapons part of the mount: a prefab for each of the game's weapon scripts, and their place in the spawn menu. A weapon's name, here
/// and in the files beside this one, is that of its script without "weapon_".
/// </summary>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>In the order of the spawn menu's page.</summary>
	static readonly string[] WeaponHeadings =
	[
		"Rifles", "Carbines", "Battle Rifles", "Bolt-Action Rifles", "Sniper Rifles", "Submachine Guns", "Machine Guns", "Shotguns",
		"Pistols", "Revolvers", "Machine Pistols", "Pairs of Guns", "Launchers", "Rifle Grenades", "Flamethrowers and Chainsaws",
		"Grenades", "Charges and Mines", "Melee", "Equipment"
	];

	ILookup<string, EntityDefinition> _weaponsByHeading;

	partial void AddWeapons( IEnumerable<SourceModelWeaponData> scripts, List<EntityDefinition> entities )
	{
		var weapons = CreateWeapons( scripts ).ToArray();
		entities.AddRange( weapons );
		var headings = scripts.OfType<WeaponScriptData>().Select( data => (Name: data.ClassName["weapon_".Length..], Data: data) )
			.ToDictionary( weapon => weapon.Name, weapon => weapon.Data.AddOn?.Heading
				?? WeaponHeadingOf( weapon.Name, weapon.Data.WeaponType?.ToLowerInvariant() ) );
		_weaponsByHeading = weapons.Where( entity => entity.Kind == EntityKind.Weapon )
			.ToLookup( entity => headings.GetValueOrDefault( entity.Name ) ?? WeaponHeadingOf( entity.Name, null ) );
	}

	partial void AddWeaponPages( List<SpawnPage> pages )
	{
		if ( _weaponsByHeading is null ) return;
		pages.Add( new( "weapons", "Weapons", "All of the game's weapons, by type", "target", CreateSections( WeaponHeadings ) ) );
		var addOnHeadings = _weaponsByHeading.Select( weapons => weapons.Key ).Except( WeaponHeadings ).Order( StringComparer.OrdinalIgnoreCase );
		pages.Add( new( "addon_weapons", "Add-On Weapons", "Weapons that add-ons bring", "extension", CreateSections( addOnHeadings ) ) );

		SpawnSection[] CreateSections( IEnumerable<string> headings ) =>
			[.. headings.Select( heading => CreateSection( heading, _weaponsByHeading[heading].OrderBy( entity => entity.Title ) ) )];
	}

	static string WeaponHeadingOf( string name, string type )
	{
		if ( IsPairOfGuns( name ) ) return "Pairs of Guns";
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

	/// <summary>The explosion that they share, the boxes of supplies to place, and all weapons.</summary>
	IEnumerable<EntityDefinition> CreateWeapons( IEnumerable<SourceModelWeaponData> scripts )
	{
		yield return Css.Prefabs.Effects.Explosion( Ident, "explosion", "BaseExplosionEffect.Sound", 350 );
		foreach ( var box in CreateSupplyBoxes() ) yield return box with { Title = $"Supplies: {box.Title}" };
		var classes = scripts.Select( data => data.ClassName ).ToHashSet( StringComparer.OrdinalIgnoreCase );
		var titles = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase );
		foreach ( var data in scripts.OfType<WeaponScriptData>() )
		{
			var name = data.ClassName["weapon_".Length..];
			titles[name] = WeaponFacts?.GetName( data ) ?? name.Replace( '_', ' ' ).ToUpperInvariant();
			if ( data.AddOn?.RoundModel is { } round ) _addOnRounds[name] = round;
		}
		foreach ( var data in scripts.OfType<WeaponScriptData>() )
		{
			var name = data.ClassName["weapon_".Length..];
			var title = titles[name];
			// Several weapons can share a name in the game. The spawn menu adds what tells them apart. In a player's hands they only have
			// the name.
			var variant = titles.Values.Count( other => other == title ) > 1 ? WeaponVariantName( name, titles ) : null;
			var parts = MakeWeapon( new( data, name, title, FindGrenadeWeapon( name, classes ) ) );
			foreach ( var part in parts ?? [] )
				yield return variant is not null && part.Kind == EntityKind.Weapon ? part with { Title = $"{title} ({variant})" } : part;
		}
	}

	/// <summary>What the prefab of a weapon is made from.</summary>
	/// <param name="Title">The name that players see.</param>
	/// <param name="Grenade">See <see cref="FindGrenadeWeapon"/>.</param>
	sealed record Blueprint( WeaponScriptData Data, string Name, string Title, string Grenade )
	{
		/// <summary>The weapon type in the script, in lower case.</summary>
		internal string Type => Data.WeaponType?.ToLowerInvariant();
		internal bool IsPair => IsPairOfGuns( Name );
		/// <summary>The name by which the rules for single weapons know this one.</summary>
		internal string RulesName => Data.RulesName["weapon_".Length..];
	}

	static bool IsPairOfGuns( string name ) => name.StartsWith( "dual_", StringComparison.Ordinal );

	/// <summary>The prefabs of a weapon and its viewmodel. Null for a type that this mount doesn't support.</summary>
	IEnumerable<EntityDefinition> MakeWeapon( Blueprint blueprint )
	{
		var data = blueprint.Data;
		var type = blueprint.Type;
		data.SkinNames ??= SkinNamesOf( blueprint.Name );
		if ( IsGun( data ) && FindGunClass( type ) is { } gunClass ) return MakeGun( blueprint, gunClass );
		return type switch
		{
			"rocketlauncher" => MakeRocketLauncher( blueprint ),
			"grenadelauncher" => data.PrimaryAmmo is null ? null : MakeGrenadeLauncher( blueprint ),
			"riflegrenade" => MakeGrenadeLauncher( blueprint ),
			"crossbow" => MakeCrossbow( blueprint ),
			"flaregun" => MakeFlareGun( blueprint ),
			"grenade" => MakeGrenade( blueprint, GrenadeWeapon.Payloads.Frag ),
			"smokegrenade" when blueprint.Name == "m6a1" => MakeGrenade( blueprint, GrenadeWeapon.Payloads.Gas ),
			"smokegrenade" => MakeGrenade( blueprint, GrenadeWeapon.Payloads.Smoke ),
			"incendiary" => MakeGrenade( blueprint, GrenadeWeapon.Payloads.Molotov ),
			"c4" => MakeGrenade( blueprint, GrenadeWeapon.Payloads.Charge ),
			"mine" => MakeSet<MineLayer>( blueprint, WeaponBucket.Explosive, "slam", _ => { } ),
			"melee" => MakeMelee( blueprint ),
			"fists" => WithIconCard( blueprint,
				MakeSet<Melee>( blueprint, WeaponBucket.Melee, WeaponHolds.Fists, weapon => ConfigureViewKick( weapon, data ) ) ),
			"flamethrower" or "chainsaw" => MakeFuelWeapon( blueprint ),
			"equipment" => MakeEquipment( blueprint ),
			_ => null
		};
	}

	/// <summary>What tells a weapon apart from others with the same name. Null for the plain one.</summary>
	static string WeaponVariantName( string name, IReadOnlyDictionary<string, string> titles ) => name switch
	{
		"c96_stock" => "Stock",
		"type64p" => "Pistol",
		"type69_rpg" => "Type 69",
		"minigun_zombie" => "Zombies Minigun",
		_ when name.EndsWith( "_zombie", StringComparison.Ordinal ) => "Zombies",
		_ when name.EndsWith( "_us", StringComparison.Ordinal ) => "US",
		_ when name.EndsWith( "_vc", StringComparison.Ordinal ) => "Viet Cong",
		// The rifle that the grenade is for. One grenade has the same name as its rifle, so that would say nothing.
		_ when name.EndsWith( "_riflegrenade", StringComparison.Ordinal ) =>
			titles.GetValueOrDefault( name[..name.LastIndexOf( '_' )] ) is { } rifle && rifle != titles[name] ? rifle : "Rifle Grenade",
		_ => null
	};

	/// <summary>Names for the skins that a player can choose. They are this mount's own, as the game has no such choice.</summary>
	static string[] SkinNamesOf( string name ) => name switch
	{
		"css" => ["Black", "White"],
		"m18" or "m18r" => ["Red", "Green", "Yellow", "Violet", "Grey"],
		"swm49" or "dual_swm49" => ["Wood", "Ivory"],
		"m79" => ["Standard", "Tiger stripe"],
		_ => null
	};

	IEnumerable<EntityDefinition> CreateSupplyBoxes() =>
	[
		SupplyBox.CreateDefinition( Ident, "ammobox_us", "Ammunition Box (US)", "models/weapons/w_box.mdl", heals: false ),
		SupplyBox.CreateDefinition( Ident, "ammobox_vc", "Ammunition Box (Viet Cong)", "models/weapons/w_vcammobox.mdl", heals: false ),
		SupplyBox.CreateDefinition( Ident, "medicbox_us", "Medical Kit (US)", "models/weapons/w_medicbox.mdl", heals: true ),
		SupplyBox.CreateDefinition( Ident, "medicbox_vc", "Medical Kit (Viet Cong)", "models/weapons/w_vcmedicbox.mdl", heals: true )
	];

	/// <summary>Makes a <see cref="SupplyBox"/> of a map's ammunition item.</summary>
	internal override (string Model, Func<GameObject, Component> Configure)? MapPickup( string className )
	{
		if ( !Gameplay.Weapons ) return base.MapPickup( className );
		return className switch
		{
			"item_ammobox_us" => ("models/weapons/w_box.mdl", go => SupplyBox.AddTo( go, false )),
			"item_ammobox_vc" => ("models/weapons/w_vcammobox.mdl", go => SupplyBox.AddTo( go, false )),
			_ => base.MapPickup( className )
		};
	}

	/// <summary>Makes a <see cref="SupplyBox"/> of scenery with the model of a box.</summary>
	internal override Func<GameObject, Component> GetPropInteraction( Model model )
	{
		if ( !Gameplay.Weapons || SupplyBox.IdentifyModel( model ) is not { } heals ) return null;
		return go => SupplyBox.AddTo( go, heals, SupplyBox.Sources.Prop );
	}
}
