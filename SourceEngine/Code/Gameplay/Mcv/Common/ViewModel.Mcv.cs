namespace Source1;

/// <summary>
/// What a view model can do differently for one game. By default these members change nothing. Military Conflict: Vietnam's WeaponViewModel
/// overrides them.
/// </summary>
public partial class ViewModel
{
	/// <summary>The clips of the weapon's other use, or null for a weapon without one.</summary>
	WeaponClips _switchedClips;

	/// <summary>The name of the clip that an additive action plays over, or null for the idle.</summary>
	internal virtual string ActionBaseFor( ModelSequences sequences, string clip ) => null;
	/// <summary>Adjusts the clips that were found by the activities all games share, for a game with activities of its own.</summary>
	internal virtual WeaponClips ConfigureClips( Model model, WeaponClips clips ) => clips;
	/// <summary>
	/// Finds the clips of a weapon's other use, such as a launcher under a rifle's barrel. Null for a weapon without one.
	/// </summary>
	internal virtual WeaponClips ResolveSwitchedClips( Model model ) => null;
	/// <summary>Whether a weapon waits for its bolt or pump before it can fire again.</summary>
	internal virtual bool PumpSetsFireRate => true;
	/// <summary>Whether the weapon's bolt or pump is worked after the shot that was just fired.</summary>
	private protected virtual bool PumpsAfterShot => true;
	/// <summary>
	/// Whether the reload of an empty gun that otherwise loads shell by shell loads a whole clip and closes the bolt, so that no clip has
	/// to follow it.
	/// </summary>
	private protected virtual bool EmptyReloadIsWhole => false;

	/// <summary>The renderer of the body that the arms belong to. Null in the first frames, before the view model knows its weapon.</summary>
	private protected virtual SkinnedModelRenderer Wearer => _weapon?.Holder?.Renderer;

	/// <summary>Whether the reload that is playing is such a whole one.</summary>
	bool EndsWithEmptyReload => EmptyReloadIsWhole && _clips.Incremental && _clips.EmptyReload is not null && Current == _clips.EmptyReload;

	/// <summary>Ejects a casing from an attachment of the view model, by the attachment's name.</summary>
	internal void EjectShell( string model, string attachment ) => EjectShell( new ShellEjection( model, attachment ) );
	/// <summary>Ejects a casing from the attachment that it names.</summary>
	internal void EjectShell( ShellEjection shell ) => EjectShell( shell, NamedAttachment( shell.Attachment ) );

	/// <summary>
	/// The sequence of an action that is a masked clip over the idle instead of an additive one, or null for any other. A shot that also
	/// moves a part to a pose of its own, such as a bowstring, is one. Always null before the view model has an animation: a weapon's setup
	/// asks the view model of its prefab, which never has one.
	/// </summary>
	private protected SourceModelSequenceData MaskedAction( ModelSequences lookup, string name ) =>
		_animation is { UseActionGrids: true } && name != _clips.Idle
			&& lookup.Get( name ) is { Delta: false, BoneMask: not null } part ? part : null;

	/// <summary>
	/// Sets the pose that each action plays over. The actions of a weapon with a second use play over the idle of the use they belong to,
	/// whichever one the weapon is set to now.
	/// </summary>
	void SetActionBases( ModelSequences lookup )
	{
		if ( _switchedClips is not null ) _animation.ActionBase = _plainClips.Idle;
		foreach ( var name in _animation.ActionLayers.Keys )
			if ( ActionBaseFor( lookup, name ) is { } pose ) _animation.ActionBases[name] = pose;
	}

	/// <summary>Changes to the clips of the weapon's other use, or back to its own.</summary>
	/// <param name="clip">The clip to play on the way, or null for the idle.</param>
	internal void OnSwitched( string clip )
	{
		if ( _plainClips is null || _animation is null ) return;
		_reloading = false;
		_reloadFinish = null;
		_pumpAfterShot = false;
		SelectClips();
		IsIncremental = _clips.Incremental;
		ResetBurst();
		Play( clip ?? IdleClip );
	}
}
