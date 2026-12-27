using System;

namespace Source1.Mcv;

// What soldiers wear.
partial class Loadouts
{
	/// <param name="Frame">Frame of the game's face paint texture.</param>
	/// <param name="Scale">For the texture coordinates of the head.</param>
	/// <param name="Offset">Added to them after that.</param>
	internal readonly record struct FacePaint( int Frame, Vector2 Scale, Vector2 Offset );

	/// <summary>Something on a hat, such as a badge.</summary>
	/// <param name="Part">Choice of the body group "accessory" of the hat's model.</param>
	internal readonly record struct HatAccessory( string Name, int Part );

	/// <param name="Name">Name in the file.</param>
	/// <param name="Beard">The game's name for the beard or mustache, or null for none.</param>
	/// <param name="HasHeadHair">Such a style doesn't fit under a hat.</param>
	internal readonly record struct Hairstyle( string Name, string Beard, bool HasHeadHair );

	/// <param name="Model">Path of the model.</param>
	/// <param name="Part">Choice of its body group "haircut".</param>
	internal readonly record struct HairModel( string Model, int Part );

	internal IEnumerable<string> GetFacePaints( string section ) =>
		FindWearables( "facepaint", section )?.Children.Select( paint => paint.Name ) ?? [];

	internal string PickFacePaint( string section ) => PickOne( GetFacePaints( section ) );

	internal FacePaint? GetFacePaint( string section, string name )
	{
		if ( FindWearable( "facepaint", section, name )?.Values is not { } paint
			|| !int.TryParse( paint.GetValueOrDefault( "index" ), out var index ) ) return null;
		var numbers = paint.GetValueOrDefault( "transform" )?.Split( ' ', StringSplitOptions.RemoveEmptyEntries )
			.Select( word => TryParse( word, out var number ) ? number : (float?)null )
			.OfType<float>().ToArray();
		if ( numbers is not [var width, var height, var x, var y, ..] ) return null;

		// The paints coal, mud and white are still placed for older heads and would miss the face of these models. They are the ones with
		// a scale of more than 2, and are centered on the face instead.
		var faceCenter = new Vector2( 0.5f, 0.47f );
		return new( index - 1, new( width, height ),
			width > 2 ? new Vector2( 0.5f - faceCenter.x * width, 0.5f - faceCenter.y * height ) : new( x, y ) );
	}

	/// <summary>
	/// The choice of a soldier's body group "equipment". A rule for a weapon goes before that of the class. Most classes have rules for
	/// primary weapons, and the engineer for equipment, such as the tanks of a flamethrower.
	/// </summary>
	/// <param name="carried">What the soldier has that there may be gear for. Null entries are skipped.</param>
	internal int GetEquipmentChoice( string section, string role, IEnumerable<string> carried, bool hasVest )
	{
		if ( FindBlock( _clothingFile, "bodygroups", section, role ) is not { } rules ) return 0;
		var key = hasVest ? "bodygroup_vest" : "bodygroup";
		// The name of a block among the class's rules lists the weapons that it is for.
		var rule = rules.Children.FirstOrDefault( x => x.IsBlock
			&& SplitList( x.Name ).Any( mask => carried.Any( weapon => weapon is not null && MatchesMask( mask, weapon ) ) ) ) ?? rules;
		return ReadInt( rule, key );
	}

	/// <summary>The uniforms that the game's bots wear and that a character may have.</summary>
	/// <param name="role">Null for any class.</param>
	internal string[] GetUniforms( string section, string role, string character ) =>
		FindBlock( _outfitFile, section )?.Children.Select( x => x.Name ).Where( name =>
			FindWearable( "camouflages", section, name ) is { } uniform
			&& CanWear( uniform, role, character ) ).ToArray() ?? [];

	/// <summary>The uniform's skin on the soldiers' models.</summary>
	internal int GetUniformSkin( string section, string uniform ) => ReadInt( FindWearable( "camouflages", section, uniform ), "skin" );

	internal bool IsUniformDyeable( string section, string uniform ) =>
		FindWearable( "camouflages", section, uniform )?.Values.GetValueOrDefault( "color" ) == "1";

	/// <summary>
	/// A random hat of those that the game's bots wear with the uniform, or null for a bare head. A bare head is as likely as a hat of
	/// weight 1, which is also the weight of a hat that the file gives none.
	/// </summary>
	internal string PickHat( string section, string role, string character, string uniform )
	{
		var hats = SplitList( FindBlock( _outfitFile, section, uniform )?.Values.GetValueOrDefault( "hats" ) )
			.Select( entry => entry.Split( ':' ) )
			.Select( entry => (Name: entry[0], Weight: entry.Length > 1 && TryParse( entry[1], out var weight ) ? weight : 1) )
			.Where( hat => FindWearable( "hats", section, hat.Name ) is { } rule && CanWear( rule, role, character )
				&& GetHatSkin( section, hat.Name, uniform ) >= 0 ).ToArray();
		var roll = Game.Random.Float( 0, 1 + hats.Sum( hat => hat.Weight ) );
		foreach ( var (name, weight) in hats )
			if ( (roll -= weight) < 0 ) return name;
		return null;
	}

	/// <summary>All hats that a character can have with a uniform, whether the game's bots wear the two together or not.</summary>
	internal string[] GetHats( string section, string character, string uniform ) =>
		FindWearables( "hats", section )?.Children
			.Where( hat => CanWear( hat, null, character ) && GetHatSkin( section, hat.Name, uniform ) >= 0 )
			.Select( hat => hat.Name ).ToArray() ?? [];

	/// <summary>Empty for a hat that is always the same.</summary>
	internal HatAccessory[] GetHatAccessories( string section, string hat )
	{
		if ( string.IsNullOrEmpty( hat ) || FindWearable( "hats", section, hat )?.GetBlock( "body" ) is not { } body ) return [];
		var accessories = body.Children
			.Select( entry => new HatAccessory( entry.Name, int.TryParse( entry.Value, out var part ) ? part : -1 ) )
			.Where( accessory => accessory.Part >= 0 ).ToArray();
		return accessories.Length > 1 ? accessories : [];
	}

	/// <param name="character">Null for the styles of everyone in the army.</param>
	internal IEnumerable<Hairstyle> GetHairstyles( string section, string character = null )
	{
		const string hairSuffix = "_hair";
		foreach ( var style in FindWearables( "hairstyles", section )?.Children ?? [] )
		{
			var values = style.Values;
			if ( character is not null && !SplitList( values.GetValueOrDefault( "charactermodels" ) ).Contains( character ) ) continue;
			var name = values.GetValueOrDefault( "name" ) ?? "";
			var hasHeadHair = values.GetValueOrDefault( "allowhats" ) != "1";
			// A style is named after its beard, plus "_hair" if there is hair on the head too. "hair_hair" is hair without a beard.
			var beard = name == "hair_hair" ? null
				: hasHeadHair && name.EndsWith( hairSuffix, StringComparison.Ordinal ) ? name[..^hairSuffix.Length]
				: name;
			yield return new( style.Name, beard, hasHeadHair );
		}
	}

	/// <summary>A random style with exactly these two features. Null for neither, or if the character has none.</summary>
	internal string PickHairstyle( string section, string character, bool hasBeard, bool hasHeadHair ) =>
		!hasBeard && !hasHeadHair ? null
		: PickOne( GetHairstyles( section, character )
			.Where( style => style.Beard is not null == hasBeard && style.HasHeadHair == hasHeadHair )
			.Select( style => style.Name ) );

	internal int GetHairColorCount( string section, string hair ) =>
		Math.Max( ReadInt( FindWearable( "hairstyles", section, hair ), "skincount", 1 ), 1 );

	internal HairModel? GetHairModel( string section, string name )
	{
		if ( FindWearable( "hairstyles", section, name ) is not { } hair || ReadModelPath( hair ) is not { } model ) return null;
		// The file counts the haircuts from 1.
		return new( model, Math.Max( ReadInt( hair, "body" ) - 1, 0 ) );
	}

	/// <summary>In the order of the skins of <see cref="GetGlassesModel"/>.</summary>
	internal string[] GetGlassesNames( string section ) => FindWearables( "glasses", section )?.Values.Keys.ToArray() ?? [];

	/// <summary>One model for all glasses. Each kind is a skin of it.</summary>
	internal string GetGlassesModel( string section ) =>
		FindWearables( "glasses", section )?.Values.Values.FirstOrDefault()?.Replace( '\\', '/' ).ToLowerInvariant();

	internal string GetHatModel( string section, string name ) => ReadModelPath( FindWearable( "hats", section, name ) );

	/// <summary>
	/// A hat's skin with a uniform, or -1 if the two don't go together. A hat lists its skins in the order of the uniforms' skins, which
	/// isn't the order in which the file lists the American uniforms.
	/// </summary>
	internal int GetHatSkin( string section, string hat, string uniform )
	{
		var skins = SplitList( FindWearable( "hats", section, hat )?.Values.GetValueOrDefault( "skins" ) );
		var uniformSkin = FindWearable( "camouflages", section, uniform ) is null ? -1 : GetUniformSkin( section, uniform );
		return uniformSkin >= 0 && uniformSkin < skins.Length && int.TryParse( skins[uniformSkin], out var skin ) ? skin : -1;
	}

	/// <summary>
	/// Whether a character may wear an item. The file lists the classes that it is for, or none if it is for all, and the characters who
	/// may wear it whatever their class.
	/// </summary>
	/// <param name="role">Null for any class.</param>
	static bool CanWear( VmtNode item, string role, string character ) =>
		SplitList( item.Values.GetValueOrDefault( "class" ) ) is not { Length: > 0 } roles
			|| (role is null ? roles.Intersect( Roles ).Any() : roles.Contains( role ))
			|| SplitList( item.Values.GetValueOrDefault( "unrestricted" ) ).Contains( character );

	static string ReadModelPath( VmtNode item ) => item?.Values.GetValueOrDefault( "model" )?.Replace( '\\', '/' ).ToLowerInvariant();

	/// <summary>All wearables of a kind for an army, such as its "hats". Null if it has none.</summary>
	VmtNode FindWearables( string kind, string section ) => FindBlock( _clothingFile, "wearables", kind, section );

	VmtNode FindWearable( string kind, string section, string name ) => FindWearables( kind, section )?.GetBlock( name );

	static bool TryParse( string text, out float number ) =>
		float.TryParse( text, System.Globalization.CultureInfo.InvariantCulture, out number );
}
