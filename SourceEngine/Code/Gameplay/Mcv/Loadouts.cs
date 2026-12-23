using System;

namespace Source1.Mcv;

/// <summary>
/// What resource/vietnam_loadout.txt lets each class of soldier carry and wear, and the uniforms and hats that
/// resource/vietnam_loadout_outfits.txt puts together for the game's own bots. The weapons can be those of another such file instead, or
/// have everything of an <see cref="Arsenal"/> added.
/// </summary>
internal sealed class Loadouts
{
	internal const string American = "US", Vietnamese = "VC";
	internal static readonly string[] Roles = ["assault", "medic", "gunner", "sniper", "engineer", "radioman"];

	readonly VmtNode _loadout, _outfits, _arms;
	readonly Arsenal _arsenal;

	internal Loadouts( VmtNode loadout, VmtNode outfits ) : this( loadout, outfits, loadout, null ) { }

	Loadouts( VmtNode loadout, VmtNode outfits, VmtNode arms, Arsenal arsenal ) => (_loadout, _outfits, _arms, _arsenal) = (loadout, outfits, arms, arsenal);

	/// <summary>The same clothes with the weapons of another file.</summary>
	internal Loadouts With( VmtNode arms ) => new( _loadout, _outfits, arms, null );

	internal Loadouts With( Arsenal arsenal ) => new( _loadout, _outfits, _arms, arsenal );

	/// <summary>What a class can carry in a slot, such as its main weapons, as their script names. Some slots sort theirs by kind.</summary>
	internal IEnumerable<string> Weapons( string side, string role, params string[] slot )
	{
		var names = Leaves( Find( _arms, ["weapons", side, role, .. slot] ) );
		// Some classes have no grenades at all.
		if ( _arsenal is not null && (slot[0] != "explosive" || names.Any()) ) names = names.Where( _arsenal.Allows ).Concat( _arsenal.Weapons( role, slot[0] ) );
		return names.Distinct( StringComparer.OrdinalIgnoreCase );

		static IEnumerable<string> Leaves( VmtNode node ) => node?.Children.SelectMany( x => x.IsBlock ? Leaves( x ) : [x.Name] ) ?? [];
	}

	/// <summary>A class that can carry a main weapon, for a soldier who is given the weapon first.</summary>
	internal string RoleWith( string side, string weapon ) =>
		Any( Roles.Where( role => Weapons( side, role, "primary" ).Contains( weapon, StringComparer.OrdinalIgnoreCase ) ) );

	/// <summary>A main weapon for a class, or of any class if it's null, out of those that soldiers can use.</summary>
	internal string ChooseMain( string side, string role, IReadOnlySet<string> usable ) =>
		Any( (string.IsNullOrEmpty( role ) ? Roles : [role]).SelectMany( each => Weapons( side, each, "primary" ) ).Distinct( StringComparer.OrdinalIgnoreCase ).Where( usable.Contains ) );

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

	string Any( IEnumerable<string> names ) => (_arsenal?.Favor( names ) ?? names).ToArray() is { Length: > 0 } choices ? Game.Random.FromArray( choices ) : null;

	/// <summary>A blade or tool of their side's. Some bayonets only go with the guns they fit.</summary>
	internal string ChooseMelee( string side, string main ) => Any( Blades( side, main ) );

	/// <summary>All that they can choose from with a main weapon.</summary>
	internal IEnumerable<string> Blades( string side, string main )
	{
		var rules = Find( _arms, "melee", side )?.Children ?? [];
		var names = rules.Where( rule => rule.Value == "all" || (main is not null && Names( rule.Value ).Any( mask => Matches( mask, main ) )) ).Select( rule => rule.Name );
		if ( _arsenal is not null ) names = names.Where( _arsenal.Allows ).Concat( _arsenal.Blades.Except( rules.Select( rule => rule.Name ), StringComparer.OrdinalIgnoreCase ) );
		return names;
	}

	internal string GasMask( string side, string role ) => Weapons( side, role, "equipment_accessory1" ).FirstOrDefault();

	internal IEnumerable<string> Paints( string side ) => Find( _loadout, "wearables", "facepaint", side )?.Children.Select( paint => paint.Name ) ?? [];

	internal string ChoosePaint( string side ) => Any( Paints( side ) );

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

	/// <summary>The uniforms that a character of a class may wear, by name. Of any class if it's null.</summary>
	internal string[] Uniforms( string side, string role, string character ) =>
		Find( _outfits, side )?.Children.Select( x => x.Name ).Where( name => Find( _loadout, "wearables", "camouflages", side, name ) is { } uniform && Allows( uniform, role, character ) ).ToArray() ?? [];

	/// <summary>A uniform's skin on the soldiers' models.</summary>
	internal int UniformSkin( string side, string uniform ) =>
		int.TryParse( Find( _loadout, "wearables", "camouflages", side, uniform )?.Values.GetValueOrDefault( "skin" ), out var skin ) ? skin : 0;

	/// <summary>Whether a uniform comes in any colour.</summary>
	internal bool HasColors( string side, string uniform ) => Find( _loadout, "wearables", "camouflages", side, uniform )?.Values.GetValueOrDefault( "color" ) == "1";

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

	/// <summary>Every hat that a character may have with a uniform, whether the game's bots wear the two together or not.</summary>
	internal string[] Hats( string side, string character, string uniform ) => Find( _loadout, "wearables", "hats", side )?.Children
		.Where( hat => Allows( hat, null, character ) && HatSkin( side, hat.Name, uniform ) >= 0 ).Select( hat => hat.Name ).ToArray() ?? [];

	/// <summary>What a hat can have on it, such as a badge, and the choice of its model's part for each. Empty for one that is always the same.</summary>
	internal (string Name, int Part)[] HatExtras( string side, string hat )
	{
		if ( string.IsNullOrEmpty( hat ) || Find( _loadout, "wearables", "hats", side, hat, "body" ) is not { } body ) return [];
		var extras = body.Children.Select( extra => (extra.Name, Part: int.TryParse( extra.Value, out var part ) ? part : -1) ).Where( extra => extra.Part >= 0 ).ToArray();
		return extras.Length > 1 ? extras : [];
	}

	/// <summary>A style of hair by its name in the file, with the game's name for the beard or mustache in it if there is one.</summary>
	/// <param name="OnHead">Whether there is hair on the head too, which is the kind that doesn't fit under a hat.</param>
	internal readonly record struct Hairstyle( string Name, string Beard, bool OnHead );

	/// <summary>The styles that a character has, or everyone's if it's null.</summary>
	internal IEnumerable<Hairstyle> Hairstyles( string side, string character = null )
	{
		const string bald = "_hair";
		foreach ( var style in Find( _loadout, "wearables", "hairstyles", side )?.Children ?? [] )
		{
			if ( character is not null && !Names( style.Values.GetValueOrDefault( "charactermodels" ) ).Contains( character ) ) continue;
			var (name, onHead) = (style.Values.GetValueOrDefault( "name" ) ?? "", style.Values.GetValueOrDefault( "allowhats" ) != "1");
			yield return new( style.Name, name == "hair_hair" ? null : onHead && name.EndsWith( bald, StringComparison.Ordinal ) ? name[..^bald.Length] : name, onHead );
		}
	}

	/// <summary>
	/// A style with or without a beard or mustache, and with or without hair on the head. Null for neither, or for a character who
	/// has no such style.
	/// </summary>
	internal string ChooseHair( string side, string character, bool facial, bool head ) => !facial && !head ? null
		: Any( Hairstyles( side, character ).Where( style => style.Beard is not null == facial && style.OnHead == head ).Select( style => style.Name ) );

	/// <summary>How many colors a head of hair comes in.</summary>
	internal int HairColors( string side, string hair ) =>
		int.TryParse( Find( _loadout, "wearables", "hairstyles", side, hair )?.Values.GetValueOrDefault( "skincount" ), out var count ) ? Math.Max( count, 1 ) : 1;

	/// <summary>A hairstyle's model and its choice of haircut. The file counts haircuts from one: its 8, hair without a beard, is the eighth.</summary>
	internal (string Model, int Part)? Hair( string side, string name ) => Find( _loadout, "wearables", "hairstyles", side, name ) is { } hair && ModelOf( hair ) is { } model
		? (model, int.TryParse( hair.Values.GetValueOrDefault( "body" ), out var part ) ? Math.Max( part - 1, 0 ) : 0) : null;

	/// <summary>The names of the glasses that soldiers can have.</summary>
	internal string[] GlassesNames( string side ) => Find( _loadout, "wearables", "glasses", side )?.Values.Keys.ToArray() ?? [];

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

	/// <summary>An item names the classes it's for, or none of them, and characters who may wear it whatever their class. A null class is any.</summary>
	static bool Allows( VmtNode item, string role, string character ) =>
		Names( item.Values.GetValueOrDefault( "class" ) ) is not { Length: > 0 } roles || (role is null ? roles.Intersect( Roles ).Any() : roles.Contains( role ))
			|| Names( item.Values.GetValueOrDefault( "unrestricted" ) ).Contains( character );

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
