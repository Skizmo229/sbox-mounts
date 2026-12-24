using System;

namespace Source1.Mcv;

/// <summary>What one of the game's soldiers wears, by the names in the game's files.</summary>
internal sealed record Outfit
{
	// The chances that the game has, from the defaults of its settings vietnam_loadout_random_*.
	const float GlovesChance = 0.33f, HairChance = 0.33f, JacketChance = 0.5f, TrousersChance = 0.33f;
	// The chances that MCV's developers asked for.
	const float BeardChance = 0.25f, GlassesChance = 0.15f, MaskChance = 0.1f, PaintChance = 0.1f, VestChance = 0.2f;

	public string Uniform { get; init; }
	/// <summary>Which of the colors of <see cref="ClothDye.Civilian"/> the uniform has, if it comes in different ones.</summary>
	public int Dye { get; init; }
	public string Hat { get; init; }
	/// <summary>What the hat has on it, such as a badge, as the number of the choice of its model's part.</summary>
	public int HatExtra { get; init; }
	/// <summary>The hairstyle's name in the loadout file, which can also be a beard. Null for none.</summary>
	public string Hair { get; init; }
	public int HairColor { get; init; }
	/// <summary>The choice of the body's equipment part.</summary>
	public int Equipment { get; init; }
	/// <summary>Which glasses the soldier has, or -1 for none.</summary>
	public int Glasses { get; init; } = -1;
	/// <summary>The jacket, trousers and gloves as rolls: see <see cref="Rolled"/>.</summary>
	public int Jacket { get; init; }
	public int Trousers { get; init; }
	public int Gloves { get; init; }
	public int Scarf { get; init; }
	/// <summary>The haircut of a body that has hair of its own, which only the woman's body does.</summary>
	public int Haircut { get; init; }
	/// <summary>The name of the face paint, or null for none.</summary>
	public string Paint { get; init; }
	/// <summary>Whether the soldier has a gas mask on.</summary>
	public bool Masked { get; init; }

	/// <summary>
	/// Picks random clothes that the game allows a soldier: a uniform, a hat that goes with it, and the gear for what the soldier carries.
	/// </summary>
	/// <param name="loadouts">What the soldier's army can wear.</param>
	/// <param name="section">The name of the army's part in its loadout file.</param>
	/// <param name="model">The soldier's model. Some things only go with some faces.</param>
	/// <param name="carried">The script names of the weapons that the class has gear for.</param>
	/// <param name="masks">Whether some soldiers have a gas mask on.</param>
	internal static Outfit Choose( Loadouts loadouts, string section, string role, string model, string[] carried, bool masks )
	{
		var character = Soldiers.CharacterOf( model );
		var uniforms = loadouts.Uniforms( section, role, character );
		var uniform = uniforms.Length > 0 ? Game.Random.FromArray( uniforms ) : "";
		var hat = loadouts.ChooseHat( section, role, character, uniform );
		// Hair, and any hat softer than a helmet, would show through a gas mask.
		var masked = masks && loadouts.GasMask( section, role ) is not null && Game.Random.Float() < MaskChance;
		if ( masked && !Soldiers.IsHelmet( hat ) ) hat = null;
		var hasBeard = Game.Random.Float() < BeardChance;
		var hasHair = hat is null && !masked && Game.Random.Float() < HairChance;
		var hair = loadouts.ChooseHair( section, character, hasBeard, hasHair );
		return new()
		{
			Uniform = uniform,
			Hat = hat,
			Masked = masked,
			Hair = hair,
			HairColor = hair is null ? 0 : Game.Random.Int( 0, loadouts.HairColors( section, hair ) - 1 ),
			Glasses = Game.Random.Float() < GlassesChance ? Game.Random.Int( 0, 1 ) : -1,
			Paint = Game.Random.Float() < PaintChance ? loadouts.ChoosePaint( section ) : null,
			// 0 is the usual choice. Any other roll picks one of the rest, however many of them the soldier's model turns out to have.
			Jacket = Roll( JacketChance ),
			Trousers = Roll( TrousersChance ),
			Gloves = Roll( GlovesChance ),
			Equipment = loadouts.Equipment( section, role, carried, Game.Random.Float() < VestChance )
		};

		static int Roll( float chance ) => Game.Random.Float() < chance ? Game.Random.Int( 1, MaxRoll ) : 0;
	}

	const int MaxRoll = 1000;

	/// <summary>
	/// The choice of a part that a roll comes to. Roll 0 is the first choice, which is the usual one, and
	/// every other roll picks one of the rest.
	/// </summary>
	/// <param name="count">How many choices the part has.</param>
	internal static int Rolled( int roll, int count ) => roll > 0 && count > 1 ? 1 + roll % (count - 1) : 0;

	/// <summary>A roll that comes to a choice of a part: the reverse of <see cref="Rolled"/>.</summary>
	internal static int RollFor( int choice, int count ) => choice > 0 && choice < count ? choice - 1 + (count - 1) : 0;
}
