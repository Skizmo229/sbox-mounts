using System;

namespace Source1.Mcv;

/// <summary>
/// Binoculars, raised with attack2. With those of a radio operator, attack1 calls a <see cref="Strike"/> on whatever they point at.
/// </summary>
public sealed class Binoculars : Firearm
{
	/// <summary>In seconds, as the game's vietnam_airstrike_cooldown.</summary>
	const float StrikeCooldown = 45;
	/// <summary>How far up the binoculars have to be to look through them, from 0 to 1.</summary>
	const float RaisedFraction = 0.9f;

	[Group( "Military Conflict: Vietnam" )]
	[ConVar( "mcv_binoculars_all_strikes", ConVarFlags.Saved | ConVarFlags.Replicated | ConVarFlags.Server | ConVarFlags.GameSetting,
		Help = "US and VC binoculars call all four strikes, instead of air strikes for the US and artillery for the VC." )]
	public static bool AllStrikes { get; set; }

	/// <summary>The strike to call, or the first one if there is a choice. None for plain binoculars.</summary>
	[Property] public Strike.Kinds StrikeKind { get; set; }
	/// <summary>
	/// Whether the player can switch between strikes, as with the US and Viet Cong binoculars. Those have a cooldown. The others have a
	/// limited number of calls instead.
	/// </summary>
	[Property] public bool CanChangeStrike { get; set; }
	/// <summary>Index of the chosen strike in the list of available ones.</summary>
	[Sync] public int StrikeIndex { get; set; }

	TimeUntil _nextStrike;
	readonly StrikeReadout _readout = new();

	/// <summary>The US calls aircraft and the Viet Cong artillery. With all four, a side's own two still come first.</summary>
	Strike.Kinds[] AvailableStrikes
	{
		get
		{
			if ( StrikeKind == Strike.Kinds.Napalm )
				return AllStrikes
					? [Strike.Kinds.Napalm, Strike.Kinds.Phosphorus, Strike.Kinds.Artillery, Strike.Kinds.Barrage]
					: [Strike.Kinds.Napalm, Strike.Kinds.Phosphorus];
			return AllStrikes
				? [Strike.Kinds.Artillery, Strike.Kinds.Barrage, Strike.Kinds.Napalm, Strike.Kinds.Phosphorus]
				: [Strike.Kinds.Artillery, Strike.Kinds.Barrage];
		}
	}

	internal Strike.Kinds CurrentStrike => !CanChangeStrike ? StrikeKind : AvailableStrikes[StrikeIndex % AvailableStrikes.Length];

	bool IsRaised => AimFraction > RaisedFraction;

	protected override void OnUpdate()
	{
		base.OnUpdate();
		// Raised binoculars would fill the view with their own eyepieces, so the viewmodel is hidden.
		if ( ViewModel.IsValid() ) ViewModel.Tags.Set( "sniper_scoped", IsRaised );
		// Binoculars have nothing to reload, so reload works without use too, as the game's own hint says.
		if ( IsLocalPlayer && CanChangeStrike && Input.Pressed( "reload" ) && !Input.Down( "use" )
			&& !IsBusy && NextPrimaryFire <= 0 ) CycleMode();
		UpdateReadout();
	}

	protected override void OnHolstered()
	{
		_readout.Remove();
		base.OnHolstered();
	}

	protected override void OnDisabled()
	{
		_readout.Remove();
		base.OnDisabled();
	}

	protected override void OnDestroy()
	{
		_readout.Remove();
		base.OnDestroy();
	}

	protected override bool CanCycleMode => CanChangeStrike;
	protected override string CustomModeHint => CanChangeStrike ? "strike type" : null;

	protected override void CycleMode()
	{
		StrikeIndex = (StrikeIndex + 1) % AvailableStrikes.Length;
		PlayAction( FindClip( "ACT_VM_FIREMODE" ), 0.5f );
	}

	public override bool CanPrimaryAttack() => CurrentStrike != Strike.Kinds.None && IsRaised && base.CanPrimaryAttack();

	public override void PrimaryAttack()
	{
		SetNextFire( 1 );
		var refusal = FindRefusal( out var target );
		if ( refusal is null && !CanChangeStrike && !TakePrimaryAmmo( 1 ) ) refusal = "No strikes left";
		if ( refusal is not null )
		{
			Hint.Show( Scene, refusal );
			DryFire();
			return;
		}
		CallStrike( target, CurrentStrike );
		Hint.Show( Scene, $"{StrikeProfile.Get( CurrentStrike ).Title} called in" );
		if ( CanChangeStrike ) _nextStrike = StrikeCooldown;
	}

	/// <summary>Why no strike can be called now, in the game's own words. Null if one can.</summary>
	/// <param name="target">What the binoculars point at.</param>
	string FindRefusal( out Vector3 target )
	{
		var trace = Scene.Trace.Ray( AimRay, 30000 ).IgnoreGameObjectHierarchy( AimIgnoreRoot ).WithoutTags( TraceTags.NonTarget ).Run();
		target = trace.EndPosition;
		if ( CanChangeStrike && _nextStrike > 0 ) return $"Next strike available in {MathF.Ceiling( _nextStrike.Relative )} seconds.";
		// As in the game, a strike can be called on anything but the sky, even on roofs and walls. The rounds then hit the roof above it.
		if ( !trace.Hit || trace.HasTag( "source1_sky" ) ) return "Invalid Position";
		if ( StrikeBlocker.IsBlocked( Scene, trace.EndPosition ) ) return "Airstrike is blocked here.";
		return null;
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	void CallStrike( Vector3 target, Strike.Kinds kind ) => Strike.Call( kind, target, AttackInstigator, MountContent.OfWeapon( this ) );

	void UpdateReadout()
	{
		if ( !IsLocalPlayer || CurrentStrike == Strike.Kinds.None || Inventory.IsValid() && Inventory.ActiveItem != this )
		{
			_readout.Remove();
			return;
		}
		// The lines about keys would only repeat the weapon's card.
		var showsKeys = !WeaponCardSystem.ShowsKeysOf( this );
		string state = null, changeHint = null;
		if ( IsRaised ) state = FindRefusal( out _ ) ?? $"Press [{WeaponKeys.KeyName( "attack1" )}] to call it in.";
		else if ( showsKeys ) state = $"Press [{WeaponKeys.KeyName( "attack2" )}] to zoom.";
		if ( CanChangeStrike && showsKeys ) changeHint = $"Press [{WeaponKeys.KeyName( "reload" )}] to change strike type.";
		_readout.Show( Scene, StrikeProfile.Get( CurrentStrike ).Title, state, changeHint );
	}
}
