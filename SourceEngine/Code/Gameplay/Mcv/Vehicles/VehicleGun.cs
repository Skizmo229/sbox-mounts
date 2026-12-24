using System;

namespace Source1.Mcv;

/// <summary>
/// A gun of a vehicle: a cannon or a machine gun. A <see cref="VehicleTurret"/> points it and says when the trigger is held. It fires along its barrel,
/// whatever the gunner looks at, and nothing that it fires meets the vehicle that it is on.
/// </summary>
[Title( "Vehicle Gun" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleGun : Component
{
	[Property] public string MountName { get; set; }
	[Property] public VehicleTurret Turret { get; set; }
	/// <summary>The end of its barrel, which faces the way that it does.</summary>
	[Property] public GameObject Muzzle { get; set; }
	/// <summary>The end of a second barrel, for two that fire in turn.</summary>
	[Property] public GameObject OtherMuzzle { get; set; }
	/// <summary>The ends of all of them, for more than two, in the order that they fire in after they are loaded. The muzzle is in the middle between them then.</summary>
	[Property] public List<GameObject> Barrels { get; set; } = [];
	[Property] public string Title { get; set; }
	/// <summary>The button that fires it.</summary>
	[Property] public string Action { get; set; } = "attack1";
	[Property] public string FireSound { get; set; }
	/// <summary>Heard with that, for a gun so big that the game has no sound of its own for it: the boom of one that it only has far away.</summary>
	[Property] public string Boom { get; set; }
	/// <summary>Heard when the next load is in.</summary>
	[Property] public string LoadSound { get; set; }
	[Property] public string Flash { get; set; }
	/// <summary>The empty cases that it throws out, and where, which faces the way that they go.</summary>
	[Property] public string Casings { get; set; }
	[Property] public GameObject Ejector { get; set; }
	/// <summary>The belts of its barrels, for those that move.</summary>
	[Property] public VehicleGunBelt Belt { get; set; }
	[Property] public VehicleGunBelt OtherBelt { get; set; }

	// What a player can change about it is in VehicleGunSettings.
	/// <summary>All the rounds that the vehicle has for it, and how many go in at a time: a belt, or a single shell.</summary>
	[Property, Sync( SyncFlags.FromHost )] public int Capacity { get; set; }
	[Property, Sync( SyncFlags.FromHost )] public int Load { get; set; } = 1;
	/// <summary>In seconds.</summary>
	[Property] public float LoadTime { get; set; }
	/// <summary>Rounds a second, with a belt in.</summary>
	[Property] public float FireRate { get; set; } = 10;
	[Property] public float Damage { get; set; }
	/// <summary>How far a shot can stray for each unit that it goes.</summary>
	[Property] public float Spread { get; set; }
	/// <summary>How hard it pushes the vehicle back, in newton-seconds.</summary>
	[Property] public float Kick { get; set; }

	// Only for one that fires shells.
	[Property] public float BlastRadius { get; set; }
	/// <summary>In inches a second.</summary>
	[Property] public float ShellSpeed { get; set; }
	/// <summary>Whether its shells drop on the way, which those of the game's recoilless rifles don't.</summary>
	[Property] public bool ShellsFall { get; set; } = true;
	/// <summary>What a shell does to the vehicle that it hits, on top of its blast.</summary>
	[Property] public float Piercing { get; set; }
	[Property] public string ShellModel { get; set; }
	[Property] public string ShellTrail { get; set; }
	[Property] public string BlastFamily { get; set; }
	/// <summary>Whether its shells burn at the back, so that they can be seen on their way.</summary>
	[Property] public bool ShellsGlow { get; set; }

	// For one whose shells are missiles, which fly where its gunner looks.
	/// <summary>How much faster they get, in inches a second each second, and for how many seconds.</summary>
	[Property] public float Thrust { get; set; }
	[Property] public float BurnTime { get; set; }
	/// <summary>Those on its rails, in the order in which they leave.</summary>
	[Property] public List<ModelRenderer> Missiles { get; set; } = [];

	// Only for one that throws burning fuel, a gallon at a time.
	/// <summary>How far, in inches.</summary>
	[Property] public float FlameReach { get; set; }
	/// <summary>Heard for as long as it does, and when it stops.</summary>
	[Property] public string LoopSound { get; set; }
	[Property] public string StopSound { get; set; }

	/// <summary>What it has left, with what is in it.</summary>
	[Sync( SyncFlags.FromHost )] public int Ammo { get; private set; }
	[Sync( SyncFlags.FromHost )] public int Loaded { get; private set; }
	/// <summary>The seconds until the next load is in, rounded up.</summary>
	[Sync( SyncFlags.FromHost )] int Wait { get; set; }

	internal const float InchesPerMeter = 39.37f;
	const float Range = 20000, Refill = 0.385f;
	/// <summary>How wide a flame spreads, in degrees, and how far the game's own is seen to reach, in inches.</summary>
	const float FlameSpread = 4, FlameLength = 512;
	const string Tracer = "vietnam_turrets_tracer_dshk_primary";

	/// <summary>The game has no pictures of a vehicle's guns. This is of the gun that it sounds like.</summary>
	string Picture => FireSound?.Split( '.' )[0].ToLowerInvariant().Replace( "weapon_turrets_", "prop_mountedgun_" );
	static readonly TagSet BulletTags = new( [DamageTags.Bullet] );

	[Sync( SyncFlags.FromHost )] bool IsSpraying { get; set; }
	readonly Flames _flames = new();
	TimeSince _sinceSpray;
	bool _shownSpraying;
	GameObject _flame;
	SoundHandle _loop;

	TimeUntil _nextShot, _loaded;
	bool _isOtherNext;

	/// <summary>Where it points, which is between two barrels.</summary>
	internal Transform Line => OtherMuzzle.IsValid() ? Muzzle.WorldTransform.WithPosition( (Muzzle.WorldPosition + OtherMuzzle.WorldPosition) / 2 ) : Muzzle.WorldTransform;
	internal bool IsReady => Loaded > 0;
	/// <summary>Whether a load is on its way in, and on the host, the seconds until it is.</summary>
	internal bool IsLoading => Loaded <= 0 && Ammo > 0;
	internal float TimeLeft => _loaded;
	internal string Note => Ammo <= 0 ? "empty" : FlameReach > 0 && Loaded > 0 ? $"{Loaded} gallons" : Loaded <= 0 ? $"loading {Wait}" : Load > 1 ? $"{Loaded} / {Ammo - Loaded}" : $"{Ammo}";

	protected override void OnStart()
	{
		KillIcon.Ready( Picture );
		if ( !Networking.IsHost ) return;
		Ammo = Capacity;
		Loaded = Math.Min( Load, Ammo );
	}

	/// <summary>Makes room for more or fewer rounds. What was full stays full.</summary>
	internal void SetRoom( int capacity, int load )
	{
		var (isFull, isLoaded) = (Ammo >= Capacity, Loaded >= Load);
		(Capacity, Load) = (capacity, load);
		if ( !Networking.IsHost ) return;
		Ammo = isFull ? Capacity : Math.Min( Ammo, Capacity );
		Loaded = Math.Min( isLoaded ? Load : Math.Min( Loaded, Load ), Ammo );
	}

	internal bool Resupply()
	{
		if ( !Networking.IsHost || Ammo >= Capacity ) return false;
		Ammo = Math.Min( Capacity, Ammo + Math.Max( 1, (int)MathF.Ceiling( Capacity * Refill ) ) );
		return true;
	}

	/// <summary>On the host, once a tick. It is loaded whether anybody is at it or not.</summary>
	internal void Simulate( PlayerController gunner, bool isHeld )
	{
		if ( IsSpraying && (!isHeld || Loaded <= 0 || _sinceSpray > 0.5f) ) IsSpraying = false;
		if ( Loaded <= 0 )
		{
			if ( Ammo <= 0 )
			{
				// It starts to load once there is something to load.
				_loaded = LoadTime;
				return;
			}
			Wait = (int)MathF.Ceiling( _loaded );
			if ( !_loaded ) return;
			Loaded = Math.Min( Load, Ammo );
			ShowLoaded();
		}
		if ( !isHeld || !gunner.IsValid() )
		{
			if ( _nextShot < 0 ) _nextShot = 0;
			return;
		}
		if ( _nextShot > 0 ) return;
		// Carry the part of an interval that a step overshot, so that the rate holds.
		_nextShot = Math.Max( (float)_nextShot, -Time.Delta ) + 1 / FireRate;
		Fire( gunner );
	}

	GameObject BarrelOf( int number ) => Barrels.Count > 0 ? Barrels[number.Clamp( 0, Barrels.Count - 1 )] : number == 1 ? OtherMuzzle : Muzzle;

	void Fire( PlayerController gunner )
	{
		var number = Barrels.Count > 0 ? (Load - Loaded) % Barrels.Count : _isOtherNext && OtherMuzzle.IsValid() ? 1 : 0;
		_isOtherNext = number == 0;
		var muzzle = BarrelOf( number ).WorldTransform;
		var around = Game.Random.Float( 0, MathF.Tau );
		var stray = MathF.Sqrt( Game.Random.Float() ) * Spread;
		var direction = (muzzle.Forward + (muzzle.Right * MathF.Cos( around ) + muzzle.Up * MathF.Sin( around )) * stray).Normal;
		Ammo--;
		if ( --Loaded <= 0 )
		{
			_loaded = LoadTime;
			Wait = (int)MathF.Ceiling( LoadTime );
		}

		if ( FlameReach > 0 )
		{
			IsSpraying = true;
			_sinceSpray = 0;
			var trace = Scene.Trace.Ray( muzzle.Position, muzzle.Position ).IgnoreGameObjectHierarchy( GameObject.Root ).WithoutTags( "trigger", "projectile", "playerclip" );
			_flames.Burn( trace, muzzle.Position, muzzle.Forward, FlameReach, FlameSpread, Damage, 1 / FireRate, gunner.GameObject, GameObject.Root );
			return;
		}

		// One that fires so fast that it is a single sound.
		if ( LoopSound is not null ) (IsSpraying, _sinceSpray) = (true, 0);
		var body = GameObject.Root.GetComponent<Rigidbody>();
		if ( Thrust > 0 )
		{
			var missile = Projectile.Spawn<GuidedMissile>( gunner.GameObject, MountName, muzzle.Position, direction * GuidedMissile.LaunchSpeed, Damage, BlastRadius, ShellModel, ShellTrail );
			missile.Family = BlastFamily;
			KillIcon.Give( missile.GameObject, Picture );
			(missile.Launcher, missile.Thrust, missile.BurnTime, missile.TopSpeed, missile.Fall, missile.Piercing) = (Turret, Thrust, BurnTime, ShellSpeed, 0, Piercing);
			missile.LaunchIgnoreRoot = GameObject.Root;
			ShowShot( number, muzzle.Position + direction * Range, false, Vector3.Zero, null, null );
			return;
		}
		if ( BlastRadius > 0 )
		{
			var moving = body.IsValid() ? body.GetVelocityAtPoint( muzzle.Position ) : Vector3.Zero;
			var shell = Projectile.Spawn<ExplosiveRound>( gunner.GameObject, MountName, muzzle.Position, direction * ShellSpeed + moving, Damage, BlastRadius, ShellModel, ShellTrail );
			shell.Family = BlastFamily;
			KillIcon.Give( shell.GameObject, Picture );
			// A bomb has no speed of its own.
			shell.TopSpeed = ShellSpeed > 0 ? ShellSpeed * 1.1f + moving.Length : 20000;
			shell.Piercing = Piercing;
			if ( !ShellsFall ) shell.Fall = 0;
			// The gunner is somewhere in here too.
			shell.LaunchIgnoreRoot = GameObject.Root;
			var end = muzzle.Position + direction * Range;
			if ( ShellsGlow ) end = Scene.Trace.Ray( muzzle.Position, end ).IgnoreGameObjectHierarchy( GameObject.Root ).WithoutTags( "trigger", "projectile", "playerclip" ).Run().EndPosition;
			ShowShot( number, end, false, Vector3.Zero, null, null );
		}
		else
		{
			var hit = Scene.Trace.Ray( muzzle.Position, muzzle.Position + direction * Range )
				.IgnoreGameObjectHierarchy( GameObject.Root ).AsBullet().Run();
			BaseCombatWeapon.ShootBullet( hit, Damage, DamageForce.FromDamage( Damage ), gunner.GameObject, KillIcon.Named( Scene, Picture ) ?? GameObject.Root, BulletTags );
			ShowShot( number, hit.EndPosition, hit.Hit, hit.Normal, hit.GameObject, hit.Surface );
		}
		// A spade takes most of it into the ground.
		var kick = Turret?.Spade is { IsDug: true } ? Kick * VehicleSpade.Shove : Kick;
		if ( kick > 0 && body.IsValid() ) body.ApplyImpulseAt( muzzle.Position, muzzle.Backward * kick * InchesPerMeter );
	}

	protected override void OnUpdate()
	{
		// Those that are gone are the first ones.
		for ( var i = 0; i < Missiles.Count; i++ ) if ( Missiles[i].IsValid() ) Missiles[i].Enabled = i >= Load - Loaded;
		if ( IsSpraying == _shownSpraying || Application.IsDedicatedServer || !Muzzle.IsValid() ) return;
		_shownSpraying = IsSpraying;
		if ( !IsSpraying )
		{
			Extinguish();
			Cue( StopSound );
			return;
		}
		if ( FlameReach > 0 )
		{
			Cue( FireSound );
			_flame = MountedEffects.Attach( Flash, Muzzle, MountName );
			if ( _flame.IsValid() ) _flame.LocalScale *= FlameReach / FlameLength;
		}
		_loop = Sounds.Sound( LoopSound, MountName ) is { } loop ? Muzzle.PlaySound( loop ) : null;
	}

	protected override void OnDisabled()
	{
		Extinguish();
		_shownSpraying = false;
	}

	void Extinguish()
	{
		if ( _flame.IsValid() ) ITemporaryEffect.DisableLoopingEffects( _flame );
		_flame = null;
		_loop?.Stop( 0.2f );
		_loop = null;
	}

	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Unreliable )]
	void ShowShot( int number, Vector3 end, bool isHit, Vector3 normal, GameObject struck, Surface surface )
	{
		var barrel = BarrelOf( number );
		var isOther = number == 1;
		if ( Application.IsDedicatedServer || !barrel.IsValid() ) return;
		Cue( FireSound );
		if ( Boom is not null ) Roar();
		if ( Flash is not null ) MountedEffects.Attach( Flash, barrel, MountName );
		if ( Casings is not null && Ejector.IsValid() ) MountedEffects.Attach( Casings, Ejector, MountName );
		if ( BlastRadius > 0 )
		{
			Turret?.Kick( isOther );
			if ( ShellsGlow ) MountedEffects.Spawn( Tracer, new Transform( barrel.WorldPosition ), MountName, end );
			return;
		}
		var belt = isOther ? OtherBelt : Belt;
		belt?.Fire();
		Turret?.Jolt( belt );
		var muzzle = barrel.WorldPosition;
		BaseCombatWeapon.ImpactEffect( new( end, isHit, normal, struck, surface, muzzle ), (end - muzzle).Normal );
		MountedEffects.Spawn( Tracer, new Transform( muzzle ), MountName, end );
	}

	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Unreliable )]
	void ShowLoaded() => Cue( LoadSound );

	/// <summary>The game plays that one at the same strength everywhere. Here it fades as the shot itself does, but carries further.</summary>
	void Roar()
	{
		const float Further = 3;
		if ( Sounds.Sound( Boom, MountName ) is not { Sounds.Count: > 0 } boom || Sounds.Sound( FireSound, MountName ) is not { } shot ) return;
		var handle = Sound.PlayFile( Game.Random.FromList( boom.Sounds ), 1, Game.Random.Float( 0.8f, 0.9f ) );
		if ( !handle.IsValid() ) return;
		handle.Position = Muzzle.WorldPosition;
		handle.TargetMixer = shot.DefaultMixer.Get();
		(handle.Distance, handle.Falloff, handle.FalloffMode, handle.MinDistance) = (shot.Distance * Further, shot.Falloff, shot.FalloffMode, shot.MinDistance);
		(handle.DistanceAttenuation, handle.AirAbsorption, handle.OcclusionEnabled, handle.ReverbEnabled) = (shot.DistanceAttenuation, shot.AirAbsorption, shot.OcclusionEnabled, shot.ReverbEnabled);
	}

	void Cue( string name )
	{
		if ( !Application.IsDedicatedServer && Muzzle.IsValid() && Sounds.Sound( name, MountName ) is { } sound ) Muzzle.PlaySound( sound );
	}
}
