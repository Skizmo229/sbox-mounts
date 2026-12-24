using System;

namespace Source1.Mcv;

/// <summary>Flamethrowers and the chainsaw: a motor that runs on fuel while attack1 is held.</summary>
public sealed class Sprayer : Firearm
{
	/// <summary>The chainsaw cuts what's in reach. The rest throw burning fuel.</summary>
	[Property] public bool Cuts { get; set; }
	// The game's own settings. The zombie mode's flamethrowers reach twice as far, and wider.
	bool Zombies => Setup.Data is ScriptWeapon { ClassName: { } name } && name.EndsWith( "_zombie", StringComparison.OrdinalIgnoreCase );
	float FlameReach => Zombies ? 1024 : 512;
	float FlameSpread => Zombies ? 7 : 5;
	readonly Flames _flames = new();

	[Sync] bool Running { get; set; }
	bool _shown;
	string _loopRole;
	SoundHandle _loop;
	GameObject _flame, _idle, _anchor;

	protected override bool CanAim => false;
	// The scripts call the whole stream a flash, and every burst's clip asks for another.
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

	[Rpc.Host( NetFlags.OwnerOnly )]
	void Burn( Vector3 eye, Vector3 forward )
	{
		var trace = Scene.Trace.Ray( eye, eye ).IgnoreGameObjectHierarchy( AimIgnoreRoot ).WithoutTags( "trigger", "projectile", "playerclip" );
		_flames.Burn( trace, eye, forward, FlameReach, FlameSpread, Ballistics.Damage, PrimaryDelay, AttackInstigator, GameObject );
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		// A soldier's burst ends when they stop firing.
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
			_idle = MountedEffects.Attach( Cuts ? $"vietnam_weaponeffect_chainsaw_smoke_{(view is null ? "tp" : "fp")}" : "lpo50_flame_pilot", anchor, mount );
		}
		if ( Running != _shown )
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
			}
			else
			{
				Sounds.PlayWeaponSound( this, Cuts ? "single_shot" : "special2" );
				if ( _flame.IsValid() ) ITemporaryEffect.DisableLoopingEffects( _flame );
				_flame = null;
				if ( Clip( "ACT_VM_RECOIL1" ) is { } stop ) view?.OnThrow( stop );
			}
		}
		// The clip is one burst of fuel. It plays again for as long as the trigger is held.
		if ( Running && view is not null && Clip( "ACT_VM_PRIMARYATTACK" ) is { } burst && view.Current != burst ) view.OnThrow( burst );
		Loop( Cuts ? "special3" : Running ? "special1" : null );
	}

	void Loop( string role )
	{
		if ( role == _loopRole ) return;
		_loop?.Stop();
		_loop = role is not null && Sounds.WeaponSound( this, role ) is { } sound ? Sounds.PlayWeaponSound( this, sound ) : null;
		_loopRole = role;
	}

	void StopEffects()
	{
		if ( _flame.IsValid() ) ITemporaryEffect.DisableLoopingEffects( _flame );
		if ( _idle.IsValid() ) ITemporaryEffect.DisableLoopingEffects( _idle );
		_flame = _idle = _anchor = null;
	}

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
