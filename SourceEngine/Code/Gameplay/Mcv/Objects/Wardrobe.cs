using System;

namespace Source1.Mcv;

/// <summary>How a soldier looks: the model, which goes by the face, and what is on it.</summary>
internal sealed record Look( string Face, Outfit Clothes )
{
	/// <summary>Reads what a player has sent or saved. Null for anything else.</summary>
	internal static Look Read( string face, string clothes ) =>
		!string.IsNullOrEmpty( face ) && !string.IsNullOrEmpty( clothes ) && Json.TryDeserialize<Outfit>( clothes, out var outfit ) && outfit is not null ? new( face, outfit ) : null;
}

/// <summary>
/// Everything that a soldier of one army can look like. It offers what the game's own appearance menu does, by the names the game has for
/// it, and keeps to the same rules: some uniforms and hats are only for some of the soldiers, and hair doesn't fit under a hat.
/// </summary>
internal sealed class Wardrobe
{
	const string Uniform = "Uniform", Head = "Head";

	readonly MilitaryConflictVietnam _mount;
	readonly Army _army;
	readonly Loadouts _loadouts;
	string Side => _army.Section;

	Wardrobe( MilitaryConflictVietnam mount, Army army, Loadouts loadouts ) => (_mount, _army, _loadouts) = (mount, army, loadouts);

	/// <summary>Null when the game isn't there.</summary>
	internal static Wardrobe Of( Army army ) => army is not null && Sandbox.Mounting.Directory.Get( "mcv" ) is MilitaryConflictVietnam { IsMounted: true } mount
		&& mount.LoadoutsOf( army ) is { } loadouts ? new( mount, army, loadouts ) : null;

	/// <summary>A soldier such as the game's own bots are, with the gear of a class, or of any if it's null.</summary>
	internal Look Random( string role )
	{
		role ??= Game.Random.FromArray( Loadouts.Roles );
		var face = Game.Random.FromArray( _army.Faces );
		// The gear on a soldier's back goes by the weapons that the class is given.
		var (_, _, equipment) = _loadouts.Choose( Side, role );
		var main = _loadouts.Weapons( Side, role, "primary" ).ToArray();
		return Fit( new( face, Outfit.Choose( _loadouts, Side, role, face, [main.Length > 0 ? Game.Random.FromArray( main ) : null, equipment], masks: false ) ) );
	}

	/// <summary>The nearest look that the game allows. What the soldier can't have is left out, or is the closest thing that they can.</summary>
	internal Look Fit( Look look )
	{
		var face = _army.Faces.Contains( look?.Face ) ? look.Face : _army.Faces[0];
		var worn = look?.Clothes ?? new();
		var character = Soldiers.CharacterOf( face );
		var uniforms = _loadouts.Uniforms( Side, null, character );
		var uniform = uniforms.Contains( worn.Uniform ) ? worn.Uniform : uniforms.FirstOrDefault() ?? "";
		var hat = _loadouts.Hats( Side, character, uniform ).Contains( worn.Hat ) ? worn.Hat : null;
		var hair = HairLike( character, worn.Hair, hat is null );
		int Known( int choice, int count ) => choice >= 0 && choice < count ? choice : 0;
		int Part( string part, int choice ) => Known( choice, _mount.PartChoices( face, part ) );
		int Roll( string part, int roll ) => _mount.PartChoices( face, part ) is var count ? Outfit.RollFor( Outfit.Rolled( roll, count ), count ) : 0;
		return new( face, new()
		{
			Uniform = uniform, Hat = hat,
			Dye = _loadouts.HasColors( Side, uniform ) ? Known( worn.Dye, ClothDye.Civilian.Length ) : 0,
			HatExtra = _loadouts.HatExtras( Side, hat ).Any( extra => extra.Part == worn.HatExtra ) ? worn.HatExtra : 0,
			Hair = hair, HairColor = hair is null ? 0 : Known( worn.HairColor, _loadouts.HairColors( Side, hair ) ),
			Haircut = Part( "hair", worn.Haircut ),
			Glasses = worn.Glasses >= 0 && worn.Glasses < _loadouts.GlassesNames( Side ).Length ? worn.Glasses : -1,
			Paint = _loadouts.Paints( Side ).Contains( worn.Paint ) ? worn.Paint : null,
			Equipment = Part( "equipment", worn.Equipment ), Scarf = Part( "scarf", worn.Scarf ),
			Jacket = Roll( "cloth_top", worn.Jacket ), Trousers = Roll( "cloth_bottom", worn.Trousers ), Gloves = Roll( "gloves", worn.Gloves )
		} );
	}

	/// <summary>A character's own style that is most like one that may be someone else's, and that leaves room for a hat if there is one.</summary>
	string HairLike( string character, string style, bool isBareheaded )
	{
		if ( style is null ) return null;
		var like = _loadouts.Hairstyles( Side ).FirstOrDefault( other => other.Name == style );
		return Hair( character, like.Beard, like.OnHead && isBareheaded ) ?? Hair( character, null, like.OnHead && isBareheaded );
	}

	/// <summary>The style with a beard, or none, and with hair on the head or not. Null for neither, or if the character has no such style.</summary>
	string Hair( string character, string beard, bool onHead ) =>
		_loadouts.Hairstyles( Side, character ).FirstOrDefault( style => style.Beard == beard && style.OnHead == onHead ).Name;

	/// <summary>All there is to choose for a soldier who looks like this, without the kinds that leave no choice.</summary>
	internal IEnumerable<Shelf<Look>> Shelves( Look look ) => All( Fit( look ) ).Where( shelf => shelf.Choices.Length > 1 );

	IEnumerable<Shelf<Look>> All( Look look )
	{
		var (face, clothes) = look;
		var character = Soldiers.CharacterOf( face );
		string Say( string name, string otherwise = null ) => _mount.WeaponFacts?.Text( name )?.Trim() ?? otherwise ?? name;
		Shelf<Look> Make( string title, string group, bool onHead, IEnumerable<(string Title, Outfit Clothes)> choices ) =>
			new( title, group, onHead, [.. choices.Select( choice => new Choice<Look>( choice.Title, Fit( look with { Clothes = choice.Clothes } ) ) )] );
		// A part of the soldier's own model.
		Shelf<Look> Part( string part, Func<int, int, Outfit> wear )
		{
			var count = _mount.PartChoices( face, part );
			return Make( SoldierParts.Title( face, part ) ?? part, Uniform, false,
				Enumerable.Range( 0, count ).Select( i => (SoldierParts.Choice( face, part, i, count ) ?? $"{i + 1}", wear( i, count )) ) );
		}

		yield return new( "Soldier", null, true, [.. _army.Faces.Select( other => new Choice<Look>( Say( $"vietnam_character_{Soldiers.CharacterOf( other )}", _army.Title ), Fit( look with { Face = other } ) ) )] );

		yield return Make( "Uniform", Uniform, false, _loadouts.Uniforms( Side, null, character ).Select( name => (Say( name ), clothes with { Uniform = name }) ) );
		if ( _loadouts.HasColors( Side, clothes.Uniform ) ) yield return Make( "Color", Uniform, false, ClothDye.Civilian.Select( ( dye, i ) => (dye.Name, clothes with { Dye = i }) ) );
		yield return Make( "Headwear", Uniform, true, _loadouts.Hats( Side, character, clothes.Uniform )
			.Select( name => (Say( name ), clothes with { Hat = name }) ).Prepend( ("None", clothes with { Hat = null }) ) );
		yield return Make( "Accessory", Uniform, true, _loadouts.HatExtras( Side, clothes.Hat ).Select( extra => (Say( extra.Name ), clothes with { HatExtra = extra.Part }) ) );
		yield return Part( "cloth_top", ( i, count ) => clothes with { Jacket = Outfit.RollFor( i, count ) } );
		yield return Part( "cloth_bottom", ( i, count ) => clothes with { Trousers = Outfit.RollFor( i, count ) } );
		yield return Part( "gloves", ( i, count ) => clothes with { Gloves = Outfit.RollFor( i, count ) } );
		yield return Part( "scarf", ( i, _ ) => clothes with { Scarf = i } );
		// The game keeps each class's gear with and without a vest next to each other.
		var kits = _mount.PartChoices( face, "equipment" );
		if ( SoldierParts.VestOf( face ) is { } vest )
		{
			yield return Make( "Gear", Uniform, false, Enumerable.Range( 0, kits / 2 ).Select( i => (SoldierParts.Choice( face, "equipment", i * 2, kits ) ?? $"{i + 1}", clothes with { Equipment = i * 2 + clothes.Equipment % 2 }) ) );
			yield return Make( "Vest", Uniform, false, [("None", clothes with { Equipment = clothes.Equipment / 2 * 2 }), (vest, clothes with { Equipment = clothes.Equipment / 2 * 2 + 1 })] );
		}

		var (style, styles) = (_loadouts.Hairstyles( Side ).FirstOrDefault( other => other.Name == clothes.Hair ), _loadouts.Hairstyles( Side, character ).ToArray());
		yield return Part( "hair", ( i, _ ) => clothes with { Haircut = i } ) with { Group = Head, OnHead = true };
		// There is no room for hair under a hat, so choosing either takes the other off.
		if ( styles.Any( other => other.OnHead ) ) yield return Make( "Hair", Head, true,
			[("None", clothes with { Hair = Hair( character, style.Beard, false ) }), (Say( "hair_hair" ), clothes with { Hair = Hair( character, style.Beard, true ), Hat = null })] );
		yield return Make( "Facial Hair", Head, true, styles.Where( other => other.Beard is not null && !other.OnHead )
			.Select( other => (Say( other.Beard ), clothes with { Hair = Hair( character, other.Beard, style.OnHead ) }) ).Prepend( ("None", clothes with { Hair = Hair( character, null, style.OnHead ) }) ) );
		if ( clothes.Hair is not null )
		{
			var model = System.IO.Path.GetFileNameWithoutExtension( _loadouts.Hair( Side, clothes.Hair )?.Model );
			yield return Make( "Hair Color", Head, true, Enumerable.Range( 0, _loadouts.HairColors( Side, clothes.Hair ) ).Select( i => (Say( $"{model}_skin_{i}", $"{i + 1}" ), clothes with { HairColor = i }) ) );
		}
		yield return Make( "Glasses", Head, true, _loadouts.GlassesNames( Side ).Select( ( name, i ) => (Say( name ), clothes with { Glasses = i }) ).Prepend( ("None", clothes with { Glasses = -1 }) ) );
		yield return Make( "Face Paint", Head, true, _loadouts.Paints( Side ).Select( name => (Say( $"facepaint_{name}" ), clothes with { Paint = name }) ).Prepend( ("None", clothes with { Paint = null }) ) );
	}
}
