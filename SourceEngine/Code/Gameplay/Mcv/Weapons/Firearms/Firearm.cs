namespace Source1.Mcv;

/// <summary>
/// A gun of Military Conflict: Vietnam. Its numbers come from the game's weapon script (<see cref="WeaponScriptData"/>). This file has what
/// runs every frame and when the gun changes hands. Each of the other files named Firearm.*.cs has one thing that the gun can do.
/// </summary>
public partial class Firearm : Csgo.Firearm
{
	protected WeaponScriptData Script => Setup.Data as WeaponScriptData;
	protected bool IsLocalPlayer => HasOwner && !NpcControlled && !Owner.IsProxy;

	readonly WorldModelAppearance _worldAppearance = new();
	readonly StrafeLean _lean = new();
	readonly MovementSlowdown _slowdown = new();
	readonly FirstDraw _firstDraw = new();
	/// <summary>When the hands are free again to shoot, aim or reload.</summary>
	TimeUntil _busyEnds;
	private protected bool IsBusy => _busyEnds > 0;

	protected override void OnUpdate()
	{
		base.OnUpdate();
		ApplyGrenadeMode();
		_worldAppearance.Update( this );
		_firstDraw.Update( this );
		UpdateShotEffects();
		if ( !IsLocalPlayer || !IsActive || Script is not { } script )
		{
			ResetHeldState();
			return;
		}

		UpdateHandling( script );
		UpdateSights( script );
		MuzzleFlashParticle = AimFraction > 0.5f ? script.AimedFlash ?? script.Flash : script.Flash;
		if ( WeaponModel is WeaponViewModel view ) view.AimFraction = AimFraction;
		_scope.Update( this, script );
		UpdateSprintFov();
		UpdateRecoil( ActiveScript );
		UpdateWalkSway();
		_lean.Update( Owner, script.Mass, _aiming );
	}

	/// <summary>Runs every frame for the player who holds the gun.</summary>
	void UpdateHandling( WeaponScriptData script )
	{
		ApplyFireMode( script );
		if ( !IsDeploying ) ShowKeyHint( script );
		UpdateAirborneSpread( script );
		UpdateBipod();
		UpdateBash();
		UpdateNearWall( script );
		UpdateMoveSpeed( script );
	}

	protected override void OnControl()
	{
		if ( IsLocalPlayer && Script is { } script ) HandleUseKeys( script );
		base.OnControl();
	}

	protected override void OnEquipped()
	{
		_firstDraw.Begin( this );
		base.OnEquipped();
		Foley.PlayForOthers( this, "player_deploy" );
		Foley.PlayForOthers( this, "player_grenade_on" );
	}

	protected override void OnHolstered()
	{
		ResetHeldState();
		HumanWeaponPose.SelectAttack( this, Holder?.Renderer, false );
		Foley.PlayForOthers( this, "player_holster" );
		base.OnHolstered();
	}

	protected override void OnDisabled()
	{
		ResetHeldState();
		_muzzleLight.Remove();
		base.OnDisabled();
	}

	protected override void OnDestroy()
	{
		ResetHeldState();
		_muzzleLight.Remove();
		base.OnDestroy();
	}

	/// <summary>Clears all state of a gun in hand. Runs every frame while the gun isn't in this player's hands.</summary>
	protected virtual void ResetHeldState()
	{
		_aimFraction = 0;
		_aiming = _sprintCanceledAim = false;
		_lean.Reset();
		if ( WeaponModel is WeaponViewModel view ) view.AimFraction = 0;
		_scope.Close();
		_recoilTimeLeft = _sustainedFireTime = _recoilRampTime = _sprintFraction = _pushBack = _crosshairGrowth = 0;
		ResetHandling();
	}

	void ResetHandling()
	{
		_busyEnds = 0;
		_bashImpact = null;
		_nearWall = false;
		_bashHeld = _specialHeld = _usePressedAlone = _zoomTapped = false;
		_airborneSpread = 0;
		if ( !IsProxy ) BipodDown = false;
		_slowdown.Restore();
	}

	public override bool CanPrimaryAttack() => !IsBusy && !_nearWall && _overheatEnds <= 0 && base.CanPrimaryAttack();
	protected override bool WantsPrimaryAttack() => !_bashHeld && base.WantsPrimaryAttack();
}
