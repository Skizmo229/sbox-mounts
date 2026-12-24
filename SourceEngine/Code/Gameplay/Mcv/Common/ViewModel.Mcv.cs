namespace Source1;

/// <summary>What Military Conflict: Vietnam's view models (<see cref="Mcv.WeaponViewModel"/>) do differently from the other games'.</summary>
public partial class ViewModel
{
	WeaponClips _switchedClips;

	/// <summary>The clip an additive action plays over, when that isn't the idle.</summary>
	internal virtual string ActionBaseFor( ModelSequences sequences, string clip ) => null;
	/// <summary>Adjusts the clips found by the shared activities, for a game with its own.</summary>
	internal virtual WeaponClips ConfigureClips( Model model, WeaponClips clips ) => clips;
	/// <summary>The clips of a weapon's other use, such as a launcher under a rifle's barrel. Null for a weapon without one.</summary>
	internal virtual WeaponClips ResolveSwitchedClips( Model model ) => null;
	/// <summary>Whether a weapon waits for its bolt or pump before it can fire again.</summary>
	internal virtual bool PumpSetsFireRate => true;
	private protected virtual bool PumpsAfterShot => true;
	/// <summary>Whether a shell-by-shell gun's empty reload loads a whole clip and closes the bolt, so nothing has to follow it.</summary>
	private protected virtual bool EmptyReloadIsWhole => false;

	/// <summary>The body that the arms belong to.</summary>
	private protected virtual SkinnedModelRenderer Wearer => _weapon.Holder?.Renderer;

	bool EndsWithEmptyReload => EmptyReloadIsWhole && _clips.Incremental && _clips.EmptyReload is not null && Current == _clips.EmptyReload;

	internal void EjectShell( string model, string attachment ) => EjectShell( new ShellEjection( model, attachment ) );
	internal void EjectShell( ShellEjection shell ) => EjectShell( shell, NamedAttachment( shell.Attachment ) );

	/// <summary>
	/// A shot that also moves a part outright, such as a bowstring, is a masked clip over the idle instead of an additive one. None is until
	/// there is an animation: a weapon's setup asks its prefab's view model, which never has one.
	/// </summary>
	private protected SourceModelSequenceData MaskedAction( ModelSequences lookup, string name ) =>
		_animation is { UseActionGrids: true } && name != _clips.Idle && lookup.Get( name ) is { Delta: false, BoneMask: not null } part ? part : null;

	/// <summary>A weapon with a second use keeps its own idle under its own actions, whichever it's set to now.</summary>
	void SetActionBases( ModelSequences lookup )
	{
		if ( _switchedClips is not null ) _animation.ActionBase = _plainClips.Idle;
		foreach ( var name in _animation.ActionLayers.Keys )
			if ( ActionBaseFor( lookup, name ) is { } pose ) _animation.ActionBases[name] = pose;
	}

	/// <summary>Takes up the clips of the weapon's other use, or goes back to its own, playing <paramref name="clip"/> on the way.</summary>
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
