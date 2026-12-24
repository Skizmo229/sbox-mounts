using System;

namespace Source1.Mcv;

/// <summary>How a soldier looks: the model, which has the face, and what is on it.</summary>
internal sealed record Look( string Face, Outfit Clothes )
{
	/// <summary>Reads what a player has sent or saved. Null if the text is anything else.</summary>
	internal static Look Read( string face, string clothes )
	{
		if ( string.IsNullOrEmpty( face ) || string.IsNullOrEmpty( clothes ) ) return null;
		return Json.TryDeserialize<Outfit>( clothes, out var outfit ) && outfit is not null ? new( face, outfit ) : null;
	}
}

/// <summary>
/// Every way that a soldier of one army can look. It offers what the game's own appearance menu does, with the game's names, and keeps to
/// the same rules: some uniforms and hats are only for some of the soldiers, and hair doesn't fit under a hat.
/// </summary>
internal sealed class Wardrobe
{
	// The headings of the menu.
	const string Uniform = "Uniform", Head = "Head";

	readonly MilitaryConflictVietnam _mount;
	readonly Army _army;
	readonly Loadouts _loadouts;
	/// <summary>The name of the army's part in its loadout file.</summary>
	string Side => _army.Section;

	Wardrobe( MilitaryConflictVietnam mount, Army army, Loadouts loadouts ) => (_mount, _army, _loadouts) = (mount, army, loadouts);

	/// <summary>The clothes of an army, or null if the game isn't mounted.</summary>
	internal static Wardrobe Of( Army army ) => army is not null
		&& Sandbox.Mounting.Directory.Get( "mcv" ) is MilitaryConflictVietnam { IsMounted: true } mount
		&& mount.LoadoutsOf( army ) is { } loadouts ? new( mount, army, loadouts ) : null;

	/// <summary>A random look, such as the game's own bots have, with the gear of a class, or of a random class if it's null.</summary>
	internal Look Random( string role )
	{
		role ??= Game.Random.FromArray( Loadouts.Roles );
		var face = Game.Random.FromArray( _army.Faces );
		// The gear on a soldier's back depends on the weapons that the class can be given.
		var (_, _, equipment) = _loadouts.Choose( Side, role );
		var main = _loadouts.Weapons( Side, role, "primary" ).ToArray();
		var weapon = main.Length > 0 ? Game.Random.FromArray( main ) : null;
		return Fit( new( face, Outfit.Choose( _loadouts, Side, role, face, [weapon, equipment], masks: false ) ) );
	}

	/// <summary>
	/// The nearest look that the game allows. What the soldier can't have is left out, or replaced by the closest thing that they can have.
	/// </summary>
	internal Look Fit( Look look )
	{
		var face = _army.Faces.Contains( look?.Face ) ? look.Face : _army.Faces[0];
		var worn = look?.Clothes ?? new();
		var character = Soldiers.CharacterOf( face );
		var uniforms = _loadouts.Uniforms( Side, null, character );
		var uniform = uniforms.Contains( worn.Uniform ) ? worn.Uniform : uniforms.FirstOrDefault() ?? "";
		var hat = _loadouts.Hats( Side, character, uniform ).Contains( worn.Hat ) ? worn.Hat : null;
		var hair = HairLike( character, worn.Hair, hat is null );
		// A number of a choice, or 0 if there is no such choice.
		int Known( int choice, int count ) => choice >= 0 && choice < count ? choice : 0;
		// The choice of one of the parts of the soldier's model.
		int Part( string part, int choice ) => Known( choice, _mount.PartChoices( face, part ) );
		// The same for a part that is chosen by a roll (Outfit.Rolled), which can come from a model with another number of choices.
		int Roll( string part, int roll )
		{
			var count = _mount.PartChoices( face, part );
			return Outfit.RollFor( Outfit.Rolled( roll, count ), count );
		}
		return new( face, new()
		{
			Uniform = uniform,
			Hat = hat,
			Dye = _loadouts.HasColors( Side, uniform ) ? Known( worn.Dye, ClothDye.Civilian.Length ) : 0,
			HatExtra = _loadouts.HatExtras( Side, hat ).Any( extra => extra.Part == worn.HatExtra ) ? worn.HatExtra : 0,
			Hair = hair,
			HairColor = hair is null ? 0 : Known( worn.HairColor, _loadouts.HairColors( Side, hair ) ),
			Haircut = Part( "hair", worn.Haircut ),
			Glasses = worn.Glasses >= 0 && worn.Glasses < _loadouts.GlassesNames( Side ).Length ? worn.Glasses : -1,
			Paint = _loadouts.Paints( Side ).Contains( worn.Paint ) ? worn.Paint : null,
			Equipment = Part( "equipment", worn.Equipment ),
			Scarf = Part( "scarf", worn.Scarf ),
			Jacket = Roll( "cloth_top", worn.Jacket ),
			Trousers = Roll( "cloth_bottom", worn.Trousers ),
			Gloves = Roll( "gloves", worn.Gloves )
		} );
	}

	/// <summary>
	/// The hairstyle of a character that is most like one that may belong to another character, or null for none.
	/// Leaves room for a hat if there is one.
	/// </summary>
	string HairLike( string character, string style, bool isBareheaded )
	{
		if ( style is null ) return null;
		var like = _loadouts.Hairstyles( Side ).FirstOrDefault( other => other.Name == style );
		return Hair( character, like.Beard, like.OnHead && isBareheaded ) ?? Hair( character, null, like.OnHead && isBareheaded );
	}

	/// <summary>
	/// The hairstyle of a character with this beard, or with none if it's null, and with or without hair on the head. Null for neither,
	/// or if the character has no such style.
	/// </summary>
	string Hair( string character, string beard, bool onHead ) =>
		_loadouts.Hairstyles( Side, character ).FirstOrDefault( style => style.Beard == beard && style.OnHead == onHead ).Name;

	/// <summary>Everything that can be changed about a soldier who looks like this. Kinds with only one choice are left out.</summary>
	internal IEnumerable<Shelf<Look>> Shelves( Look look ) => All( Fit( look ) ).Where( shelf => shelf.Choices.Length > 1 );

	/// <summary>All kinds of things that a soldier can wear, in the order of the menu.</summary>
	IEnumerable<Shelf<Look>> All( Look look ) => OfBody( look ).Concat( OfHead( look ) );

	/// <summary>The game's text of this name, or something else if there is none.</summary>
	string Say( string name, string otherwise = null ) => _mount.WeaponFacts?.Text( name )?.Trim() ?? otherwise ?? name;

	/// <summary>A shelf whose choices are outfits.</summary>
	Shelf<Look> Make( Look look, string title, string group, bool onHead, IEnumerable<(string Title, Outfit Clothes)> choices ) =>
		new( title, group, onHead,
			[.. choices.Select( choice => new Choice<Look>( choice.Title, Fit( look with { Clothes = choice.Clothes } ) ) )] );

	/// <summary>A shelf for a part of the soldier's own model.</summary>
	/// <param name="wear">Gives the outfit with one of the choices, from its number and how many choices there are.</param>
	Shelf<Look> Part( Look look, string part, Func<int, int, Outfit> wear )
	{
		var count = _mount.PartChoices( look.Face, part );
		return Make( look, SoldierParts.Title( look.Face, part ) ?? part, Uniform, false, Enumerable.Range( 0, count )
			.Select( i => (SoldierParts.Choice( look.Face, part, i, count ) ?? $"{i + 1}", wear( i, count )) ) );
	}

	/// <summary>The soldier, and what they wear on the body, with the hat.</summary>
	IEnumerable<Shelf<Look>> OfBody( Look look )
	{
		var (face, clothes) = look;
		var character = Soldiers.CharacterOf( face );
		yield return new( "Soldier", null, true, [.. _army.Faces.Select( other => new Choice<Look>(
			Say( $"vietnam_character_{Soldiers.CharacterOf( other )}", _army.Title ), Fit( look with { Face = other } ) ) )] );

		yield return Make( look, "Uniform", Uniform, false,
			_loadouts.Uniforms( Side, null, character ).Select( name => (Say( name ), clothes with { Uniform = name }) ) );
		if ( _loadouts.HasColors( Side, clothes.Uniform ) )
			yield return Make( look, "Color", Uniform, false,
				ClothDye.Civilian.Select( ( dye, i ) => (dye.Name, clothes with { Dye = i }) ) );
		yield return Make( look, "Headwear", Uniform, true, _loadouts.Hats( Side, character, clothes.Uniform )
			.Select( name => (Say( name ), clothes with { Hat = name }) ).Prepend( ("None", clothes with { Hat = null }) ) );
		yield return Make( look, "Accessory", Uniform, true,
			_loadouts.HatExtras( Side, clothes.Hat ).Select( extra => (Say( extra.Name ), clothes with { HatExtra = extra.Part }) ) );
		yield return Part( look, "cloth_top", ( i, count ) => clothes with { Jacket = Outfit.RollFor( i, count ) } );
		yield return Part( look, "cloth_bottom", ( i, count ) => clothes with { Trousers = Outfit.RollFor( i, count ) } );
		yield return Part( look, "gloves", ( i, count ) => clothes with { Gloves = Outfit.RollFor( i, count ) } );
		yield return Part( look, "scarf", ( i, _ ) => clothes with { Scarf = i } );
		// The model has the gear of each class twice, first without a vest and then with one. So the gear and the vest are two shelves.
		var kits = _mount.PartChoices( face, "equipment" );
		if ( SoldierParts.VestOf( face ) is { } vest )
		{
			yield return Make( look, "Gear", Uniform, false, Enumerable.Range( 0, kits / 2 ).Select( i => (
				SoldierParts.Choice( face, "equipment", i * 2, kits ) ?? $"{i + 1}",
				clothes with { Equipment = i * 2 + clothes.Equipment % 2 }) ) );
			yield return Make( look, "Vest", Uniform, false,
			[
				("None", clothes with { Equipment = clothes.Equipment / 2 * 2 }),
				(vest, clothes with { Equipment = clothes.Equipment / 2 * 2 + 1 })
			] );
		}
	}

	/// <summary>The hair, the beard, the glasses and the face paint.</summary>
	IEnumerable<Shelf<Look>> OfHead( Look look )
	{
		var clothes = look.Clothes;
		var character = Soldiers.CharacterOf( look.Face );
		var style = _loadouts.Hairstyles( Side ).FirstOrDefault( other => other.Name == clothes.Hair );
		var styles = _loadouts.Hairstyles( Side, character ).ToArray();
		yield return Part( look, "hair", ( i, _ ) => clothes with { Haircut = i } ) with { Group = Head, OnHead = true };
		// There is no room for hair under a hat, so choosing one of them takes the other off.
		if ( styles.Any( other => other.OnHead ) )
			yield return Make( look, "Hair", Head, true,
			[
				("None", clothes with { Hair = Hair( character, style.Beard, false ) }),
				(Say( "hair_hair" ), clothes with { Hair = Hair( character, style.Beard, true ), Hat = null })
			] );
		yield return Make( look, "Facial Hair", Head, true, styles.Where( other => other.Beard is not null && !other.OnHead )
			.Select( other => (Say( other.Beard ), clothes with { Hair = Hair( character, other.Beard, style.OnHead ) }) )
			.Prepend( ("None", clothes with { Hair = Hair( character, null, style.OnHead ) }) ) );
		if ( clothes.Hair is not null )
		{
			var model = System.IO.Path.GetFileNameWithoutExtension( _loadouts.Hair( Side, clothes.Hair )?.Model );
			yield return Make( look, "Hair Color", Head, true, Enumerable.Range( 0, _loadouts.HairColors( Side, clothes.Hair ) )
				.Select( i => (Say( $"{model}_skin_{i}", $"{i + 1}" ), clothes with { HairColor = i }) ) );
		}
		yield return Make( look, "Glasses", Head, true, _loadouts.GlassesNames( Side )
			.Select( ( name, i ) => (Say( name ), clothes with { Glasses = i }) ).Prepend( ("None", clothes with { Glasses = -1 }) ) );
		yield return Make( look, "Face Paint", Head, true, _loadouts.Paints( Side )
			.Select( name => (Say( $"facepaint_{name}" ), clothes with { Paint = name }) )
			.Prepend( ("None", clothes with { Paint = null }) ) );
	}
}
