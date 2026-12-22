using System;

namespace Source1.Mcv;

/// <summary>
/// The longer draw nearly every weapon has, checking it over or pulling it free. The game plays it once, the first time a weapon is
/// brought out, for someone who hasn't moved since they spawned. Here they have to stand still.
/// </summary>
sealed class FirstDraw
{
	const float Still = 20;
	bool _used, _plays;
	float _usual, _length;

	/// <summary>Called as the weapon is brought out, before its view model is made.</summary>
	public void Begin( Weapon weapon )
	{
		if ( _usual > 0 ) weapon.DeployTime = _usual;
		_usual = _length = 0;
		// What's left of a pair was in hand already.
		_plays = !_used && weapon.HasOwner && !weapon.Owner.IsProxy && weapon.Owner.Velocity.Length < Still && weapon is not Firearm { IsLeftOver: true };
		_used = true;
	}

	/// <summary>Its holder can't do anything else until it's over. The weapon's own setup can come in later and write the usual time.</summary>
	public void Update( Weapon weapon )
	{
		if ( !_plays || _length <= 0 || weapon.DeployTime == _length ) return;
		_usual = weapon.DeployTime;
		weapon.DeployTime = _length;
	}

	/// <summary>The clip, or null for the usual draw.</summary>
	public string Clip( Weapon weapon )
	{
		if ( !_plays || weapon is { UsesPrimaryClip: true, Clip1: 0 } || (weapon.WeaponModel as ViewModel)?.Renderer?.Model is not { IsError: false } model ) return null;
		var clip = WeaponViewModel.Clip( ModelSequences.Of( model ), Activity );
		if ( clip is not null ) _length = WeaponClips.Duration( model, clip );
		return clip;
	}

	internal const string Activity = "ACT_VM_FIRSTDRAW";
	internal bool Plays => _plays;
}
