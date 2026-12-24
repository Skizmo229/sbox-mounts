using System;

namespace Source1.Mcv;

/// <summary>
/// Puts an outfit on a soldier's body. The hat and the like get their skin and parts as soon as their models have loaded.
/// </summary>
internal sealed class SoldierDress
{
	/// <summary>What the body was last dressed with, so that it is only dressed again when something changes.</summary>
	(Model Model, string Clothes, string Mask) _dressed;
	/// <summary>The models that are still loading, each with the skin and the choice of a part that it gets then.</summary>
	readonly List<(SkinnedModelRenderer Renderer, int Skin, string Part, int Choice)> _fitting = [];

	/// <summary>The models on the body: a hat, hair, glasses and a gas mask.</summary>
	internal List<SkinnedModelRenderer> Worn { get; } = [];

	/// <summary>The color of the uniform, or white for the game's own.</summary>
	internal Color Dye { get; private set; } = Color.White;

	/// <summary>Whether the body is dressed and every model on it has loaded.</summary>
	internal bool IsReady => _dressed.Model is not null && _fitting.Count == 0;

	/// <summary>Forgets the body that was dressed, for a new one.</summary>
	internal void Clear()
	{
		_dressed = default;
		Worn.Clear();
		_fitting.Clear();
	}

	/// <summary>
	/// Dresses the body if something about it has changed, and fits the models that have loaded since the last time. Runs every frame.
	/// </summary>
	/// <param name="clothes">The outfit in JSON, as it is sent to every machine.</param>
	/// <param name="mask">The model of a gas mask to put on, or null to wear one of the army's if the outfit has a mask.</param>
	/// <param name="merges">Whether the models on the body take their bones from it. If not, something else poses them.</param>
	internal void Update( SkinnedModelRenderer body, Army army, string clothes, string mask = null, bool merges = true )
	{
		if ( body?.Model is { IsError: false } model && clothes is not null && (model, clothes, mask) != _dressed )
			Dress( body, army, clothes, mask, merges );
		for ( var i = _fitting.Count - 1; i >= 0; i-- )
		{
			var (worn, skin, part, choice) = _fitting[i];
			if ( worn.IsValid() && worn.Model is not { IsError: false } ) continue;
			_fitting.RemoveAt( i );
			if ( !worn.IsValid() ) continue;
			SoldierParts.SetSkin( worn, skin );
			SetPart( worn, part, choice );
		}
	}

	/// <summary>
	/// Puts an outfit's face paint and uniform color on a body, such as a ragdoll's, which is copied from the soldier without them.
	/// </summary>
	internal static void Paint( SkinnedModelRenderer body, Army army, string clothes )
	{
		if ( Sandbox.Mounting.Directory.Get( "mcv" ) is not MilitaryConflictVietnam mount ) return;
		if ( Json.Deserialize<Outfit>( clothes ) is { } outfit ) Paint( body, mount, army.Section, outfit );
	}

	/// <summary>Puts an outfit's face paint and uniform color on a body.</summary>
	/// <returns>The color of the uniform, or white for the game's own.</returns>
	static Color Paint( SkinnedModelRenderer body, MilitaryConflictVietnam mount, string section, Outfit outfit )
	{
		for ( var i = 0; i < body.Materials.Count; i++ )
		{
			var painted = string.IsNullOrEmpty( outfit.Paint ) ? null
				: mount.PaintedHead( body.Materials.GetOriginal( i ), section, outfit.Paint );
			body.Materials.SetOverride( i, painted );
		}
		Color dye = outfit.Dye > 0 && outfit.Dye < ClothDye.Civilian.Length ? ClothDye.Civilian[outfit.Dye].Color : Color.White;
		ClothDye.Dye( body, dye, mount.Ident );
		return dye;
	}

	/// <summary>Gives a model one of the choices of a part, if it has the part and that many choices.</summary>
	static void SetPart( SkinnedModelRenderer renderer, string part, int choice )
	{
		if ( SoldierParts.Find( renderer.Model, part ) is { } choices && choice < choices.Choices.Count )
			renderer.SetBodyGroup( choices.Index, choice );
	}

	/// <summary>Sets the body's skin and parts, and puts a hat, hair, glasses and a gas mask on it.</summary>
	void Dress( SkinnedModelRenderer body, Army army, string clothes, string mask, bool merges )
	{
		var mount = body.GetComponent<MountedModel>( true )?.SourceMount as MilitaryConflictVietnam;
		if ( mount?.LoadoutsOf( army ) is not { } loadouts || Json.Deserialize<Outfit>( clothes ) is not { } outfit ) return;
		var (model, section) = (body.Model, army.Section);
		_dressed = (model, clothes, mask);
		// A body that is already dressed can change, when the face that was chosen takes longer to load.
		foreach ( var item in Worn )
			if ( item.IsValid() ) item.GameObject.Destroy();
		Worn.Clear();
		_fitting.Clear();
		SoldierParts.SetSkin( body, loadouts.UniformSkin( section, outfit.Uniform ) );
		SetPart( body, "equipment", outfit.Equipment );
		SetRolledPart( "cloth_top", outfit.Jacket );
		SetRolledPart( "cloth_bottom", outfit.Trousers );
		SetRolledPart( "gloves", outfit.Gloves );
		SetPart( body, "scarf", outfit.Scarf );
		SetPart( body, "hair", outfit.Haircut );
		// A gas mask that is put on later takes the place of whatever would show through it.
		var covered = mask is not null;
		if ( !string.IsNullOrEmpty( outfit.Hat ) && (!covered || Soldiers.IsHelmet( outfit.Hat )) )
		{
			var hatSkin = Math.Max( loadouts.HatSkin( section, outfit.Hat, outfit.Uniform ), 0 );
			Wear( loadouts.Hat( section, outfit.Hat ), hatSkin, "accessory", outfit.HatExtra );
		}
		if ( !string.IsNullOrEmpty( outfit.Hair ) && !covered && loadouts.Hair( section, outfit.Hair ) is { } hair )
			Wear( hair.Model, outfit.HairColor, "haircut", hair.Part );
		if ( outfit.Glasses >= 0 && !covered ) Wear( loadouts.Glasses( section ), outfit.Glasses );
		if ( covered || outfit.Masked ) Wear( mask ?? $"models/player/hats/gasmask_{section.ToLowerInvariant()}.mdl", 0 );
		Dye = Paint( body, mount, section, outfit );

		void SetRolledPart( string part, int roll ) =>
			SetPart( body, part, Outfit.Rolled( roll, SoldierParts.Find( model, part )?.Choices.Count ?? 0 ) );

		// Adds a model to the body. The model hangs from the body itself, so it stays on when the soldier falls.
		void Wear( string path, int skin, string part = null, int choice = 0 )
		{
			if ( string.IsNullOrEmpty( path ) ) return;
			var item = new GameObject( body.GameObject, false, System.IO.Path.GetFileNameWithoutExtension( path ) )
			{
				NetworkMode = NetworkMode.Never
			};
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
