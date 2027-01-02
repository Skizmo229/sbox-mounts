using System;
using FlagSide = Source1.Mcv.Teams.FlagSide;

namespace Source1.Mcv;

// The model and skin of a flag, by the side that holds it. The flags of the Second World War are on a model of their own.
public sealed partial class CaptureFlag
{
	// The skins of the models with the flags of the Second World War. Number 2 is no one's flag, as on the other models.
	const int Ww2UsSkin = 0;
	const int GermanSkin = 1;
	const int SovietSkin = 3;
	static readonly Color ZombieTint = new( 0.55f, 0.7f, 0.45f );

	/// <summary>What the flag came with.</summary>
	Model _vietnamModel;
	/// <summary>Null until it has loaded, and if the game doesn't have it.</summary>
	Model _ww2Model;
	bool _hasSoughtWw2Model;

	// What the flag was last made to look like.
	int _shownSkin = -1;
	FlagSide _shownOwner = (FlagSide)(-1);
	Model _shownModel;

	void UpdateAppearance()
	{
		if ( !Renderer.IsValid() && MapFlagObject.IsValid() ) Renderer = MapFlagObject.GetComponentInChildren<SkinnedModelRenderer>( true );
		if ( !Renderer.IsValid() || Renderer.Model is not { IsError: false } model ) return;
		_vietnamModel ??= model;
		var usesWw2Model = Owner is FlagSide.German or FlagSide.Soviet || IsWw2Flag && Owner == FlagSide.US;
		if ( usesWw2Model && _ww2Model is null ) LoadWw2Model( _vietnamModel.ResourcePath );
		usesWw2Model &= _ww2Model is not null;
		var skin = Owner switch
		{
			FlagSide.US => usesWw2Model ? Ww2UsSkin : UsSkin,
			FlagSide.VC => VcSkin,
			FlagSide.German when usesWw2Model => GermanSkin,
			FlagSide.Soviet when usesWw2Model => SovietSkin,
			_ => NeutralSkin
		};
		if ( usesWw2Model != (model == _ww2Model) ) Renderer.Model = model = usesWw2Model ? _ww2Model : _vietnamModel;
		if ( skin == _shownSkin && Owner == _shownOwner && model == _shownModel ) return;
		if ( model != _shownModel ) Wave( model );
		(_shownSkin, _shownOwner, _shownModel) = (skin, Owner, model);
		ModelSkins.Set( Renderer, skin );
		Renderer.Tint = Owner == FlagSide.Zombies ? ZombieTint : Color.White;
	}

	/// <summary>Plays the cloth's only animation. Each model needs its own, so this runs again whenever the model changes.</summary>
	void Wave( Model model )
	{
		if ( Application.IsDedicatedServer ) return;
		var clips = model.AnimationClips();
		if ( ModelSequences.Of( model ).Get( "idle" ) is not { } sequence || clips.SequenceGraph( sequence ) is not { } graph ) return;
		Renderer.Animation.Graph = graph;
		Renderer.UseAnimGraph = true;
	}

	/// <summary>Loads the same kind of flag, tripod or pole, with the flags of the Second World War.</summary>
	/// <param name="path">The path of the model that the flag came with.</param>
	async void LoadWw2Model( string path )
	{
		if ( _hasSoughtWw2Model || path is null ) return;
		_hasSoughtWw2Model = true;
		var kind = path.Contains( "flag_stick", StringComparison.OrdinalIgnoreCase ) ? "stick" : "tripod";
		path = $"mount://{MountName}/models/entities/flag_{kind}_ww2.mdl.vmdl";
		if ( Sandbox.Mounting.Directory.Get( MountName )?.GetByPath( path ) is null ) return;
		var model = await ModelLoader.LoadAsync( path );
		if ( model is { IsError: false } ) _ww2Model = model;
	}
}
