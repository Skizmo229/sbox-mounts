using System;

namespace Source1.Mcv;

/// <summary>
/// The longer draw animation that nearly every weapon has, in which the holder checks the weapon over or pulls it free. The game plays
/// it once, the first time a weapon is brought out, for a player who hasn't moved since they spawned. Here the player has to stand still.
/// </summary>
sealed class FirstDraw
{
	/// <summary>The holder counts as standing still below this speed, in units a second.</summary>
	const float Still = 20;
	/// <summary>Whether the weapon has been brought out before, and whether the long draw plays this time.</summary>
	bool _used, _plays;
	/// <summary>Seconds the usual draw takes, and seconds the long one does. 0 while unknown.</summary>
	float _usual, _length;

	/// <summary>Decides whether the long draw plays. Call it as the weapon is brought out, before its viewmodel is made.</summary>
	public void Begin( Weapon weapon )
	{
		if ( _usual > 0 ) weapon.DeployTime = _usual;
		_usual = _length = 0;
		// The gun that is left when a player drops the other one of a pair was in their hand already.
		_plays = !_used && weapon.HasOwner && !weapon.Owner.IsProxy && weapon.Owner.Velocity.Length < Still
			&& weapon is not Firearm { IsLeftOver: true };
		_used = true;
	}

	/// <summary>
	/// Keeps the holder from doing anything else until the long draw is over. Runs each frame, as the weapon's own setup can come in later
	/// and write the usual time.
	/// </summary>
	public void Update( Weapon weapon )
	{
		if ( !_plays || _length <= 0 || weapon.DeployTime == _length ) return;
		_usual = weapon.DeployTime;
		weapon.DeployTime = _length;
	}

	/// <summary>The clip of the long draw, or null for the usual draw.</summary>
	public string Clip( Weapon weapon )
	{
		if ( !_plays || weapon is { UsesPrimaryClip: true, Clip1: 0 } ) return null;
		if ( (weapon.WeaponModel as ViewModel)?.Renderer?.Model is not { IsError: false } model ) return null;
		var clip = WeaponViewModel.Clip( ModelSequences.Of( model ), Activity );
		if ( clip is not null ) _length = WeaponClips.Duration( model, clip );
		return clip;
	}

	internal const string Activity = "ACT_VM_FIRSTDRAW";
	internal bool Plays => _plays;
}
