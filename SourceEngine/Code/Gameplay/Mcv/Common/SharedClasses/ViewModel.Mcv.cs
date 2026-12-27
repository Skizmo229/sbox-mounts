namespace Source1;

// What a view model can do differently for one game. The virtual members change nothing by default. WeaponViewModel of Military Conflict:
// Vietnam overrides them. A weapon's "alternate mode" is its other use, such as the launcher under a rifle's barrel, which has clips of its
// own on the same view model.
public partial class ViewModel
{
	WeaponClips _alternateModeClips;

	/// <summary>The clip that an additive action plays over, or null for the idle.</summary>
	internal virtual string GetActionBase( ModelSequences sequences, string clip ) => null;
	/// <summary>Changes the clips that were found by the activities all games share, for a game with activities of its own.</summary>
	internal virtual WeaponClips ConfigureClips( Model model, WeaponClips clips ) => clips;
	/// <summary>Null for a weapon without an alternate mode.</summary>
	internal virtual WeaponClips ResolveAlternateModeClips( Model model ) => null;
	/// <summary>Whether a weapon waits for its bolt or pump before it can fire again.</summary>
	internal virtual bool PumpSetsFireRate => true;
	/// <summary>Whether the bolt or pump is worked after the shot that was just fired.</summary>
	private protected virtual bool PumpsAfterShot => true;
	/// <summary>Whether the reload of an empty gun fills it and closes the bolt at once, even if other reloads go round by round.</summary>
	private protected virtual bool EmptyReloadFillsMagazine => false;
	/// <summary>The body that the arms belong to. Null in the first frames, before the view model knows its weapon.</summary>
	private protected virtual SkinnedModelRenderer ArmsBodyRenderer => _weapon?.Holder?.Renderer;

	bool IsPlayingFullReload =>
		EmptyReloadFillsMagazine && _clips.Incremental && _clips.EmptyReload is not null && Current == _clips.EmptyReload;

	internal void EjectShell( string model, string attachment ) => EjectShell( new ShellEjection( model, attachment ) );
	internal void EjectShell( ShellEjection shell ) => EjectShell( shell, NamedAttachment( shell.Attachment ) );

	/// <summary>
	/// The sequence of an action that plays as a masked clip over the idle, such as a shot that also moves a bowstring to a pose of its
	/// own. Null for the usual additive actions, and for the view model of a prefab, which has no animation.
	/// </summary>
	private protected SourceModelSequenceData FindMaskedAction( ModelSequences lookup, string name ) =>
		_animation is { UseActionGrids: true } && name != _clips.Idle
			&& lookup.Get( name ) is { Delta: false, BoneMask: not null } part ? part : null;

	/// <summary>Actions of the alternate mode play over that mode's idle, whichever mode the weapon is in.</summary>
	void SetActionBases( ModelSequences lookup )
	{
		if ( _alternateModeClips is not null ) _animation.ActionBase = _plainClips.Idle;
		foreach ( var name in _animation.ActionLayers.Keys )
			if ( GetActionBase( lookup, name ) is { } pose ) _animation.ActionBases[name] = pose;
	}

	/// <param name="clip">The clip to play on the way, or null for the idle.</param>
	internal void OnModeSwitched( string clip )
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
