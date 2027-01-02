namespace Source1.Mcv;

/// <summary>Sounds and particles of a gun, on every machine.</summary>
public sealed partial class VehicleGun
{
	/// <summary>How far the game's own flame can be seen to reach, in inches.</summary>
	const float FlameEffectLength = 512;

	/// <summary>
	/// Name of the picture for a kill. The game has none for the guns of vehicles, so it is that of the mounted gun that this one sounds
	/// like.
	/// </summary>
	string KillIconName => FireSound?.Split( '.' )[0].ToLowerInvariant().Replace( "weapon_turrets_", "prop_mountedgun_" );

	/// <summary>Whether the gun makes a single flame or a single sound, as a flamethrower or a minigun does.</summary>
	[Sync( SyncFlags.FromHost )] bool IsFiringContinuously { get; set; }
	/// <summary>On the host.</summary>
	TimeSince _sinceContinuousShot;
	/// <summary>Whether this machine shows the flame and plays the sound.</summary>
	bool _isLoopShown;
	GameObject _flameEffect;
	SoundHandle _fireLoop;

	/// <summary>Starts or stops the flame and the sound of a gun that fires continuously.</summary>
	void UpdateContinuousEffects()
	{
		_isLoopShown = IsFiringContinuously;
		if ( !IsFiringContinuously )
		{
			StopContinuousEffects();
			PlaySound( StopSound );
			return;
		}
		if ( FlameReach > 0 )
		{
			PlaySound( FireSound );
			_flameEffect = MountedEffects.Attach( MuzzleFlash, Muzzle, MountName );
			if ( _flameEffect.IsValid() ) EnlargeFlame( _flameEffect, FlameReach / FlameEffectLength );
		}
		_fireLoop = Sounds.Sound( LoopSound, MountName ) is { } loop ? Muzzle.PlaySound( loop ) : null;
	}

	/// <summary>
	/// Makes a flame longer. Its streaks are as long as they fly in a certain time. The engine reckons that from their speed, which is
	/// higher by then, and enlarges the result again. That made them so long that they began far behind the muzzle.
	/// </summary>
	static void EnlargeFlame( GameObject effect, float scale )
	{
		effect.LocalScale *= scale;
		foreach ( var sprite in effect.GetComponentsInChildren<ParticleSpriteRenderer>( true ).Where( sprite => sprite.VelocityStretch ) )
		{
			var time = sprite.StretchTime;
			(time.ConstantA, time.ConstantB) = (time.ConstantA / scale, time.ConstantB / scale);
			sprite.StretchTime = time;
		}
	}

	void StopContinuousEffects()
	{
		if ( _flameEffect.IsValid() ) ITemporaryEffect.DisableLoopingEffects( _flameEffect );
		_flameEffect = null;
		_fireLoop?.Stop( 0.2f );
		_fireLoop = null;
	}

	/// <summary>Shows a shot on every machine: its sounds, muzzle flash, cases, recoil and impact.</summary>
	/// <param name="end">Where the shot ends.</param>
	/// <param name="isHit">Whether a bullet has hit something there.</param>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Unreliable )]
	void ShowShot( int barrelIndex, Vector3 end, bool isHit, Vector3 normal, GameObject hitObject, Surface surface )
	{
		var barrel = GetMuzzle( barrelIndex );
		var isSecond = barrelIndex == 1;
		if ( Application.IsDedicatedServer || !barrel.IsValid() ) return;
		PlaySound( FireSound );
		if ( BoomSound is not null ) PlayBoom();
		if ( MuzzleFlash is not null ) MountedEffects.Attach( MuzzleFlash, barrel, MountName );
		if ( Casings is not null && Ejector.IsValid() ) MountedEffects.Attach( Casings, Ejector, MountName );
		if ( BlastRadius > 0 )
		{
			Turret?.RecoilBarrel( isSecond );
			if ( ShellsGlow ) GunFire.ShowTracer( Tracer, barrel.WorldPosition, end, MountName );
			return;
		}
		var belt = isSecond ? SecondBelt : Belt;
		belt?.StartShot();
		Turret?.StartMuzzleRise( belt );
		var muzzle = barrel.WorldPosition;
		GunFire.ShowBullet( new( end, isHit, normal, hitObject, surface, muzzle ), muzzle, MountName, Tracer );
	}

	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Unreliable )]
	void PlayLoadSound() => PlaySound( LoadSound );

	/// <summary>
	/// Plays the boom of a big gun. The game plays this sound at the same volume everywhere. Here it falls off as the shot does, but over a
	/// longer distance.
	/// </summary>
	void PlayBoom()
	{
		// How many times farther it carries than the shot.
		const float RangeScale = 3;
		if ( Sounds.Sound( BoomSound, MountName ) is not { Sounds.Count: > 0 } boom ) return;
		if ( Sounds.Sound( FireSound, MountName ) is not { } shot ) return;
		var handle = Sound.PlayFile( Game.Random.FromList( boom.Sounds ), 1, Game.Random.Float( 0.8f, 0.9f ) );
		if ( !handle.IsValid() ) return;
		handle.Position = Muzzle.WorldPosition;
		handle.TargetMixer = shot.DefaultMixer.Get();
		(handle.Distance, handle.Falloff, handle.FalloffMode) = (shot.Distance * RangeScale, shot.Falloff, shot.FalloffMode);
		(handle.MinDistance, handle.DistanceAttenuation) = (shot.MinDistance, shot.DistanceAttenuation);
		(handle.AirAbsorption, handle.OcclusionEnabled) = (shot.AirAbsorption, shot.OcclusionEnabled);
		handle.ReverbEnabled = shot.ReverbEnabled;
	}

	/// <summary>Plays one of the game's sounds at the muzzle.</summary>
	void PlaySound( string name )
	{
		if ( !Application.IsDedicatedServer && Muzzle.IsValid() && Sounds.Sound( name, MountName ) is { } sound ) Muzzle.PlaySound( sound );
	}
}
