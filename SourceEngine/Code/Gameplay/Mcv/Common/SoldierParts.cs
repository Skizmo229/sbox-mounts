using System;

namespace Source1.Mcv;

/// <summary>
/// Readable names for the bodygroups of the game's soldiers, hats and hair, which the Sandbox's bodygroup editor shows. The words are
/// the game's own where it has them (resource/vietnam_english.txt, the loadout files, the comments in its model sources).
/// Only the names change. Every choice still picks the part that it picks in the game.
/// </summary>
internal static class SoldierParts
{
	/// <summary>The readable names of a bodygroup.</summary>
	/// <param name="Title">The name of the bodygroup.</param>
	/// <param name="Choices">The names of its choices, in their order in the model, or null to keep the model's own.</param>
	readonly record struct Labels( string Title, string[] Choices = null );

	/// <summary>Names each kit twice, first by itself and then with a vest, which is the order of the choices in the models.</summary>
	static string[] Vests( string vest, params string[] kits ) => [.. kits.SelectMany( kit => new[] { kit, $"{kit}, {vest}" } )];

	const string UsVest = "M69 flak vest", VcVest = "ChiCom body armor";

	// The equipment of each class, as resource/vietnam_loadout.txt gives it out.

	static readonly string[] UsEquipment = Vests( UsVest,
		"Assault", "Assault, chest rig", "Assault, grenade launcher pouches",
		"Medic", "Gunner", "Sniper", "Radioman",
		"Engineer, mines", "Engineer, M72 LAW", "Engineer, M9A1 flamethrower tank", "Engineer, M79 grenades" );
	static readonly string[] VcEquipment = Vests( VcVest,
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

	// Haircuts, in the order of the models. The game's loadout file numbers them from one.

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

	// Small things on hats

	static readonly string[] HelmetExtras = ["None", "Cigarette", "Card", "Bullets", "Goggles", "Repellent"];
	static readonly string[] CapBadges = ["None", "PAVN badge", "NLF badge", "ChiCom badge"];

	/// <summary>The labels that are the same in every model, by the bodygroup's own name.</summary>
	static readonly Dictionary<string, Labels> Common = new( StringComparer.OrdinalIgnoreCase )
	{
		["cloth_top"] = new( "Jacket", ["Long sleeves", "Short sleeves"] ),
		["cloth_bottom"] = new( "Pants", ["Long", "Short"] ),
		["gloves"] = new( "Handwear", Handwear ),
		["scarf"] = new( "Scarf", ["None", "Scarf"] ),
		["hair"] = new( "Hair", ["Black braids", "Grey braids"] ),
		["haircut"] = new( "Hair and beard" ),
		["accessory"] = new( "Accessory" )
	};

	/// <summary>The labels that depend on the model, by the model's file name and the bodygroup's own name.</summary>
	static Labels? Own( string model, string part ) => (model, part.ToLowerInvariant()) switch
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

	/// <summary>The labels of a bodygroup of a model, or null for any model outside models/player.</summary>
	static Labels? Of( string modelPath, string part )
	{
		if ( modelPath is null || part is null ) return null;
		// A built model is named like mount://mcv/models/player/x.mdl.vmdl.
		modelPath = modelPath.Replace( '\\', '/' );
		if ( modelPath.EndsWith( ".vmdl", StringComparison.OrdinalIgnoreCase ) ) modelPath = modelPath[..^".vmdl".Length];
		if ( modelPath.IndexOf( "models/player/", StringComparison.OrdinalIgnoreCase ) is > 0 and var start )
			modelPath = modelPath[start..];
		if ( !modelPath.StartsWith( "models/player/", StringComparison.OrdinalIgnoreCase ) ) return null;
		var model = System.IO.Path.GetFileNameWithoutExtension( modelPath );
		return Own( model, part ) ?? (Common.TryGetValue( part, out var labels ) ? labels : null);
	}

	/// <summary>The readable name of a bodygroup, or null to keep the model's own.</summary>
	internal static string Title( string modelPath, string part ) => Of( modelPath, part )?.Title;

	/// <summary>
	/// The readable name of a choice of a bodygroup, or null to keep the model's own. A model with more choices than there are names keeps
	/// all of its own.
	/// </summary>
	internal static string Choice( string modelPath, string part, int choice, int count ) =>
		Of( modelPath, part )?.Choices is { } names && names.Length >= count && (uint)choice < (uint)names.Length ? names[choice] : null;

	/// <summary>
	/// The name of the vest that a soldier's equipment can have, or null for a model whose equipment isn't known. The choices of equipment
	/// go in pairs: each kit without the vest, and then with it.
	/// </summary>
	internal static string VestOf( string modelPath )
	{
		var kits = Of( modelPath, "equipment" )?.Choices;
		return kits == UsEquipment ? UsVest : kits == VcEquipment ? VcVest : null;
	}

	/// <summary>
	/// Finds a bodygroup of a soldier's model by its name in the game's files, whether the model was imported with readable names or not.
	/// </summary>
	internal static Model.BodyPart Find( Model model, string part ) => part is null ? null
		: model?.Parts.Get( part ) ?? (Title( model.Name, part ) is { } title ? model.Parts.Get( title ) : null);

	/// <summary>
	/// Puts one of a model's skins on, by the game's number for it, or the first skin if the model doesn't have that one.
	/// </summary>
	internal static void SetSkin( SkinnedModelRenderer renderer, int skin )
	{
		var groups = Enumerable.Range( 0, renderer.Model.MaterialGroupCount ).Select( renderer.Model.GetMaterialGroupName ).ToArray();
		renderer.MaterialGroup = groups.Contains( $"Skin {skin}" ) ? $"Skin {skin}" : groups.FirstOrDefault();
	}
}
