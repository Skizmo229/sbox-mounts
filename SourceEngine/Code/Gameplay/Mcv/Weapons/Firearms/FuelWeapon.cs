using System;

namespace Source1.Mcv;

/// <summary>A flamethrower or the chainsaw. It runs on fuel for as long as attack1 is held.</summary>
public sealed class FuelWeapon : Firearm
{
	internal const float ChainsawReach = 72;

	/// <summary>Whether it's the chainsaw, which cuts what is in reach. Otherwise it's a flamethrower.</summary>
	[Property] public bool IsChainsaw { get; set; }
	[Sync] bool IsRunning { get; set; }

	readonly FlameJet _flames = new();
	/// <summary>The last <see cref="IsRunning"/> that this machine has shown.</summary>
	bool _wasRunning;
	SoundHandle _loopSound;
	/// <summary>The name of <see cref="_loopSound"/> in the weapon's script.</summary>
	string _loopRole;
	GameObject _flameEffect;
	/// <summary>The chainsaw's smoke.</summary>
	GameObject _exhaust;
	GameObject _muzzle;

	bool IsZombieVersion =>
		Setup.Data is WeaponScriptData { ClassName: { } name } && name.EndsWith( "_zombie", StringComparison.OrdinalIgnoreCase );
	// The game's own numbers for the range and the spread of the flames.
	float FlameReach => IsZombieVersion ? 1024 : 512;
	float FlameSpreadDegrees => IsZombieVersion ? 7 : 5;

	protected override bool CanAim => false;
	// The scripts name the whole jet of fire as the muzzle flash, and the animation of each burst would add another one.
	internal override bool HasMuzzleFlash => false;

	protected override void OnUpdate()
	{
		base.OnUpdate();
		// A soldier doesn't let go of a key, so their burst ends when the shots stop.
		if ( Networking.IsHost && IsRunning && !HasOwner && TimeSinceShoot > PrimaryDelay + 0.1f ) IsRunning = false;
		if ( IsLocalPlayer && IsRunning && (!Input.Down( "attack1" ) || !IsActive || !HasPrimaryAmmo()) ) IsRunning = false;
		if ( Application.IsDedicatedServer ) return;
		if ( !IsActive || !WeaponModel.IsValid() )
		{
			StopAll();
			return;
		}

		var view = WeaponModel as ViewModel;
		var mount = MountContent.OfWeapon( this );
		if ( WeaponModel.MuzzleGameObject is { IsValid: true } muzzle && muzzle != _muzzle )
		{
			StopEffects();
			_muzzle = muzzle;
			if ( IsChainsaw )
				_exhaust = MountedEffects.Attach( $"vietnam_weaponeffect_chainsaw_smoke_{(view is null ? "tp" : "fp")}", muzzle, mount );
		}
		if ( IsRunning != _wasRunning ) OnRunningChanged( view, mount );
		// The animation covers one burst of fuel and repeats while attack1 is held.
		if ( IsRunning && view is not null && FindClip( "ACT_VM_PRIMARYATTACK" ) is { } burst && view.Current != burst )
			view.OnThrow( burst );
		string role = null;
		if ( IsChainsaw ) role = "special3";
		else if ( IsRunning ) role = "special1";
		PlayLoop( role );
	}

	protected override void OnDisabled()
	{
		if ( !IsProxy ) IsRunning = false;
		StopAll();
		base.OnDisabled();
	}

	public override void PrimaryAttack()
	{
		if ( IsHeld && !TakePrimaryAmmo( 1 ) )
		{
			IsRunning = false;
			DryFire();
			return;
		}
		TimeSinceShoot = 0;
		IsRunning = true;
		SetNextFire( PrimaryDelay );
		var aim = AimRay;
		if ( !IsChainsaw )
		{
			BurnTargets( aim.Position, aim.Forward );
			return;
		}
		var trace = MeleeWeapon.TraceSwing( this, aim, ChainsawReach );
		if ( !trace.Hit ) return;
		var damage = Ballistics.Damage * GetVictimDamageScale( trace.GameObject );
		ShootBullet( trace, damage, damage * 10, ["slash"], hitboxTags: false );
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	void BurnTargets( Vector3 eye, Vector3 forward )
	{
		var trace = Scene.Trace.Ray( eye, eye ).IgnoreGameObjectHierarchy( AimIgnoreRoot ).WithoutTags( TraceTags.NonTarget );
		var burst = new FlameJet.Burst( eye, forward, FlameReach, FlameSpreadDegrees, Ballistics.Damage, PrimaryDelay )
			{ GetVictimDamageScale = GetVictimDamageScale };
		_flames.DamageTargets( trace, burst, AttackInstigator, GameObject );
	}

	void OnRunningChanged( ViewModel view, string mount )
	{
		_wasRunning = IsRunning;
		if ( IsRunning )
		{
			if ( !IsChainsaw )
			{
				Sounds.PlayWeaponSound( this, "single_shot" );
				if ( _muzzle.IsValid() ) _flameEffect = MountedEffects.Attach( Script?.Flash ?? "lpo50_flame", _muzzle, mount );
			}
			PostWeaponEvent( WeaponEvents.Attack );
			return;
		}
		Sounds.PlayWeaponSound( this, IsChainsaw ? "single_shot" : "special2" );
		if ( _flameEffect.IsValid() ) ITemporaryEffect.DisableLoopingEffects( _flameEffect );
		_flameEffect = null;
		if ( FindClip( "ACT_VM_RECOIL1" ) is { } stop ) view?.OnThrow( stop );
	}

	/// <param name="role">The sound's name in the weapon's script, or null for silence.</param>
	void PlayLoop( string role )
	{
		if ( role == _loopRole ) return;
		_loopSound?.Stop();
		_loopSound = role is not null && Sounds.WeaponSound( this, role ) is { } sound ? Sounds.PlayWeaponSound( this, sound ) : null;
		_loopRole = role;
	}

	void StopEffects()
	{
		if ( _flameEffect.IsValid() ) ITemporaryEffect.DisableLoopingEffects( _flameEffect );
		if ( _exhaust.IsValid() ) ITemporaryEffect.DisableLoopingEffects( _exhaust );
		_flameEffect = _exhaust = _muzzle = null;
	}

	void StopAll()
	{
		StopEffects();
		PlayLoop( null );
		_wasRunning = false;
	}
}
