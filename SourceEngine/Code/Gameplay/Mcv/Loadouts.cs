using System;

namespace Source1.Mcv;

/// <summary>
/// What resource/vietnam_loadout.txt lets each class of soldier carry and wear, and the uniforms and hats that
/// resource/vietnam_loadout_outfits.txt puts together for the game's own bots.
/// </summary>
internal sealed class Loadouts
{
	internal const string American = "US", Vietnamese = "VC";
	internal static readonly string[] Roles = ["assault", "medic", "gunner", "sniper", "engineer", "radioman"];

	readonly VmtNode _loadout, _outfits;

	internal Loadouts( VmtNode loadout, VmtNode outfits ) => (_loadout, _outfits) = (loadout, outfits);

	/// <summary>What a class can carry in a slot, such as its main weapons, as their script names. Some slots sort theirs by kind.</summary>
	internal IEnumerable<string> Weapons( string side, string role, params string[] slot )
	{
		return Leaves( Find( _loadout, ["weapons", side, role, .. slot] ) ).Distinct( StringComparer.OrdinalIgnoreCase );

		static IEnumerable<string> Leaves( VmtNode node ) => node?.Children.SelectMany( x => x.IsBlock ? Leaves( x ) : [x.Name] ) ?? [];
	}

	/// <summary>A class that can carry a main weapon, for a soldier who is given the weapon first.</summary>
	internal string RoleWith( string side, string weapon ) =>
		Any( Roles.Where( role => Weapons( side, role, "primary" ).Contains( weapon, StringComparer.OrdinalIgnoreCase ) ) );

	/// <summary>
	/// A random choice for every slot beside the main weapon: a sidearm, a grenade for each of the class's slots, and the
	/// equipment only that class has. A soldier doesn't carry two of the same grenade.
	/// </summary>
	internal (string Sidearm, string[] Grenades, string Equipment) Choose( string side, string role )
	{
		var grenades = new List<string>();
		// The second slot has the shorter list, sometimes of one that the first has too, so it goes first.
		foreach ( var slot in (string[])["slot2", "slot1"] )
			if ( Any( Weapons( side, role, "explosive", slot ).Except( grenades, StringComparer.OrdinalIgnoreCase ) ) is { } grenade ) grenades.Add( grenade );
		return (Any( Weapons( side, role, "secondary" ) ), [.. grenades], Any( Weapons( side, role, "equipment" ) ));
	}

	static string Any( IEnumerable<string> names ) => names.ToArray() is { Length: > 0 } choices ? Game.Random.FromArray( choices ) : null;

	/// <summary>A blade or tool of their side's. Some bayonets only go with the guns they fit.</summary>
	internal string ChooseMelee( string side, string main ) => Any( Find( _loadout, "melee", side )?.Children
		.Where( rule => rule.Value == "all" || Names( rule.Value ).Any( mask => Matches( mask, main ) ) ).Select( rule => rule.Name ) ?? [] );

	internal string GasMask( string side, string role ) => Weapons( side, role, "equipment_accessory1" ).FirstOrDefault();

	internal string ChoosePaint( string side ) => Any( Find( _loadout, "wearables", "facepaint", side )?.Children.Select( paint => paint.Name ) ?? [] );

	/// <summary>Which picture a face paint is, and how the head's texture coordinates are scaled and then moved to reach it.</summary>
	internal (int Frame, Vector2 Scale, Vector2 Offset)? Paint( string side, string name )
	{
		if ( Find( _loadout, "wearables", "facepaint", side, name )?.Values is not { } paint || !int.TryParse( paint.GetValueOrDefault( "index" ), out var index ) ) return null;
		var numbers = paint.GetValueOrDefault( "transform" )?.Split( ' ', StringSplitOptions.RemoveEmptyEntries )
			.Select( word => float.TryParse( word, System.Globalization.CultureInfo.InvariantCulture, out var number ) ? number : (float?)null ).OfType<float>().ToArray();
		if ( numbers is not [var width, var height, var x, var y, ..] ) return null;

		// Coal, mud and white still have the places they had on older heads, and would miss the face of these.
		var face = new Vector2( 0.5f, 0.47f );
		return (index - 1, new( width, height ), width > 2 ? new Vector2( 0.5f - face.x * width, 0.5f - face.y * height ) : new( x, y ));
	}

	/// <summary>
	/// The choice of a soldier's equipment part for their class, with or without a flak vest. A rule for something they carry comes
	/// first: the main weapon for most, and for an engineer the equipment, such as the tanks of a flamethrower.
	/// </summary>
	internal int Equipment( string side, string role, IEnumerable<string> carried, bool vest )
	{
		if ( Find( _loadout, "bodygroups", side, role ) is not { } rules ) return 0;
		var key = vest ? "bodygroup_vest" : "bodygroup";
		var rule = rules.Children.FirstOrDefault( x => x.IsBlock && Names( x.Name ).Any( mask => carried.Any( weapon => weapon is not null && Matches( mask, weapon ) ) ) ) ?? rules;
		return int.TryParse( rule.Values.GetValueOrDefault( key ), out var choice ) ? choice : 0;
	}

	/// <summary>The uniforms that a character of a class may wear, by name.</summary>
	internal string[] Uniforms( string side, string role, string character ) =>
		Find( _outfits, side )?.Children.Select( x => x.Name ).Where( name => Find( _loadout, "wearables", "camouflages", side, name ) is { } uniform && Allows( uniform, role, character ) ).ToArray() ?? [];

	/// <summary>A uniform's skin on the soldiers' models.</summary>
	internal int UniformSkin( string side, string uniform ) =>
		int.TryParse( Find( _loadout, "wearables", "camouflages", side, uniform )?.Values.GetValueOrDefault( "skin" ), out var skin ) ? skin : 0;

	/// <summary>A hat that goes with the uniform, or null for a bare head, which weighs as much as a hat.</summary>
	internal string ChooseHat( string side, string role, string character, string uniform )
	{
		var hats = Names( Find( _outfits, side, uniform )?.Values.GetValueOrDefault( "hats" ) ).Select( entry => entry.Split( ':' ) )
			.Select( entry => (Name: entry[0], Weight: entry.Length > 1 && float.TryParse( entry[1], System.Globalization.CultureInfo.InvariantCulture, out var weight ) ? weight : 1) )
			.Where( hat => Find( _loadout, "wearables", "hats", side, hat.Name ) is { } rule && Allows( rule, role, character ) && HatSkin( side, hat.Name, uniform ) >= 0 ).ToArray();
		var roll = Game.Random.Float( 0, 1 + hats.Sum( hat => hat.Weight ) );
		foreach ( var (name, weight) in hats )
			if ( (roll -= weight) < 0 ) return name;
		return null;
	}

	/// <summary>
	/// A style with or without a beard or mustache, and with or without hair on the head, which is the kind that doesn't fit under
	/// a hat. Null for neither, or for a character who has no such style.
	/// </summary>
	internal string ChooseHair( string side, string character, bool facial, bool head ) => !facial && !head ? null
		: Any( Find( _loadout, "wearables", "hairstyles", side )?.Children.Where( style => Names( style.Values.GetValueOrDefault( "charactermodels" ) ).Contains( character )
			&& style.Values.GetValueOrDefault( "name" ) != "hair_hair" == facial && style.Values.GetValueOrDefault( "allowhats" ) != "1" == head ).Select( style => style.Name ) ?? [] );

	/// <summary>How many colors a head of hair comes in.</summary>
	internal int HairColors( string side, string hair ) =>
		int.TryParse( Find( _loadout, "wearables", "hairstyles", side, hair )?.Values.GetValueOrDefault( "skincount" ), out var count ) ? Math.Max( count, 1 ) : 1;

	/// <summary>A hairstyle's model and its choice of haircut. The file counts haircuts from one: its 8, hair without a beard, is the eighth.</summary>
	internal (string Model, int Part)? Hair( string side, string name ) => Find( _loadout, "wearables", "hairstyles", side, name ) is { } hair && ModelOf( hair ) is { } model
		? (model, int.TryParse( hair.Values.GetValueOrDefault( "body" ), out var part ) ? Math.Max( part - 1, 0 ) : 0) : null;

	/// <summary>The glasses soldiers can have, each a skin of the same model in the order they're listed.</summary>
	internal string Glasses( string side ) => Find( _loadout, "wearables", "glasses", side )?.Values.Values.FirstOrDefault()?.Replace( '\\', '/' ).ToLowerInvariant();

	internal string Hat( string side, string name ) => ModelOf( Find( _loadout, "wearables", "hats", side, name ) );

	/// <summary>
	/// A hat's skin with a uniform, or -1 for a hat that isn't worn with it. Hats list their skins in the order of the uniforms' own
	/// skins, which isn't the order that the file lists the American uniforms in.
	/// </summary>
	internal int HatSkin( string side, string hat, string uniform )
	{
		var skins = Names( Find( _loadout, "wearables", "hats", side, hat )?.Values.GetValueOrDefault( "skins" ) );
		var worn = Find( _loadout, "wearables", "camouflages", side, uniform ) is null ? -1 : UniformSkin( side, uniform );
		return worn >= 0 && worn < skins.Length && int.TryParse( skins[worn], out var skin ) ? skin : -1;
	}

	static string ModelOf( VmtNode item ) => item?.Values.GetValueOrDefault( "model" )?.Replace( '\\', '/' ).ToLowerInvariant();

	/// <summary>An item names the classes it's for, or none of them, and characters who may wear it whatever their class.</summary>
	static bool Allows( VmtNode item, string role, string character ) =>
		Names( item.Values.GetValueOrDefault( "class" ) ) is not { Length: > 0 } roles || roles.Contains( role ) || Names( item.Values.GetValueOrDefault( "unrestricted" ) ).Contains( character );

	static string[] Names( string list ) => list?.Split( ',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries ) ?? [];

	static bool Matches( string mask, string weapon ) => mask.IndexOf( '*' ) is >= 0 and var star
		? weapon.Length >= mask.Length - 1 && weapon.StartsWith( mask[..star], StringComparison.OrdinalIgnoreCase ) && weapon.EndsWith( mask[(star + 1)..], StringComparison.OrdinalIgnoreCase )
		: weapon.Equals( mask, StringComparison.OrdinalIgnoreCase );

	static VmtNode Find( VmtNode node, params string[] path )
	{
		foreach ( var name in path ) node = node?.GetBlock( name );
		return node;
	}
}
