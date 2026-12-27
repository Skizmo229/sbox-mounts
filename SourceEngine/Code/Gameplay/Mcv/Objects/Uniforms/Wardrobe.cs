namespace Source1.Mcv;

/// <summary>
/// Every way that a soldier of one army can look, by the rules of the game's own appearance menu: some uniforms and hats are only for some
/// of the soldiers, and hair doesn't fit under a hat.
/// </summary>
internal sealed partial class Wardrobe
{
	readonly MilitaryConflictVietnam _mount;
	readonly Army _army;
	readonly Loadouts _loadouts;
	string Section => _army.LoadoutSection;

	Wardrobe( MilitaryConflictVietnam mount, Army army, Loadouts loadouts ) => (_mount, _army, _loadouts) = (mount, army, loadouts);

	/// <summary>Null if the game isn't mounted.</summary>
	internal static Wardrobe Create( Army army ) => army is not null && MilitaryConflictVietnam.Mounted is { } mount
		&& mount.GetLoadouts( army ) is { } loadouts ? new( mount, army, loadouts ) : null;

	/// <summary>A random look, such as the game's own bots have.</summary>
	/// <param name="role">The class whose gear the soldier has, or null for a random one.</param>
	internal SoldierLook CreateRandom( string role )
	{
		role ??= Game.Random.FromArray( Loadouts.Roles );
		var face = Game.Random.FromArray( _army.Faces );
		// The gear on a soldier's back depends on the weapons that the class can be given.
		var (_, _, equipment) = _loadouts.PickSecondaryItems( Section, role );
		var main = _loadouts.GetWeapons( Section, role, "primary" ).ToArray();
		var weapon = main.Length > 0 ? Game.Random.FromArray( main ) : null;
		return MakeValid( new( face, Outfit.PickRandom( _loadouts, Section, role, face, [weapon, equipment], allowGasMask: false ) ) );
	}

	/// <summary>The nearest look that the game allows. What the soldier can't have is left out or replaced.</summary>
	internal SoldierLook MakeValid( SoldierLook look )
	{
		var face = _army.Faces.Contains( look?.ModelPath ) ? look.ModelPath : _army.Faces[0];
		var worn = look?.Outfit ?? new();
		var character = SoldierModels.GetCharacter( face );
		var uniforms = _loadouts.GetUniforms( Section, null, character );
		var uniform = uniforms.Contains( worn.Uniform ) ? worn.Uniform : uniforms.FirstOrDefault() ?? "";
		var hat = _loadouts.GetHats( Section, character, uniform ).Contains( worn.Hat ) ? worn.Hat : null;
		var hair = FindSimilarHairstyle( character, worn.Hairstyle, hat is null );
		return new( face, new()
		{
			Uniform = uniform,
			Hat = hat,
			DyeIndex = _loadouts.IsUniformDyeable( Section, uniform ) ? OrFirst( worn.DyeIndex, ClothDye.CivilianColors.Length ) : 0,
			HatAccessory = _loadouts.GetHatAccessories( Section, hat ).Any( extra => extra.Part == worn.HatAccessory )
				? worn.HatAccessory : 0,
			Hairstyle = hair,
			HairColor = hair is null ? 0 : OrFirst( worn.HairColor, _loadouts.GetHairColorCount( Section, hair ) ),
			BuiltInHair = LimitChoice( "hair", worn.BuiltInHair ),
			Glasses = worn.Glasses >= 0 && worn.Glasses < _loadouts.GetGlassesNames( Section ).Length ? worn.Glasses : -1,
			FacePaint = _loadouts.GetFacePaints( Section ).Contains( worn.FacePaint ) ? worn.FacePaint : null,
			Equipment = LimitChoice( "equipment", worn.Equipment ),
			Scarf = LimitChoice( "scarf", worn.Scarf ),
			JacketRoll = LimitRoll( "cloth_top", worn.JacketRoll ),
			TrousersRoll = LimitRoll( "cloth_bottom", worn.TrousersRoll ),
			GlovesRoll = LimitRoll( "gloves", worn.GlovesRoll )
		} );

		static int OrFirst( int choice, int count ) => choice >= 0 && choice < count ? choice : 0;

		// For a bodygroup of the soldier's own model.
		int LimitChoice( string bodyGroup, int choice ) => OrFirst( choice, _mount.GetBodyGroupChoiceCount( face, bodyGroup ) );

		// For a bodygroup that is chosen by a roll (Outfit.RollToChoice), which can come from a model with another number of choices.
		int LimitRoll( string bodyGroup, int roll )
		{
			var count = _mount.GetBodyGroupChoiceCount( face, bodyGroup );
			return Outfit.ChoiceToRoll( Outfit.RollToChoice( roll, count ), count );
		}
	}

	/// <summary>
	/// The hairstyle of a character that is most like another character's, with room for a hat if there is one. Null for none.
	/// </summary>
	string FindSimilarHairstyle( string character, string style, bool isBareheaded )
	{
		if ( style is null ) return null;
		var like = _loadouts.GetHairstyles( Section ).FirstOrDefault( other => other.Name == style );
		return FindHairstyle( character, like.Beard, like.HasHeadHair && isBareheaded )
			?? FindHairstyle( character, null, like.HasHeadHair && isBareheaded );
	}

	/// <summary>Null if the character has no such hairstyle.</summary>
	/// <param name="beard">Null for no beard.</param>
	string FindHairstyle( string character, string beard, bool hasHeadHair ) =>
		_loadouts.GetHairstyles( Section, character )
			.FirstOrDefault( style => style.Beard == beard && style.HasHeadHair == hasHeadHair ).Name;
}
