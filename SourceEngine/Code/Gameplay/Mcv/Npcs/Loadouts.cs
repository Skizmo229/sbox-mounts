using System;

namespace Source1.Mcv;

/// <summary>
/// What each class of soldier can carry and wear, from resource/vietnam_loadout.txt, and the uniforms and hats that the game's own bots
/// wear together, from resource/vietnam_loadout_outfits.txt. The weapons can be those of another loadout file instead, or have
/// everything of an <see cref="Arsenal"/> added.
/// </summary>
internal sealed class Loadouts
{
	internal const string American = "US", Vietnamese = "VC";
	internal static readonly string[] Roles = ["assault", "medic", "gunner", "sniper", "engineer", "radioman"];

	/// <summary>The path of a weapon's prefab in a mount, by the name of the weapon's script.</summary>
	internal static string PrefabPath( string mount, string weapon ) =>
		$"mount://{mount}/entities/weapons/{weapon["weapon_".Length..].ToLowerInvariant()}.prefab";

	// The files with the clothes, with the bots' outfits, and with the weapons. The first and the last are usually the same.
	readonly VmtNode _loadout, _outfits, _arms;
	readonly Arsenal _arsenal;

	internal Loadouts( VmtNode loadout, VmtNode outfits ) : this( loadout, outfits, loadout, null ) { }

	Loadouts( VmtNode loadout, VmtNode outfits, VmtNode arms, Arsenal arsenal ) =>
		(_loadout, _outfits, _arms, _arsenal) = (loadout, outfits, arms, arsenal);

	/// <summary>The same clothes, with the weapons of another loadout file.</summary>
	internal Loadouts With( VmtNode arms ) => new( _loadout, _outfits, arms, null );

	/// <summary>The same clothes and weapons, with everything of an arsenal added.</summary>
	internal Loadouts With( Arsenal arsenal ) => new( _loadout, _outfits, _arms, arsenal );

	/// <summary>
	/// The script names of what a class can carry in a slot, such as its main weapons. In the file, some slots sort their weapons by kind.
	/// </summary>
	internal IEnumerable<string> Weapons( string side, string role, params string[] slot )
	{
		var names = Leaves( Find( _arms, ["weapons", side, role, .. slot] ) );
		// Some classes have no grenades at all. The arsenal gives them none either.
		if ( _arsenal is not null && (slot[0] != "explosive" || names.Any()) )
			names = names.Where( _arsenal.Allows ).Concat( _arsenal.Weapons( role, slot[0] ) );
		return names.Distinct( StringComparer.OrdinalIgnoreCase );

		static IEnumerable<string> Leaves( VmtNode node ) => node?.Children.SelectMany( x => x.IsBlock ? Leaves( x ) : [x.Name] ) ?? [];
	}

	/// <summary>A random class that can carry this main weapon, for a soldier who is given the weapon first. Null if none can.</summary>
	internal string RoleWith( string side, string weapon ) =>
		PickOne( Roles.Where( role => Weapons( side, role, "primary" ).Contains( weapon, StringComparer.OrdinalIgnoreCase ) ) );

	/// <summary>A random main weapon for a class, or for any class if it's null, out of those that soldiers can use.</summary>
	internal string ChooseMain( string side, string role, IReadOnlySet<string> usable ) =>
		PickOne( (string.IsNullOrEmpty( role ) ? Roles : [role]).SelectMany( each => Weapons( side, each, "primary" ) )
			.Distinct( StringComparer.OrdinalIgnoreCase ).Where( usable.Contains ) );

	/// <summary>
	/// Picks something at random for every slot beside the main weapon's: a sidearm, a grenade for each of the class's grenade slots, and
	/// the equipment that only that class has. A soldier doesn't carry two of the same grenade.
	/// </summary>
	internal (string Sidearm, string[] Grenades, string Equipment) Choose( string side, string role )
	{
		var grenades = new List<string>();
		// The second slot has the shorter list, sometimes of one grenade that the first slot has too, so the second slot chooses first.
		foreach ( var slot in (string[])["slot2", "slot1"] )
			if ( PickOne( Weapons( side, role, "explosive", slot ).Except( grenades, StringComparer.OrdinalIgnoreCase ) ) is { } grenade )
				grenades.Add( grenade );
		return (PickOne( Weapons( side, role, "secondary" ) ), [.. grenades], PickOne( Weapons( side, role, "equipment" ) ));
	}

	/// <summary>One of the weapons or other things in a list, at random, or null if the list is empty.</summary>
	string PickOne( IEnumerable<string> names ) =>
		(_arsenal?.Favor( names ) ?? names).ToArray() is { Length: > 0 } choices ? Game.Random.FromArray( choices ) : null;

	/// <summary>A random blade or tool of a side. Some bayonets only go with the guns they fit on.</summary>
	internal string ChooseMelee( string side, string main ) => PickOne( Blades( side, main ) );

	/// <summary>All the blades and tools that a side can choose from with a main weapon.</summary>
	internal IEnumerable<string> Blades( string side, string main )
	{
		var rules = Find( _arms, "melee", side )?.Children ?? [];
		var names = rules.Where( rule => rule.Value == "all"
				|| (main is not null && Names( rule.Value ).Any( mask => Matches( mask, main ) )) )
			.Select( rule => rule.Name );
		if ( _arsenal is not null )
			names = names.Where( _arsenal.Allows )
				.Concat( _arsenal.Blades.Except( rules.Select( rule => rule.Name ), StringComparer.OrdinalIgnoreCase ) );
		return names;
	}

	/// <summary>The gas mask that a class can have, or null.</summary>
	internal string GasMask( string side, string role ) => Weapons( side, role, "equipment_accessory1" ).FirstOrDefault();

	/// <summary>The names of the face paints that a side has.</summary>
	internal IEnumerable<string> Paints( string side ) =>
		Find( _loadout, "wearables", "facepaint", side )?.Children.Select( paint => paint.Name ) ?? [];

	internal string ChoosePaint( string side ) => PickOne( Paints( side ) );

	/// <summary>
	/// The frame of the paints' texture that has a face paint, and how the head's texture coordinates are scaled and then moved to
	/// reach it. Null if there is no such paint.
	/// </summary>
	internal (int Frame, Vector2 Scale, Vector2 Offset)? Paint( string side, string name )
	{
		if ( Find( _loadout, "wearables", "facepaint", side, name )?.Values is not { } paint
			|| !int.TryParse( paint.GetValueOrDefault( "index" ), out var index ) ) return null;
		var numbers = paint.GetValueOrDefault( "transform" )?.Split( ' ', StringSplitOptions.RemoveEmptyEntries )
			.Select( word => float.TryParse( word, System.Globalization.CultureInfo.InvariantCulture, out var number )
				? number : (float?)null )
			.OfType<float>().ToArray();
		if ( numbers is not [var width, var height, var x, var y, ..] ) return null;

		// The file still places the paints coal, mud and white as on older heads, where they would miss the face of these models. Those are
		// the ones that are scaled by more than 2. They are centered on the middle of the face instead.
		var face = new Vector2( 0.5f, 0.47f );
		return (index - 1, new( width, height ), width > 2 ? new Vector2( 0.5f - face.x * width, 0.5f - face.y * height ) : new( x, y ));
	}

	/// <summary>
	/// The choice of a soldier's equipment part for their class, with or without a flak vest. A rule for something that
	/// they carry goes before the class's own: for most classes that is the main weapon, and for an engineer the equipment,
	/// such as the tanks of a flamethrower.
	/// </summary>
	/// <param name="carried">The script names of the weapons that the class has gear for. Null entries are skipped.</param>
	internal int Equipment( string side, string role, IEnumerable<string> carried, bool vest )
	{
		if ( Find( _loadout, "bodygroups", side, role ) is not { } rules ) return 0;
		var key = vest ? "bodygroup_vest" : "bodygroup";
		// A block among the class's rules is for the weapons that its name lists.
		var rule = rules.Children.FirstOrDefault( x => x.IsBlock
			&& Names( x.Name ).Any( mask => carried.Any( weapon => weapon is not null && Matches( mask, weapon ) ) ) ) ?? rules;
		return Number( rule, key );
	}

	/// <summary>
	/// The names of the uniforms that the bots wear and that a character of a class may have, or of any class if it's null.
	/// </summary>
	internal string[] Uniforms( string side, string role, string character ) =>
		Find( _outfits, side )?.Children.Select( x => x.Name ).Where( name =>
			Find( _loadout, "wearables", "camouflages", side, name ) is { } uniform
			&& Allows( uniform, role, character ) ).ToArray() ?? [];

	/// <summary>The number of a uniform's skin on the soldiers' models.</summary>
	internal int UniformSkin( string side, string uniform ) =>
		Number( Find( _loadout, "wearables", "camouflages", side, uniform ), "skin" );

	/// <summary>Whether a uniform comes in different colors.</summary>
	internal bool HasColors( string side, string uniform ) =>
		Find( _loadout, "wearables", "camouflages", side, uniform )?.Values.GetValueOrDefault( "color" ) == "1";

	/// <summary>
	/// A random hat of those that the bots wear with the uniform, or null for a bare head. A bare head is as likely as a hat of weight 1,
	/// which is the weight of a hat that the file gives none.
	/// </summary>
	internal string ChooseHat( string side, string role, string character, string uniform )
	{
		var hats = Names( Find( _outfits, side, uniform )?.Values.GetValueOrDefault( "hats" ) ).Select( entry => entry.Split( ':' ) )
			.Select( entry => (Name: entry[0], Weight: entry.Length > 1
				&& float.TryParse( entry[1], System.Globalization.CultureInfo.InvariantCulture, out var weight ) ? weight : 1) )
			.Where( hat => Find( _loadout, "wearables", "hats", side, hat.Name ) is { } rule && Allows( rule, role, character )
				&& HatSkin( side, hat.Name, uniform ) >= 0 ).ToArray();
		var roll = Game.Random.Float( 0, 1 + hats.Sum( hat => hat.Weight ) );
		foreach ( var (name, weight) in hats )
			if ( (roll -= weight) < 0 ) return name;
		return null;
	}

	/// <summary>
	/// The names of all hats that a character can have with a uniform, whether the game's bots wear the two together or not.
	/// </summary>
	internal string[] Hats( string side, string character, string uniform ) => Find( _loadout, "wearables", "hats", side )?.Children
		.Where( hat => Allows( hat, null, character ) && HatSkin( side, hat.Name, uniform ) >= 0 )
		.Select( hat => hat.Name ).ToArray() ?? [];

	/// <summary>
	/// What a hat can have on it, such as a badge, with the choice of its model's part for each. Empty for a hat that is always the same.
	/// </summary>
	internal (string Name, int Part)[] HatExtras( string side, string hat )
	{
		if ( string.IsNullOrEmpty( hat ) || Find( _loadout, "wearables", "hats", side, hat, "body" ) is not { } body ) return [];
		var extras = body.Children.Select( extra => (extra.Name, Part: int.TryParse( extra.Value, out var part ) ? part : -1) )
			.Where( extra => extra.Part >= 0 ).ToArray();
		return extras.Length > 1 ? extras : [];
	}

	/// <summary>A style of hair by its name in the file.</summary>
	/// <param name="Beard">The game's name for the beard or mustache of the style, or null if it has none.</param>
	/// <param name="OnHead">Whether there is hair on the head too. Such a style doesn't fit under a hat.</param>
	internal readonly record struct Hairstyle( string Name, string Beard, bool OnHead );

	/// <summary>The hairstyles that a character can have, or those of the whole side if it's null.</summary>
	internal IEnumerable<Hairstyle> Hairstyles( string side, string character = null )
	{
		const string hairSuffix = "_hair";
		foreach ( var style in Find( _loadout, "wearables", "hairstyles", side )?.Children ?? [] )
		{
			if ( character is not null && !Names( style.Values.GetValueOrDefault( "charactermodels" ) ).Contains( character ) ) continue;
			var (name, onHead) = (style.Values.GetValueOrDefault( "name" ) ?? "", style.Values.GetValueOrDefault( "allowhats" ) != "1");
			// The style is called after its beard, with "_hair" behind it if there is hair on the head too.
			// "hair_hair" is hair without a beard.
			var beard = name == "hair_hair" ? null
				: onHead && name.EndsWith( hairSuffix, StringComparison.Ordinal ) ? name[..^hairSuffix.Length]
				: name;
			yield return new( style.Name, beard, onHead );
		}
	}

	/// <summary>
	/// A random hairstyle with or without a beard or mustache (facial), and with or without hair on the head. Null for neither, or
	/// for a character who has no such style.
	/// </summary>
	internal string ChooseHair( string side, string character, bool facial, bool head ) =>
		!facial && !head ? null
		: PickOne( Hairstyles( side, character ).Where( style => style.Beard is not null == facial && style.OnHead == head )
			.Select( style => style.Name ) );

	/// <summary>How many colors a style of hair comes in.</summary>
	internal int HairColors( string side, string hair ) =>
		Math.Max( Number( Find( _loadout, "wearables", "hairstyles", side, hair ), "skincount", 1 ), 1 );

	/// <summary>
	/// The model of a hairstyle, and which haircut of that model it is. The file counts the haircuts from 1: number 8, which is hair
	/// without a beard, is the model's eighth.
	/// </summary>
	internal (string Model, int Part)? Hair( string side, string name )
	{
		if ( Find( _loadout, "wearables", "hairstyles", side, name ) is not { } hair || ModelOf( hair ) is not { } model ) return null;
		return (model, Math.Max( Number( hair, "body" ) - 1, 0 ));
	}

	/// <summary>The names of the glasses that soldiers can have, in the order of the skins of <see cref="Glasses"/>.</summary>
	internal string[] GlassesNames( string side ) => Find( _loadout, "wearables", "glasses", side )?.Values.Keys.ToArray() ?? [];

	/// <summary>The model of the soldiers' glasses. Each kind of glasses is a skin of it.</summary>
	internal string Glasses( string side ) =>
		Find( _loadout, "wearables", "glasses", side )?.Values.Values.FirstOrDefault()?.Replace( '\\', '/' ).ToLowerInvariant();

	/// <summary>The model of a hat, or null.</summary>
	internal string Hat( string side, string name ) => ModelOf( Find( _loadout, "wearables", "hats", side, name ) );

	/// <summary>
	/// The number of a hat's skin with a uniform, or -1 for a hat that isn't worn with that uniform. A hat lists its skins in the order of
	/// the uniforms' skins, which isn't the order in which the file lists the American uniforms.
	/// </summary>
	internal int HatSkin( string side, string hat, string uniform )
	{
		var skins = Names( Find( _loadout, "wearables", "hats", side, hat )?.Values.GetValueOrDefault( "skins" ) );
		var worn = Find( _loadout, "wearables", "camouflages", side, uniform ) is null ? -1 : UniformSkin( side, uniform );
		return worn >= 0 && worn < skins.Length && int.TryParse( skins[worn], out var skin ) ? skin : -1;
	}

	static string ModelOf( VmtNode item ) => item?.Values.GetValueOrDefault( "model" )?.Replace( '\\', '/' ).ToLowerInvariant();

	/// <summary>
	/// Whether a character of a class may wear something. The file names the classes that an item is for, or none if it's for all, and the
	/// characters who may wear it whatever their class. A null class stands for any.
	/// </summary>
	static bool Allows( VmtNode item, string role, string character ) =>
		Names( item.Values.GetValueOrDefault( "class" ) ) is not { Length: > 0 } roles
			|| (role is null ? roles.Intersect( Roles ).Any() : roles.Contains( role ))
			|| Names( item.Values.GetValueOrDefault( "unrestricted" ) ).Contains( character );

	/// <summary>The entries of a list with commas between them.</summary>
	static string[] Names( string list ) =>
		list?.Split( ',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries ) ?? [];

	/// <summary>A whole number among an item's values, or the other number if the item or the value is missing.</summary>
	static int Number( VmtNode item, string key, int otherwise = 0 ) =>
		int.TryParse( item?.Values.GetValueOrDefault( key ), out var number ) ? number : otherwise;

	/// <summary>Whether a weapon's script name fits a mask, which can have one * for any letters.</summary>
	static bool Matches( string mask, string weapon ) => mask.IndexOf( '*' ) is >= 0 and var star
		? weapon.Length >= mask.Length - 1 && weapon.StartsWith( mask[..star], StringComparison.OrdinalIgnoreCase )
			&& weapon.EndsWith( mask[(star + 1)..], StringComparison.OrdinalIgnoreCase )
		: weapon.Equals( mask, StringComparison.OrdinalIgnoreCase );

	/// <summary>A block inside others, by the names on the way to it, or null if one of them is missing.</summary>
	static VmtNode Find( VmtNode node, params string[] path )
	{
		foreach ( var name in path ) node = node?.GetBlock( name );
		return node;
	}
}
