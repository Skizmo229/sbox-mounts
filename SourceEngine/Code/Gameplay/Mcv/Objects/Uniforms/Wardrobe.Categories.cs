using System;

namespace Source1.Mcv;

// What the uniform menu lists, with the names of the game's own menu.
partial class Wardrobe
{
	// The headings of the menu.
	const string UniformHeading = "Uniform";
	const string HeadHeading = "Head";

	/// <summary>What can be changed about a soldier who looks like this. Categories with only one choice are left out.</summary>
	internal IEnumerable<ChoiceCategory<SoldierLook>> GetCategories( SoldierLook look )
	{
		var valid = MakeValid( look );
		return GetBodyCategories( valid ).Concat( GetHeadCategories( valid ) ).Where( category => category.Choices.Length > 1 );
	}

	IEnumerable<ChoiceCategory<SoldierLook>> GetBodyCategories( SoldierLook look )
	{
		var (face, outfit) = look;
		var character = SoldierModels.GetCharacter( face );
		yield return new( "Soldier", null, true, [.. _army.Faces.Select( other => new Choice<SoldierLook>(
			Localize( $"vietnam_character_{SoldierModels.GetCharacter( other )}", _army.Title ),
			MakeValid( look with { ModelPath = other } ) ) )] );

		yield return CreateCategory( look, "Uniform", UniformHeading, false,
			_loadouts.GetUniforms( Section, null, character ).Select( name => (Localize( name ), outfit with { Uniform = name }) ) );
		if ( _loadouts.IsUniformDyeable( Section, outfit.Uniform ) )
			yield return CreateCategory( look, "Color", UniformHeading, false,
				ClothDye.CivilianColors.Select( ( dye, i ) => (dye.Name, outfit with { DyeIndex = i }) ) );
		yield return CreateCategory( look, "Headwear", UniformHeading, true, _loadouts.GetHats( Section, character, outfit.Uniform )
			.Select( name => (Localize( name ), outfit with { Hat = name }) ).Prepend( ("None", outfit with { Hat = null }) ) );
		yield return CreateCategory( look, "Accessory", UniformHeading, true, _loadouts.GetHatAccessories( Section, outfit.Hat )
			.Select( extra => (Localize( extra.Name ), outfit with { HatAccessory = extra.Part }) ) );
		yield return CreateBodyGroupCategory( look, "cloth_top",
			( i, count ) => outfit with { JacketRoll = Outfit.ChoiceToRoll( i, count ) } );
		yield return CreateBodyGroupCategory( look, "cloth_bottom",
			( i, count ) => outfit with { TrousersRoll = Outfit.ChoiceToRoll( i, count ) } );
		yield return CreateBodyGroupCategory( look, "gloves",
			( i, count ) => outfit with { GlovesRoll = Outfit.ChoiceToRoll( i, count ) } );
		yield return CreateBodyGroupCategory( look, "scarf", ( i, _ ) => outfit with { Scarf = i } );

		// The model has the gear of each class twice, first without a vest and then with one. The menu has two categories for that.
		var kits = _mount.GetBodyGroupChoiceCount( face, "equipment" );
		if ( SoldierBodyGroups.GetVestName( face ) is { } vest )
		{
			yield return CreateCategory( look, "Gear", UniformHeading, false, Enumerable.Range( 0, kits / 2 ).Select( i => (
				SoldierBodyGroups.GetChoiceTitle( face, "equipment", i * 2, kits ) ?? $"{i + 1}",
				outfit with { Equipment = i * 2 + outfit.Equipment % 2 }) ) );
			yield return CreateCategory( look, "Vest", UniformHeading, false,
			[
				("None", outfit with { Equipment = outfit.Equipment / 2 * 2 }),
				(vest, outfit with { Equipment = outfit.Equipment / 2 * 2 + 1 })
			] );
		}
	}

	IEnumerable<ChoiceCategory<SoldierLook>> GetHeadCategories( SoldierLook look )
	{
		var outfit = look.Outfit;
		var character = SoldierModels.GetCharacter( look.ModelPath );
		var style = _loadouts.GetHairstyles( Section ).FirstOrDefault( other => other.Name == outfit.Hairstyle );
		var styles = _loadouts.GetHairstyles( Section, character ).ToArray();
		yield return CreateBodyGroupCategory( look, "hair", ( i, _ ) => outfit with { BuiltInHair = i } )
			with { Group = HeadHeading, IsOnHead = true };
		// There is no room for hair under a hat, so choosing one of them takes the other off.
		if ( styles.Any( other => other.HasHeadHair ) )
			yield return CreateCategory( look, "Hair", HeadHeading, true,
			[
				("None", outfit with { Hairstyle = FindHairstyle( character, style.Beard, false ) }),
				(Localize( "hair_hair" ), outfit with { Hairstyle = FindHairstyle( character, style.Beard, true ), Hat = null })
			] );
		yield return CreateCategory( look, "Facial Hair", HeadHeading, true, styles
			.Where( other => other.Beard is not null && !other.HasHeadHair )
			.Select( other => (
				Localize( other.Beard ),
				outfit with { Hairstyle = FindHairstyle( character, other.Beard, style.HasHeadHair ) }) )
			.Prepend( ("None", outfit with { Hairstyle = FindHairstyle( character, null, style.HasHeadHair ) }) ) );
		if ( outfit.Hairstyle is not null )
		{
			var model = System.IO.Path.GetFileNameWithoutExtension( _loadouts.GetHairModel( Section, outfit.Hairstyle )?.Model );
			var colorCount = _loadouts.GetHairColorCount( Section, outfit.Hairstyle );
			yield return CreateCategory( look, "Hair Color", HeadHeading, true, Enumerable.Range( 0, colorCount )
				.Select( i => (Localize( $"{model}_skin_{i}", $"{i + 1}" ), outfit with { HairColor = i }) ) );
		}
		yield return CreateCategory( look, "Glasses", HeadHeading, true, _loadouts.GetGlassesNames( Section )
			.Select( ( name, i ) => (Localize( name ), outfit with { Glasses = i }) ).Prepend( ("None", outfit with { Glasses = -1 }) ) );
		yield return CreateCategory( look, "Face Paint", HeadHeading, true, _loadouts.GetFacePaints( Section )
			.Select( name => (Localize( $"facepaint_{name}" ), outfit with { FacePaint = name }) )
			.Prepend( ("None", outfit with { FacePaint = null }) ) );
	}

	ChoiceCategory<SoldierLook> CreateCategory( SoldierLook look, string title, string group, bool isOnHead,
		IEnumerable<(string Title, Outfit Outfit)> choices ) =>
		new( title, group, isOnHead,
			[.. choices.Select( choice => new Choice<SoldierLook>( choice.Title, MakeValid( look with { Outfit = choice.Outfit } ) ) )] );

	/// <summary>For a bodygroup of the soldier's own model.</summary>
	/// <param name="getOutfit">Returns the outfit with one of the choices, from its number and how many there are.</param>
	ChoiceCategory<SoldierLook> CreateBodyGroupCategory( SoldierLook look, string bodyGroup, Func<int, int, Outfit> getOutfit )
	{
		var count = _mount.GetBodyGroupChoiceCount( look.ModelPath, bodyGroup );
		return CreateCategory( look, SoldierBodyGroups.GetTitle( look.ModelPath, bodyGroup ) ?? bodyGroup, UniformHeading, false,
			Enumerable.Range( 0, count ).Select( i =>
				(SoldierBodyGroups.GetChoiceTitle( look.ModelPath, bodyGroup, i, count ) ?? $"{i + 1}", getOutfit( i, count )) ) );
	}

	string Localize( string token, string fallback = null ) => _mount.Localize( token ) ?? fallback ?? token;
}
