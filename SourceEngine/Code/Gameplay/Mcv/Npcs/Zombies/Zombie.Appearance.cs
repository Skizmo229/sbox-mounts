namespace Source1.Mcv;

// How a zombie looks. The host picks it, and every machine puts it on its own copy of the body.
partial class Zombie
{
	bool _hasPickedAppearance;
	Model _dressedModel;
	Model _dyedModel;
	Color _dyedColor;
	/// <summary><see cref="RandomClothesColor"/> in the last frame.</summary>
	bool _wasRandomColor;
	GameObject _hatObject;

	void PickAppearance()
	{
		if ( !Networking.IsHost || _hasPickedAppearance ) return;
		_hasPickedAppearance = true;
		AppearanceSeed = Game.Random.Int( 0, 1000 );
		// A color from a saved game or a copy stays.
		if ( RandomClothesColor && ClothesColor == Color.White ) ClothesColor = ClothDye.PickZombieColor();
		_wasRandomColor = RandomClothesColor;
		if ( HatChoices.Count > 0 && Game.Random.Float() < HatChance ) HatModel = Game.Random.FromList( HatChoices );
		if ( ModelChoices.Count > 0 && Renderer?.GetComponent<MountedModel>( true ) is { } mounted )
			mounted.SpawnModel = Game.Random.FromList( ModelChoices );
	}

	void SetBodyVisible( bool shown )
	{
		if ( Renderer?.SceneObject is { } seen && seen.IsValid() && seen.RenderingEnabled != shown ) seen.RenderingEnabled = shown;
	}

	/// <summary>Sets the skin, body groups and hat once the body's model has loaded.</summary>
	void ApplyAppearance()
	{
		if ( Renderer.Model is not { IsError: false } model || _dressedModel == model ) return;
		_dressedModel = model;
		if ( model.Parts.Get( "ammo" ) is { } ammo ) Renderer.SetBodyGroup( "ammo", AppearanceSeed % ammo.Choices.Count );
		if ( SkinChoices.Count > 0 && model.MaterialGroupCount > 1 )
		{
			var skin = SkinChoices[AppearanceSeed % SkinChoices.Count];
			Renderer.MaterialGroup = model.GetMaterialGroupName( skin % model.MaterialGroupCount );
		}
		foreach ( var (group, choice) in BodyGroups ) Renderer.SetBodyGroup( group, choice );
		_hatObject?.Destroy();
		_hatObject = null;
		if ( string.IsNullOrEmpty( HatModel ) ) return;

		// The hat is a child of the body itself, so it stays on when the zombie falls.
		_hatObject = AttachedModel.Create( Renderer.GameObject, "Hat", MountContent.Of( GameObject ), HatModel, Renderer ).GameObject;
	}

	void ApplyDye()
	{
		if ( RandomClothesColor && !_wasRandomColor && _hasPickedAppearance && Networking.IsHost )
			ClothesColor = ClothDye.PickZombieColor();
		_wasRandomColor = RandomClothesColor;
		if ( Application.IsDedicatedServer || (_dyedModel == Renderer.Model && _dyedColor == ClothesColor) ) return;
		_dyedModel = Renderer.Model;
		_dyedColor = ClothesColor;
		ClothDye.Apply( Renderer, ClothesColor, MountContent.Of( GameObject ) );
	}
}
