using System;

namespace Source1.Mcv;

/// <summary>
/// Puts an <see cref="Outfit"/> on a soldier's body: its skin, body groups, face paint and dye, and models for hat, hair, glasses and gas
/// mask. Those get their skin and body group once they have loaded.
/// </summary>
internal sealed class SoldierDresser
{
	/// <summary>What a body is dressed with. It has to be dressed again when any of this changes.</summary>
	readonly record struct DressedState( Model Model, string OutfitJson, string MaskModel );

	/// <summary>A worn model that is still loading, with the skin and body group choice that it gets then.</summary>
	readonly record struct PendingModel( SkinnedModelRenderer Renderer, int Skin, string BodyGroup, int Choice );

	DressedState _dressedWith;
	readonly List<PendingModel> _pendingModels = [];

	/// <summary>Hat, hair, glasses and gas mask.</summary>
	internal List<SkinnedModelRenderer> WornModels { get; } = [];

	/// <summary>White for a uniform in the game's own colors.</summary>
	internal Color UniformColor { get; private set; } = Color.White;

	/// <summary>Whether the body is dressed and all <see cref="WornModels"/> have loaded.</summary>
	internal bool IsReady => _dressedWith.Model is not null && _pendingModels.Count == 0;

	/// <summary>Prepares for another body.</summary>
	internal void Reset()
	{
		_dressedWith = default;
		WornModels.Clear();
		_pendingModels.Clear();
	}

	/// <summary>Call every frame. Dresses the body when something about it has changed, and finishes the models that have loaded.</summary>
	/// <param name="outfitJson">An <see cref="Outfit"/> in JSON.</param>
	/// <param name="maskModel">Path of a gas mask to put on. Null leaves it to the outfit, which can have one of the army's.</param>
	/// <param name="mergeBones">Whether the worn models follow the body's bones. If not, the caller poses them.</param>
	internal void Update( SkinnedModelRenderer body, Army army, string outfitJson, string maskModel = null, bool mergeBones = true )
	{
		if ( body?.Model is { IsError: false } model && outfitJson is not null
			&& new DressedState( model, outfitJson, maskModel ) != _dressedWith )
			Dress( body, army, outfitJson, maskModel, mergeBones );
		for ( var i = _pendingModels.Count - 1; i >= 0; i-- )
		{
			var (renderer, skin, bodyGroup, choice) = _pendingModels[i];
			if ( renderer.IsValid() && renderer.Model is not { IsError: false } ) continue;
			_pendingModels.RemoveAt( i );
			if ( !renderer.IsValid() ) continue;
			ModelSkins.Set( renderer, skin );
			SetBodyGroup( renderer, bodyGroup, choice );
		}
	}

	/// <summary>For a copy of a dressed body, such as a ragdoll, which comes without face paint and dye.</summary>
	internal static void ApplyFacePaintAndDye( SkinnedModelRenderer body, Army army, string outfitJson )
	{
		if ( Sandbox.Mounting.Directory.Get( McvMount.Ident ) is not MilitaryConflictVietnam mount ) return;
		if ( Json.Deserialize<Outfit>( outfitJson ) is { } outfit ) ApplyFacePaintAndDye( body, mount, army.LoadoutSection, outfit );
	}

	/// <returns>The color of the uniform, or white for the game's own.</returns>
	static Color ApplyFacePaintAndDye( SkinnedModelRenderer body, MilitaryConflictVietnam mount, string section, Outfit outfit )
	{
		for ( var i = 0; i < body.Materials.Count; i++ )
		{
			var painted = string.IsNullOrEmpty( outfit.FacePaint ) ? null
				: mount.GetPaintedHead( body.Materials.GetOriginal( i ), section, outfit.FacePaint );
			body.Materials.SetOverride( i, painted );
		}
		Color dye = outfit.DyeIndex > 0 && outfit.DyeIndex < ClothDye.CivilianColors.Length
			? ClothDye.CivilianColors[outfit.DyeIndex].Color : Color.White;
		ClothDye.Apply( body, dye, mount.Ident );
		return dye;
	}

	/// <summary>Does nothing if the model lacks the body group or the choice.</summary>
	static void SetBodyGroup( SkinnedModelRenderer renderer, string bodyGroup, int choice )
	{
		if ( SoldierBodyGroups.FindBodyGroup( renderer.Model, bodyGroup ) is { } found && choice < found.Choices.Count )
			renderer.SetBodyGroup( found.Index, choice );
	}

	void Dress( SkinnedModelRenderer body, Army army, string outfitJson, string maskModel, bool mergeBones )
	{
		var mount = body.GetComponent<MountedModel>( true )?.SourceMount as MilitaryConflictVietnam;
		if ( mount?.GetLoadouts( army ) is not { } loadouts || Json.Deserialize<Outfit>( outfitJson ) is not { } outfit ) return;
		var (model, section) = (body.Model, army.LoadoutSection);
		_dressedWith = new( model, outfitJson, maskModel );
		// The body can change after it was dressed, when the chosen face takes longer to load.
		foreach ( var item in WornModels )
			if ( item.IsValid() ) item.GameObject.Destroy();
		WornModels.Clear();
		_pendingModels.Clear();
		ModelSkins.Set( body, loadouts.GetUniformSkin( section, outfit.Uniform ) );
		SetBodyGroup( body, "equipment", outfit.Equipment );
		SetRolledBodyGroup( "cloth_top", outfit.JacketRoll );
		SetRolledBodyGroup( "cloth_bottom", outfit.TrousersRoll );
		SetRolledBodyGroup( "gloves", outfit.GlovesRoll );
		SetBodyGroup( body, "scarf", outfit.Scarf );
		SetBodyGroup( body, "hair", outfit.BuiltInHair );
		// A gas mask that is put on later replaces whatever would show through it.
		var hasMaskOverride = maskModel is not null;
		if ( !string.IsNullOrEmpty( outfit.Hat ) && (!hasMaskOverride || SoldierModels.FitsGasMask( outfit.Hat )) )
		{
			var hatSkin = Math.Max( loadouts.GetHatSkin( section, outfit.Hat, outfit.Uniform ), 0 );
			AttachModel( loadouts.GetHatModel( section, outfit.Hat ), hatSkin, "accessory", outfit.HatAccessory );
		}
		if ( !string.IsNullOrEmpty( outfit.Hairstyle ) && !hasMaskOverride
			&& loadouts.GetHairModel( section, outfit.Hairstyle ) is { } hair )
			AttachModel( hair.Model, outfit.HairColor, "haircut", hair.Part );
		if ( outfit.Glasses >= 0 && !hasMaskOverride ) AttachModel( loadouts.GetGlassesModel( section ), outfit.Glasses );
		if ( hasMaskOverride || outfit.HasGasMask )
			AttachModel( maskModel ?? $"models/player/hats/gasmask_{section.ToLowerInvariant()}.mdl", 0 );
		UniformColor = ApplyFacePaintAndDye( body, mount, section, outfit );

		void SetRolledBodyGroup( string bodyGroup, int roll )
		{
			var count = SoldierBodyGroups.FindBodyGroup( model, bodyGroup )?.Choices.Count ?? 0;
			SetBodyGroup( body, bodyGroup, Outfit.RollToChoice( roll, count ) );
		}

		// The model is a child of the body itself, so it stays on when the soldier falls.
		void AttachModel( string path, int skin, string bodyGroup = null, int choice = 0 )
		{
			if ( string.IsNullOrEmpty( path ) ) return;
			var renderer = AttachedModel.Create( body.GameObject, System.IO.Path.GetFileNameWithoutExtension( path ), mount.Ident, path,
				mergeBones ? body : null );
			WornModels.Add( renderer );
			_pendingModels.Add( new( renderer, skin, bodyGroup, choice ) );
		}
	}
}
