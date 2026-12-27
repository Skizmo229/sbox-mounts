using System;

namespace Source1.Mcv;

/// <summary>
/// Readable names for the bodygroups of the game's soldiers, hats and hair, for the Sandbox's bodygroup editor and the uniform menu. The
/// words are the game's own where it has them (resource/vietnam_english.txt, the loadout files, comments in its model sources).
/// </summary>
internal static class SoldierBodyGroups
{
	/// <param name="Choices">In their order in the model, or null to keep the model's own.</param>
	readonly record struct Labels( string Title, string[] Choices = null );

	const string UsVest = "M69 flak vest";
	const string VcVest = "ChiCom body armor";

	/// <summary>Names each kit twice, without and with a vest, which is the order of the choices in the models.</summary>
	static string[] WithVestVariants( string vest, params string[] kits ) => [.. kits.SelectMany( kit => new[] { kit, $"{kit}, {vest}" } )];

	// The equipment of each class, as resource/vietnam_loadout.txt gives it out.

	static readonly string[] UsEquipment = WithVestVariants( UsVest,
		"Assault", "Assault, chest rig", "Assault, grenade launcher pouches",
		"Medic", "Gunner", "Sniper", "Radioman",
		"Engineer, mines", "Engineer, M72 LAW", "Engineer, M9A1 flamethrower tank", "Engineer, M79 grenades" );
	static readonly string[] VcEquipment = WithVestVariants( VcVest,
		"Assault, chest rig", "Assault",
		"Medic, chest rig", "Medic, side bag",
		"Gunner, ammunition belt", "Gunner, grenades",
		"Sniper", "Radioman",
		"Engineer, mines", "Engineer, RPG-7", "Engineer, flamethrower tank", "Engineer, PTRD bag" );

	static readonly string[] Handwear =
	[
		"None", "Bandage (white)", "Bandage (khaki)",
		"M1949 gloves", "M1949 gloves, cut off", "M1950 gloves", "M1950 gloves, cut off"
	];

	// Hairstyles, in the order of the models. The game's loadout file numbers them from one.

	static readonly string[] AmericanHair =
	[
		"Full beard and hair", "Chin strap and hair", "Mutton chops and hair", "Sideburns and hair",
		"Circle beard and hair", "Goatee and hair", "Mustache and hair", "Hair",
		"Full beard", "Mutton chops", "Chin strap", "Sideburns", "Circle beard", "Goatee", "Mustache"
	];
	static readonly string[] VietnameseHair =
	[
		"Full beard and hair", "Mustache and hair", "Goatee and hair", "Hair",
		"Full beard", "Mustache", "Goatee"
	];

	// Small things on hats.

	static readonly string[] HelmetExtras = ["None", "Cigarette", "Card", "Bullets", "Goggles", "Repellent"];
	static readonly string[] CapBadges = ["None", "PAVN badge", "NLF badge", "ChiCom badge"];

	/// <summary>The labels that are the same in every model, by the bodygroup's name in the game's files.</summary>
	static readonly Dictionary<string, Labels> SharedLabels = new( StringComparer.OrdinalIgnoreCase )
	{
		["cloth_top"] = new( "Jacket", ["Long sleeves", "Short sleeves"] ),
		["cloth_bottom"] = new( "Pants", ["Long", "Short"] ),
		["gloves"] = new( "Handwear", Handwear ),
		["scarf"] = new( "Scarf", ["None", "Scarf"] ),
		["hair"] = new( "Hair", ["Black braids", "Grey braids"] ),
		["haircut"] = new( "Hair and beard" ),
		["accessory"] = new( "Accessory" )
	};

	/// <summary>The labels that depend on the model, by its file name.</summary>
	static Labels? FindModelLabels( string model, string part ) => (model, part.ToLowerInvariant()) switch
	{
		(_, "equipment") when model.StartsWith( "soldier_us_", StringComparison.OrdinalIgnoreCase ) => new( "Equipment", UsEquipment ),
		(_, "equipment") when model.StartsWith( "soldier_vc_", StringComparison.OrdinalIgnoreCase ) => new( "Equipment", VcEquipment ),
		("us_engineer", "backpack") => new( "Backpack", ["Backpack", "M79 grenades", "Flamethrower tank", "Backpack with M72 LAW"] ),
		("vc_engineer", "backpack") => new( "Backpack", ["Backpack", "RPG-7 rockets", "Flamethrower tank", "PTRD bag"] ),
		("hair_head_01" or "hair_head_02", "haircut") => new( "Hair and beard", AmericanHair ),
		(_, "haircut") when model.StartsWith( "hair_vietnam_", StringComparison.OrdinalIgnoreCase ) =>
			new( "Hair and beard", VietnameseHair ),
		("hat_helmetuscovered" or "hat_helmetus_net", "accessory") => new( "Accessory", HelmetExtras ),
		("hat_commie" or "hat_vc" or "hat_vc2" or "hat_nva1" or "hat_nva5", "accessory") => new( "Badge", CapBadges ),
		("hat_coolie2", "accessory") => new( "Badge", ["None", "ChiCom badge"] ),
		("hat_berret", "accessory") => new( "Badge", ["None", "Badge 1", "Badge 2", "Badge 3"] ),
		("hat_berret", "side") => new( "Pulled to", ["Left", "Right"] ),
		_ => null
	};

	/// <summary>Null for a model outside of models/player.</summary>
	static Labels? FindLabels( string modelPath, string part )
	{
		if ( modelPath is null || part is null ) return null;
		// A built model is named like mount://mcv/models/player/x.mdl.vmdl.
		modelPath = modelPath.Replace( '\\', '/' );
		if ( modelPath.EndsWith( ".vmdl", StringComparison.OrdinalIgnoreCase ) ) modelPath = modelPath[..^".vmdl".Length];
		if ( modelPath.IndexOf( "models/player/", StringComparison.OrdinalIgnoreCase ) is > 0 and var start )
			modelPath = modelPath[start..];
		if ( !modelPath.StartsWith( "models/player/", StringComparison.OrdinalIgnoreCase ) ) return null;
		var model = System.IO.Path.GetFileNameWithoutExtension( modelPath );
		return FindModelLabels( model, part ) ?? (SharedLabels.TryGetValue( part, out var labels ) ? labels : null);
	}

	/// <summary>A readable name, or null to keep the model's own.</summary>
	internal static string GetTitle( string modelPath, string part ) => FindLabels( modelPath, part )?.Title;

	/// <summary>Null to keep the model's own name. A model with more choices than there are names keeps all of its own.</summary>
	internal static string GetChoiceTitle( string modelPath, string part, int choice, int count ) =>
		FindLabels( modelPath, part )?.Choices is { } names && names.Length >= count && (uint)choice < (uint)names.Length
			? names[choice] : null;

	/// <summary>The vest that a soldier's equipment can have, or null if the model's equipment isn't known.</summary>
	internal static string GetVestName( string modelPath )
	{
		var kits = FindLabels( modelPath, "equipment" )?.Choices;
		return kits == UsEquipment ? UsVest : kits == VcEquipment ? VcVest : null;
	}

	/// <summary>Finds a bodygroup by its name in the game's files, whether or not the model has readable names.</summary>
	internal static Model.BodyPart FindBodyGroup( Model model, string part ) => part is null ? null
		: model?.Parts.Get( part ) ?? (GetTitle( model.Name, part ) is { } title ? model.Parts.Get( title ) : null);
}
