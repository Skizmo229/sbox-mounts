namespace Source1.Mcv;

/// <summary>
/// The long trigger pull of a revolver in double action. Pulling the trigger cocks the hammer first, so the shot comes after a moment, and
/// only if the trigger is still held then.
/// </summary>
public partial class Firearm
{
	/// <summary>Seconds from the click to the shot, as in the game.</summary>
	const float TriggerPullTime = 0.1675f;

	/// <summary>When the hammer falls. Null while the trigger isn't being pulled.</summary>
	TimeUntil? _hammerFalls;

	bool HasLongTriggerPull => FireMode == FireModes.DoubleAction && !GrenadeMode;

	/// <summary>Begins a trigger pull with a click, and ends it if the trigger is let go too early.</summary>
	void UpdateTriggerPull()
	{
		if ( _hammerFalls is null )
		{
			if ( HasLongTriggerPull && IsTriggerClicked && CanPrimaryAttack() && !IsDeploying ) BeginTriggerPull();
			return;
		}
		if ( HasLongTriggerPull && Input.Down( "attack1" ) && CanPrimaryAttack() ) return;
		_hammerFalls = null;
		if ( WeaponModel is ViewModel view ) view.OnThrow( view.Idle );
	}

	void BeginTriggerPull()
	{
		_hammerFalls = TriggerPullTime;
		// The left gun of a pair fires while the count of rounds is odd.
		var clip = (IsPair && Clip1 % 2 != 0 ? FindClip( "ACT_VM_HAULBACK2" ) : null) ?? FindClip( "ACT_VM_HAULBACK" );
		if ( clip is not null ) (WeaponModel as ViewModel)?.OnThrow( clip );
	}

	bool IsTriggerClicked => !_bashHeld && base.WantsPrimaryAttack();

	// With an empty gun the click is heard at once.
	protected override bool WantsPrimaryAttack() =>
		HasLongTriggerPull && HasPrimaryAmmo() ? _hammerFalls is { } remaining && remaining <= 0 : IsTriggerClicked;
}
