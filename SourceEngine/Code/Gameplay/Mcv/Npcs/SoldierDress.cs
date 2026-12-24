using System;

namespace Source1.Mcv;

/// <summary>What one of the game's soldiers has on, by the names that the game's files give it.</summary>
internal sealed record Outfit
{
	// The game's own chances, from the defaults of its vietnam_loadout_random_* settings.
	const float GlovesChance = 0.33f, HairChance = 0.33f, JacketChance = 0.5f, TrousersChance = 0.33f;
	// And those that MCV's developers asked for.
	const float BeardChance = 0.25f, GlassesChance = 0.15f, MaskChance = 0.1f, PaintChance = 0.1f, VestChance = 0.2f;

	public string Uniform { get; init; }
	/// <summary>Which of <see cref="ClothDye.Civilian"/> the uniform is, if it comes in colours.</summary>
	public int Dye { get; init; }
	public string Hat { get; init; }
	/// <summary>What the hat has on it, such as a badge, as the choice of its model's part.</summary>
	public int HatExtra { get; init; }
	public string Hair { get; init; }
	public int HairColor { get; init; }
	public int Equipment { get; init; }
	/// <summary>Which glasses, or -1 for none.</summary>
	public int Glasses { get; init; } = -1;
	public int Jacket { get; init; }
	public int Trousers { get; init; }
	public int Gloves { get; init; }
	public int Scarf { get; init; }
	/// <summary>How the hair is cut that a body has of its own, which only the woman's does.</summary>
	public int Haircut { get; init; }
	public string Paint { get; init; }
	public bool Masked { get; init; }

	/// <summary>Picks clothes that the game allows a soldier: a uniform, a hat that goes with it, and the gear for what they carry.</summary>
	/// <param name="model">The soldier's model, which has a face that not everything is for.</param>
	/// <param name="carried">The script names of the weapons that the class has gear for.</param>
	/// <param name="masks">Whether some have a gas mask on.</param>
	internal static Outfit Choose( Loadouts loadouts, string section, string role, string model, string[] carried, bool masks )
	{
		var character = Soldiers.CharacterOf( model );
		var uniforms = loadouts.Uniforms( section, role, character );
		var uniform = uniforms.Length > 0 ? Game.Random.FromArray( uniforms ) : "";
		var hat = loadouts.ChooseHat( section, role, character, uniform );
		// A gas mask would show through hair and anything softer than a helmet.
		var masked = masks && loadouts.GasMask( section, role ) is not null && Game.Random.Float() < MaskChance;
		if ( masked && !Soldiers.IsHelmet( hat ) ) hat = null;
		var hair = loadouts.ChooseHair( section, character, Game.Random.Float() < BeardChance, hat is null && !masked && Game.Random.Float() < HairChance );
		return new()
		{
			Uniform = uniform, Hat = hat, Masked = masked, Hair = hair,
			HairColor = hair is null ? 0 : Game.Random.Int( 0, loadouts.HairColors( section, hair ) - 1 ),
			Glasses = Game.Random.Float() < GlassesChance ? Game.Random.Int( 0, 1 ) : -1,
			Paint = Game.Random.Float() < PaintChance ? loadouts.ChoosePaint( section ) : null,
			// Zero is the usual one. Any other roll picks from the rest, however many the soldier's model turns out to have.
			Jacket = Other( JacketChance ), Trousers = Other( TrousersChance ), Gloves = Other( GlovesChance ),
			Equipment = loadouts.Equipment( section, role, carried, Game.Random.Float() < VestChance )
		};

		static int Other( float chance ) => Game.Random.Float() < chance ? Game.Random.Int( 1, MaxRoll ) : 0;
	}

	const int MaxRoll = 1000;

	/// <summary>Which of a part's choices a roll comes to. The first choice is the usual one, and the roll picks from the rest.</summary>
	internal static int Rolled( int roll, int count ) => roll > 0 && count > 1 ? 1 + roll % (count - 1) : 0;

	/// <summary>The roll that comes to one of a part's choices.</summary>
	internal static int RollFor( int choice, int count ) => choice > 0 && choice < count ? choice - 1 + (count - 1) : 0;
}

/// <summary>Puts an outfit on a soldier's body, once each of the models has loaded.</summary>
internal sealed class SoldierDress
{
	(Model Model, string Clothes, string Mask) _dressed;
	readonly List<(SkinnedModelRenderer Renderer, int Skin, string Part, int Choice)> _fitting = [];

	/// <summary>The models on the body: a hat, hair, glasses and a mask.</summary>
	internal List<SkinnedModelRenderer> Worn { get; } = [];

	/// <summary>The colour of the uniform, or white for the game's own.</summary>
	internal Color Dye { get; private set; } = Color.White;

	/// <summary>Whether the body and all that goes on it is there to be seen.</summary>
	internal bool IsReady => _dressed.Model is not null && _fitting.Count == 0;

	internal void Clear()
	{
		_dressed = default;
		Worn.Clear();
		_fitting.Clear();
	}

	/// <param name="clothes">The outfit as it's sent to every machine.</param>
	/// <param name="mask">The model of a gas mask to wear, or null for one of the army's if the outfit has one.</param>
	/// <param name="merges">Whether the models take their bones from the body. If not, someone else poses them.</param>
	internal void Update( SkinnedModelRenderer body, Army army, string clothes, string mask = null, bool merges = true )
	{
		if ( body?.Model is { IsError: false } model && clothes is not null && (model, clothes, mask) != _dressed ) Dress( body, army, clothes, mask, merges );
		for ( var i = _fitting.Count - 1; i >= 0; i-- )
		{
			var (worn, skin, part, choice) = _fitting[i];
			if ( worn.IsValid() && worn.Model is not { IsError: false } ) continue;
			_fitting.RemoveAt( i );
			if ( !worn.IsValid() ) continue;
			SoldierParts.SetSkin( worn, skin );
			if ( SoldierParts.Find( worn.Model, part ) is { } choices && choice < choices.Choices.Count ) worn.SetBodyGroup( choices.Index, choice );
		}
	}

	/// <summary>Puts an outfit's face paint and the colour of its uniform on a body, which may be a ragdoll's that was copied without them.</summary>
	internal static void Paint( SkinnedModelRenderer body, Army army, string clothes )
	{
		if ( Sandbox.Mounting.Directory.Get( "mcv" ) is MilitaryConflictVietnam mount && Json.Deserialize<Outfit>( clothes ) is { } outfit ) Paint( body, mount, army.Section, outfit );
	}

	/// <returns>The colour of the uniform, or white for the game's own.</returns>
	static Color Paint( SkinnedModelRenderer body, MilitaryConflictVietnam mount, string section, Outfit outfit )
	{
		for ( var i = 0; i < body.Materials.Count; i++ )
			body.Materials.SetOverride( i, string.IsNullOrEmpty( outfit.Paint ) ? null : mount.PaintedHead( body.Materials.GetOriginal( i ), section, outfit.Paint ) );
		Color dye = outfit.Dye > 0 && outfit.Dye < ClothDye.Civilian.Length ? ClothDye.Civilian[outfit.Dye].Color : Color.White;
		ClothDye.Dye( body, dye, mount.Ident );
		return dye;
	}

	void Dress( SkinnedModelRenderer body, Army army, string clothes, string mask, bool merges )
	{
		var mount = body.GetComponent<MountedModel>( true )?.SourceMount as MilitaryConflictVietnam;
		if ( mount?.LoadoutsOf( army ) is not { } loadouts || Json.Deserialize<Outfit>( clothes ) is not { } outfit ) return;
		var (model, section) = (body.Model, army.Section);
		_dressed = (model, clothes, mask);
		// The body can change after it was first dressed, when the face that was chosen takes longer to load.
		foreach ( var item in Worn )
			if ( item.IsValid() ) item.GameObject.Destroy();
		Worn.Clear();
		_fitting.Clear();
		SoldierParts.SetSkin( body, loadouts.UniformSkin( section, outfit.Uniform ) );
		Choose( "equipment", outfit.Equipment );
		Other( "cloth_top", outfit.Jacket );
		Other( "cloth_bottom", outfit.Trousers );
		Other( "gloves", outfit.Gloves );
		Choose( "scarf", outfit.Scarf );
		Choose( "hair", outfit.Haircut );
		// A mask that is put on later takes the place of whatever would show through it.
		var covered = mask is not null;
		if ( !string.IsNullOrEmpty( outfit.Hat ) && (!covered || Soldiers.IsHelmet( outfit.Hat )) ) Wear( loadouts.Hat( section, outfit.Hat ), Math.Max( loadouts.HatSkin( section, outfit.Hat, outfit.Uniform ), 0 ), "accessory", outfit.HatExtra );
		if ( !string.IsNullOrEmpty( outfit.Hair ) && !covered && loadouts.Hair( section, outfit.Hair ) is { } hair ) Wear( hair.Model, outfit.HairColor, "haircut", hair.Part );
		if ( outfit.Glasses >= 0 && !covered ) Wear( loadouts.Glasses( section ), outfit.Glasses );
		if ( covered || outfit.Masked ) Wear( mask ?? $"models/player/hats/gasmask_{section.ToLowerInvariant()}.mdl", 0 );
		Dye = Paint( body, mount, section, outfit );

		void Other( string part, int roll ) => Choose( part, Outfit.Rolled( roll, SoldierParts.Find( model, part )?.Choices.Count ?? 0 ) );
		void Choose( string part, int choice )
		{
			if ( SoldierParts.Find( model, part ) is { } choices && choice < choices.Choices.Count ) body.SetBodyGroup( choices.Index, choice );
		}

		// It stays on the body when they fall.
		void Wear( string path, int skin, string part = null, int choice = 0 )
		{
			if ( string.IsNullOrEmpty( path ) ) return;
			var item = new GameObject( body.GameObject, false, System.IO.Path.GetFileNameWithoutExtension( path ) ) { NetworkMode = NetworkMode.Never };
			item.Flags |= GameObjectFlags.NotSaved;
			var renderer = item.AddComponent<SkinnedModelRenderer>();
			renderer.UseAnimGraph = false;
			if ( merges ) renderer.BoneMergeTarget = body;
			var mounted = item.AddComponent<MountedModel>();
			mounted.MountName = mount.Ident;
			mounted.ModelPath = path;
			mounted.Renderer = renderer;
			item.Enabled = true;
			Worn.Add( renderer );
			_fitting.Add( (renderer, skin, part, choice) );
		}
	}
}
