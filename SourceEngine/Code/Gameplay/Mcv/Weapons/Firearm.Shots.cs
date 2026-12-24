using System;

namespace Source1.Mcv;

/// <summary>
/// What a shot shows and is heard as: the muzzle's light, smoke and overheating, the tracers, firing all barrels at once, and what is heard
/// when the gun is drawn or reloaded.
/// </summary>
public partial class Firearm
{
	/// <summary>How hot the gun is, from 0 to 1. At 1 it overheats, and can't fire until the time below is over.</summary>
	float _heat;
	TimeUntil _overheated;

	void AddHeat( ScriptWeapon script )
	{
		if ( script.Heat.Rate <= 0 || NpcControlled ) return;
		_heat += script.Heat.Rate;
		if ( _heat < 1 ) return;
		_heat = 1;
		_overheated = script.Heat.Duration;
		Overheat();
	}

	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	void Overheat()
	{
		if ( Application.IsDedicatedServer ) return;
		var sound = Sounds.Sound( "Weapon_Foley_Turrets_DSHK.Overheat", MountContent.OfWeapon( this ) );
		if ( sound is not null ) Sounds.PlayWeaponSound( this, sound );
		AttachToMuzzle( "vietnam_turrets_overheat" );
	}

	/// <summary>
	/// Plays a particle effect at the muzzle, of the viewmodel if this player sees it and of the model in the world otherwise.
	/// </summary>
	void AttachToMuzzle( string particle )
	{
		var mount = MountContent.OfWeapon( this );
		if ( WeaponModel is WeaponViewModel view )
		{
			var port = view.Renderer.GetAttachmentObject( view.Muzzle );
			if ( port is { IsValid: true } ) MountedEffects.Attach( particle, view.EffectAnchor( port ), mount );
		}
		else if ( WeaponModel?.MuzzleGameObject is { IsValid: true } muzzle ) MountedEffects.Attach( particle, muzzle, mount );
	}

	readonly MuzzleLight _light = new();
	/// <summary>How many shots count toward the smoke that drifts off a hot muzzle. One wears off every two seconds.</summary>
	float _smoke;
	TimeUntil _nextSmoke;
	/// <summary>When others hear the bolt being worked after a shot. Null while there is nothing to hear.</summary>
	TimeUntil? _boltWorked;

	/// <summary>Where shots leave the muzzle in the world, and the direction the gun shoots in.</summary>
	Transform ShotFrom => new(
		WeaponModel is WeaponViewModel view ? view.MuzzlePosition : GetMuzzleTransform().Position,
		Rotation.LookAt( AimRay.Forward ) );

	protected override void OnShootEffects( ShotEffect shot )
	{
		if ( IsPair && !shot.NoEvents ) NextHand();
		base.OnShootEffects( shot );
		if ( shot.NoEvents || Application.IsDedicatedServer || Firing is not { } script ) return;
		if ( script.Flash is not null ) _light.Flash( Scene, script.Light, MountContent.OfWeapon( this ), ShotFrom );
		if ( UsesPrimaryClip && Clip1 > 0 && Clip1 <= PrimaryClipSize * 0.2f ) Sounds.PlayWeaponSound( this, "nearlyempty" );
		if ( !GrenadeMode ) _boltWorked = PrimaryDelay * 0.35f;
		if ( script.AfterSmoke is not { } smoke || script.AfterSmokeShots <= 0 ) return;
		if ( ++_smoke < script.AfterSmokeShots || _nextSmoke > 0 ) return;
		_nextSmoke = 2;
		AttachToMuzzle( smoke );
	}

	/// <summary>
	/// The special attack of a double-barreled gun: it fires everything it has loaded in one go, with one kick. A pair of such guns fires
	/// all four barrels. With only one shell loaded, this is an ordinary shot.
	/// </summary>
	void FireBarrels( ScriptWeapon script )
	{
		var barrels = Math.Min( Clip1, script.Barrels );
		if ( barrels < 2 )
		{
			if ( barrels == 1 ) FirePrimary();
			else if ( NextPrimaryFire <= 0 ) DryFire();
			return;
		}
		if ( !CanPrimaryAttack() ) return;
		if ( !FiresUnderwater && BlockSubmergedShot( blockBothTriggers: true ) || !TakePrimaryAmmo( barrels ) ) return;
		var volley = FireVolley( Ballistics.Pellets * barrels );
		SetNextFire( PrimaryDelay );
		BarrelEffects( volley, barrels );
		DoRecoil();
	}

	/// <summary>Seconds between the sounds of two barrels that are fired at once. Each barrel is heard by itself.</summary>
	const float BarrelGap = 0.015f;
	/// <summary>
	/// How many barrels the shot that is being shown fired, or 0, and how many of the last shot's barrels are still to be heard.
	/// </summary>
	int _barrelsShown, _barrelsUnheard;
	/// <summary>The time at which the last barrel was heard.</summary>
	float _barrelHeard;

	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	void BarrelEffects( ShotEffect[] volley, int barrels )
	{
		_barrelsShown = barrels;
		foreach ( var pellet in volley ) OnShootEffects( pellet );
		_barrelsShown = 0;
		_barrelsUnheard = barrels - 1;
		_barrelHeard = Time.Now;
	}

	/// <summary>Plays the sound of the next barrel when its time has come.</summary>
	void UpdateBarrels()
	{
		// Each sound plays on the frame nearest to its time, but never on the same frame as the one before.
		if ( _barrelsUnheard <= 0 || Time.Now <= _barrelHeard ) return;
		if ( _barrelHeard + BarrelGap - Time.Now > Time.Delta * 0.5f ) return;
		_barrelsUnheard--;
		_barrelHeard = Time.Now;
		Sounds.PlayWeaponSound( this, "single_shot" );
	}

	/// <summary>Runs each frame, for everyone who sees the gun.</summary>
	void UpdateShotEffects()
	{
		if ( Script is not { } script ) return;
		UpdateBarrels();
		_light.Update( script.Light, ShotFrom );
		_smoke = Math.Max( 0, _smoke - Time.Delta * 0.5f );
		if ( TimeSinceShoot > PrimaryDelay ) _heat = Math.Max( 0, _heat - script.Heat.Cooling * Time.Delta );
		if ( _boltWorked is not { } worked || worked > 0 ) return;
		_boltWorked = null;
		Foley.Heard( this, "player_reload_cycle" );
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
		var tracer = Game.Random.Int( 0, script.TracerVariety ) == 0 ? script.Tracer : script.FaintTracer;
		if ( tracer is null ) return;
		MountedEffects.Spawn( tracer, new Transform( start, Rotation.LookAt( end - start ) ), MountContent.OfWeapon( this ), end );
	}

	readonly FirstDraw _firstDraw = new();
	internal bool DrawsFirst => _firstDraw.Plays;
	internal override string SelectDrawClip() => _firstDraw.Clip( this );

	protected override void OnEquipped()
	{
		_firstDraw.Begin( this );
		base.OnEquipped();
		Foley.Heard( this, "player_deploy" );
		Foley.Heard( this, "player_grenade_on" );
	}

	/// <summary>
	/// Starts a reload. A rifle with stripper clips takes a whole clip when it's empty, and single rounds otherwise.
	/// </summary>
	protected override void OnReloadStarted()
	{
		var hasClips = Setup.ViewModel is { } model && Setup.MagazineReloadTimes is not null
			&& ModelSequences.Of( model ).FindActivity( "ACT_VM_SHOTGUN_RELOAD" ) is not null;
		if ( hasClips )
			IncrementalReloading = Clip1 > 0;
		if ( IsPair ) TimePairReload();
		Foley.Heard( this, "player_reload" );
		base.OnReloadStarted();
	}

	protected override void OnReloadInserted()
	{
		base.OnReloadInserted();
		Foley.Heard( this, "player_reload_loop" );
	}
}
