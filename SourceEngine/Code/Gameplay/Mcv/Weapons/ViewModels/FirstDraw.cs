using System;

namespace Source1.Mcv;

/// <summary>
/// The longer draw animation of nearly every weapon, in which the holder checks it over or pulls it free. The game plays it once, the first
/// time a weapon is drawn, for a player who hasn't moved since they spawned. Here the player only has to stand still.
/// </summary>
sealed class FirstDraw
{
	/// <summary>In inches per second.</summary>
	const float MaxStandingSpeed = 20;
	internal const string Activity = "ACT_VM_FIRSTDRAW";
	bool _wasDrawn;
	/// <summary>Whether this draw is the long one.</summary>
	bool _isPlaying;
	/// <summary>In seconds. 0 while unknown.</summary>
	float _normalDeployTime, _firstDrawTime;

	internal bool IsPlaying => _isPlaying;

	/// <summary>Decides whether the long draw plays. Call it when the weapon is drawn, before its view model is made.</summary>
	public void Begin( Weapon weapon )
	{
		if ( _normalDeployTime > 0 ) weapon.DeployTime = _normalDeployTime;
		_normalDeployTime = _firstDrawTime = 0;
		// The gun that is left when a player drops the other one of a pair was in their hand already.
		_isPlaying = !_wasDrawn && weapon.HasOwner && !weapon.Owner.IsProxy && weapon.Owner.Velocity.Length < MaxStandingSpeed
			&& weapon is not Firearm { IsFromSplitPair: true };
		_wasDrawn = true;
	}

	/// <summary>Keeps the holder busy during the long draw. Runs every frame, as the weapon's setup can write the usual time.</summary>
	public void Update( Weapon weapon )
	{
		if ( !_isPlaying || _firstDrawTime <= 0 || weapon.DeployTime == _firstDrawTime ) return;
		_normalDeployTime = weapon.DeployTime;
		weapon.DeployTime = _firstDrawTime;
	}

	/// <summary>The clip of the long draw, or null for the usual one.</summary>
	public string SelectClip( Weapon weapon )
	{
		if ( !_isPlaying || weapon is { UsesPrimaryClip: true, Clip1: 0 } ) return null;
		if ( (weapon.WeaponModel as ViewModel)?.Renderer?.Model is not { IsError: false } model ) return null;
		var clip = WeaponViewModel.FindClip( ModelSequences.Of( model ), Activity );
		if ( clip is not null ) _firstDrawTime = WeaponClips.Duration( model, clip );
		return clip;
	}
}
