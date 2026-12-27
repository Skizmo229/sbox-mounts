using System;

namespace Source1.Mcv;

/// <summary>What a shot looks and sounds like: muzzle light, tracers, smoke, overheating, and the bolt that others hear.</summary>
public partial class Firearm
{
	readonly MuzzleLight _muzzleLight = new();
	/// <summary>From 0 to 1. At 1 the gun overheats, and can't fire until <see cref="_overheatEnds"/>.</summary>
	float _heat;
	TimeUntil _overheatEnds;
	/// <summary>Shots that count toward the smoke from a hot barrel. One wears off every two seconds.</summary>
	float _smokeShots;
	TimeUntil _nextSmoke;
	/// <summary>When others hear the bolt after a shot. Null while there is nothing to hear.</summary>
	TimeUntil? _boltSound;

	/// <summary>The muzzle's position in the world, and the direction that the gun shoots in.</summary>
	Transform ShotOrigin => new(
		WeaponModel is WeaponViewModel view ? view.MuzzlePosition : GetMuzzleTransform().Position,
		Rotation.LookAt( AimRay.Forward ) );

	protected override void OnShootEffects( ShotEffect shot )
	{
		if ( IsPair && !shot.NoEvents ) UpdateFiringHand();
		base.OnShootEffects( shot );
		if ( shot.NoEvents || Application.IsDedicatedServer || ActiveScript is not { } script ) return;
		if ( script.Flash is not null ) _muzzleLight.Flash( Scene, script.MuzzleLightSettings, MountContent.OfWeapon( this ), ShotOrigin );
		if ( UsesPrimaryClip && Clip1 > 0 && Clip1 <= PrimaryClipSize * 0.2f ) Sounds.PlayWeaponSound( this, "nearlyempty" );
		if ( !GrenadeMode ) _boltSound = PrimaryDelay * 0.35f;
		if ( script.BarrelSmoke is not { } smoke || script.BarrelSmokeShots <= 0 ) return;
		if ( ++_smokeShots < script.BarrelSmokeShots || _nextSmoke > 0 ) return;
		_nextSmoke = 2;
		PlayMuzzleEffect( smoke );
	}

	/// <summary>Runs every frame for everyone who sees the gun.</summary>
	void UpdateShotEffects()
	{
		if ( Script is not { } script ) return;
		PlayPendingBarrelSounds();
		_muzzleLight.Update( script.MuzzleLightSettings, ShotOrigin );
		_smokeShots = Math.Max( 0, _smokeShots - Time.Delta * 0.5f );
		if ( TimeSinceShoot > PrimaryDelay ) _heat = Math.Max( 0, _heat - script.Overheating.CoolingPerSecond * Time.Delta );
		if ( _boltSound is not { } untilBoltSound || untilBoltSound > 0 ) return;
		_boltSound = null;
		Foley.PlayForOthers( this, "player_reload_cycle" );
	}

	void AddHeat( WeaponScriptData script )
	{
		var overheating = script.Overheating;
		if ( overheating.HeatPerShot <= 0 || NpcControlled ) return;
		_heat += overheating.HeatPerShot;
		if ( _heat < 1 ) return;
		_heat = 1;
		_overheatEnds = overheating.Duration;
		OverheatEffects();
	}

	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	void OverheatEffects()
	{
		if ( Application.IsDedicatedServer ) return;
		var sound = Sounds.Sound( "Weapon_Foley_Turrets_DSHK.Overheat", MountContent.OfWeapon( this ) );
		if ( sound is not null ) Sounds.PlayWeaponSound( this, sound );
		PlayMuzzleEffect( "vietnam_turrets_overheat" );
	}

	/// <summary>Plays a particle effect at the muzzle of the view model, or of the world model for everyone else.</summary>
	void PlayMuzzleEffect( string particle )
	{
		var mount = MountContent.OfWeapon( this );
		if ( WeaponModel is WeaponViewModel view )
		{
			var attachment = view.Renderer.GetAttachmentObject( view.ActiveMuzzle );
			if ( attachment is { IsValid: true } ) MountedEffects.Attach( particle, view.EffectAnchor( attachment ), mount );
		}
		else if ( WeaponModel?.MuzzleGameObject is { IsValid: true } muzzle ) MountedEffects.Attach( particle, muzzle, mount );
	}

	internal override bool PerPelletTracers => Ballistics.Pellets > 1 || base.PerPelletTracers;

	protected override void DrawTracer( Vector3 start, Vector3 end )
	{
		if ( Script is not { } script )
		{
			base.DrawTracer( start, end );
			return;
		}
		if ( IsPair && WeaponModel is WeaponViewModel view ) start = view.MuzzlePosition;
		var tracer = Game.Random.Int( 0, script.FaintTracersPerBright ) == 0 ? script.Tracer : script.FaintTracer;
		if ( tracer is null ) return;
		MountedEffects.Spawn( tracer, new Transform( start, Rotation.LookAt( end - start ) ), MountContent.OfWeapon( this ), end );
	}
}
