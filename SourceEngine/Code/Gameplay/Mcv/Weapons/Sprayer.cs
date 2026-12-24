using System;

namespace Source1.Mcv;

/// <summary>A flamethrower or the chainsaw, whose motor runs on fuel while the player holds attack1.</summary>
public sealed class Sprayer : Firearm
{
	/// <summary>Whether it's a chainsaw, which cuts what is in reach. Otherwise it throws burning fuel.</summary>
	[Property] public bool Cuts { get; set; }
	/// <summary>Whether this is a flamethrower of the game's zombie mode.</summary>
	bool Zombies => Setup.Data is ScriptWeapon { ClassName: { } name } && name.EndsWith( "_zombie", StringComparison.OrdinalIgnoreCase );
	/// <summary>The game's own numbers for how far the flames reach, in units. In the zombie mode they reach twice as far.</summary>
	float FlameReach => Zombies ? 1024 : 512;
	/// <summary>The game's own numbers for how wide the flames spread. In the zombie mode they spread wider.</summary>
	float FlameSpread => Zombies ? 7 : 5;
	readonly Flames _flames = new();

	/// <summary>Whether the motor runs, or the flames burn.</summary>
	[Sync] bool Running { get; set; }
	/// <summary>Whether this machine shows it running.</summary>
	bool _shown;
	/// <summary>The sound that is looping now, and its name in the weapon's script.</summary>
	SoundHandle _loop;
	string _loopRole;
	/// <summary>The effects of the flames and of the idle motor or pilot light, and the muzzle that they are attached to.</summary>
	GameObject _flame, _idle, _anchor;

	protected override bool CanAim => false;
	// The scripts call the whole stream of fire a muzzle flash, and the clip of each burst asks for another one.
	internal override bool HasMuzzleFlash => false;

	public override void PrimaryAttack()
	{
		if ( IsHeld && !TakePrimaryAmmo( 1 ) )
		{
			Running = false;
			DryFire();
			return;
		}
		TimeSinceShoot = 0;
		Running = true;
		SetNextFire( PrimaryDelay );
		var aim = AimRay;
		if ( !Cuts )
		{
			Burn( aim.Position, aim.Forward );
			return;
		}
		var trace = MeleeWeapon.TraceSwing( this, aim, 72 );
		if ( trace.Hit ) ShootBullet( trace, Ballistics.Damage, Ballistics.Damage * 10, ["slash"], hitboxTags: false );
	}

	/// <summary>On the host: burns what is in the stream of fire.</summary>
	[Rpc.Host( NetFlags.OwnerOnly )]
	void Burn( Vector3 eye, Vector3 forward )
	{
		var trace = Scene.Trace.Ray( eye, eye ).IgnoreGameObjectHierarchy( AimIgnoreRoot )
			.WithoutTags( "trigger", "projectile", "playerclip" );
		_flames.Burn( trace, eye, forward, FlameReach, FlameSpread, Ballistics.Damage, PrimaryDelay, AttackInstigator, GameObject );
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		// A soldier has no key to let go of, so their burst ends when they stop firing.
		if ( Networking.IsHost && Running && !HasOwner && TimeSinceShoot > PrimaryDelay + 0.1f ) Running = false;
		if ( LocalPlayer && Running && (!Input.Down( "attack1" ) || !IsActive || !HasPrimaryAmmo()) ) Running = false;
		if ( Application.IsDedicatedServer ) return;
		if ( !IsActive || !WeaponModel.IsValid() )
		{
			Silence();
			return;
		}

		var view = WeaponModel as ViewModel;
		var mount = MountContent.OfWeapon( this );
		if ( WeaponModel.MuzzleGameObject is { IsValid: true } anchor && anchor != _anchor )
		{
			StopEffects();
			_anchor = anchor;
			var idleEffect = Cuts ? $"vietnam_weaponeffect_chainsaw_smoke_{(view is null ? "tp" : "fp")}" : "lpo50_flame_pilot";
			_idle = MountedEffects.Attach( idleEffect, anchor, mount );
		}
		if ( Running != _shown ) ShowRunning( view, mount );
		// The clip is one burst of fuel. It plays again and again while the trigger is held.
		if ( Running && view is not null && Clip( "ACT_VM_PRIMARYATTACK" ) is { } burst && view.Current != burst ) view.OnThrow( burst );
		string role = null;
		if ( Cuts ) role = "special3";
		else if ( Running ) role = "special1";
		Loop( role );
	}

	/// <summary>Shows and plays the start or the end of a burst.</summary>
	void ShowRunning( ViewModel view, string mount )
	{
		_shown = Running;
		if ( Running )
		{
			if ( !Cuts )
			{
				Sounds.PlayWeaponSound( this, "single_shot" );
				if ( _anchor.IsValid() ) _flame = MountedEffects.Attach( Script?.Flash ?? "lpo50_flame", _anchor, mount );
			}
			PostWeaponEvent( WeaponEvents.Attack );
			return;
		}
		Sounds.PlayWeaponSound( this, Cuts ? "single_shot" : "special2" );
		if ( _flame.IsValid() ) ITemporaryEffect.DisableLoopingEffects( _flame );
		_flame = null;
		if ( Clip( "ACT_VM_RECOIL1" ) is { } stop ) view?.OnThrow( stop );
	}

	/// <summary>Loops the sound with this name in the weapon's script, or nothing for null.</summary>
	void Loop( string role )
	{
		if ( role == _loopRole ) return;
		_loop?.Stop();
		_loop = role is not null && Sounds.WeaponSound( this, role ) is { } sound ? Sounds.PlayWeaponSound( this, sound ) : null;
		_loopRole = role;
	}

	/// <summary>Ends the flames and the effect of the idle motor.</summary>
	void StopEffects()
	{
		if ( _flame.IsValid() ) ITemporaryEffect.DisableLoopingEffects( _flame );
		if ( _idle.IsValid() ) ITemporaryEffect.DisableLoopingEffects( _idle );
		_flame = _idle = _anchor = null;
	}

	/// <summary>Ends all effects and sounds, for a weapon that isn't in anyone's hands.</summary>
	void Silence()
	{
		StopEffects();
		Loop( null );
		_shown = false;
	}

	protected override void OnDisabled()
	{
		if ( !IsProxy ) Running = false;
		Silence();
		base.OnDisabled();
	}
}
