using System;

namespace Source1.Mcv;

/// <summary>
/// What a soldier wears, by the names in the game's files. It is sent to every machine as JSON, where a <see cref="SoldierDresser"/> puts
/// it on.
/// </summary>
internal sealed record Outfit
{
	// The defaults of the game's settings vietnam_loadout_random_*.
	const float GlovesChance = 0.33f;
	const float HairChance = 0.33f;
	const float JacketChance = 0.5f;
	const float TrousersChance = 0.33f;
	// Chosen for this mount. The game has no settings for these.
	const float BeardChance = 0.25f;
	const float GlassesChance = 0.15f;
	const float GasMaskChance = 0.1f;
	const float FacePaintChance = 0.1f;
	const float VestChance = 0.2f;
	const int MaxRoll = 1000;

	public string Uniform { get; init; }
	/// <summary>Index into <see cref="ClothDye.CivilianColors"/>, for a uniform that comes in different colors.</summary>
	public int DyeIndex { get; init; }
	public string Hat { get; init; }
	/// <summary>Body group choice of the hat's model, such as a badge.</summary>
	public int HatAccessory { get; init; }
	/// <summary>Name in the loadout file. Can also be a beard. Null for none.</summary>
	public string Hairstyle { get; init; }
	public int HairColor { get; init; }
	/// <summary>Choice of the body group "equipment".</summary>
	public int Equipment { get; init; }
	/// <summary>Skin of the glasses' model, or -1 for none.</summary>
	public int Glasses { get; init; } = -1;
	/// <summary>See <see cref="RollToChoice"/>, as for the next two.</summary>
	public int JacketRoll { get; init; }
	public int TrousersRoll { get; init; }
	public int GlovesRoll { get; init; }
	public int Scarf { get; init; }
	/// <summary>Choice of the body group "hair", which only the woman's body has.</summary>
	public int BuiltInHair { get; init; }
	/// <summary>Name in the loadout file, or null for none.</summary>
	public string FacePaint { get; init; }
	public bool HasGasMask { get; init; }

	/// <summary>Picks random clothes by the game's rules.</summary>
	/// <param name="section">The army's <see cref="Army.LoadoutSection"/>.</param>
	/// <param name="model">The soldier's model. Some things only go with some faces.</param>
	/// <param name="carried">Script names of the weapons that the soldier may wear gear for.</param>
	internal static Outfit PickRandom( Loadouts loadouts, string section, string role, string model, string[] carried, bool allowGasMask )
	{
		var character = SoldierModels.GetCharacter( model );
		var uniforms = loadouts.GetUniforms( section, role, character );
		var uniform = uniforms.Length > 0 ? Game.Random.FromArray( uniforms ) : "";
		var hat = loadouts.PickHat( section, role, character, uniform );
		// Hair, and any hat softer than a helmet, would show through a gas mask.
		var hasGasMask = allowGasMask && loadouts.GetGasMask( section, role ) is not null && Game.Random.Float() < GasMaskChance;
		if ( hasGasMask && !SoldierModels.FitsGasMask( hat ) ) hat = null;
		var hasBeard = Game.Random.Float() < BeardChance;
		var hasHair = hat is null && !hasGasMask && Game.Random.Float() < HairChance;
		var hair = loadouts.PickHairstyle( section, character, hasBeard, hasHair );
		return new()
		{
			Uniform = uniform,
			Hat = hat,
			HasGasMask = hasGasMask,
			Hairstyle = hair,
			HairColor = hair is null ? 0 : Game.Random.Int( 0, loadouts.GetHairColorCount( section, hair ) - 1 ),
			Glasses = Game.Random.Float() < GlassesChance ? Game.Random.Int( 0, 1 ) : -1,
			FacePaint = Game.Random.Float() < FacePaintChance ? loadouts.PickFacePaint( section ) : null,
			JacketRoll = Roll( JacketChance ),
			TrousersRoll = Roll( TrousersChance ),
			GlovesRoll = Roll( GlovesChance ),
			Equipment = loadouts.GetEquipmentChoice( section, role, carried, Game.Random.Float() < VestChance )
		};

		static int Roll( float chance ) => Game.Random.Float() < chance ? Game.Random.Int( 1, MaxRoll ) : 0;
	}

	/// <summary>
	/// The body group choice that a roll stands for. Roll 0 is the first choice, which is the usual one, and any other roll is one of the
	/// rest. This way an outfit can be picked before the number of choices is known.
	/// </summary>
	/// <param name="count">Number of choices that the model has.</param>
	internal static int RollToChoice( int roll, int count ) => roll > 0 && count > 1 ? 1 + roll % (count - 1) : 0;

	/// <summary>The reverse of <see cref="RollToChoice"/>.</summary>
	internal static int ChoiceToRoll( int choice, int count ) => choice > 0 && choice < count ? choice - 1 + (count - 1) : 0;
}
