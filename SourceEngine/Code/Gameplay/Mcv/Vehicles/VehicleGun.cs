using System;

namespace Source1.Mcv;

/// <summary>
/// A gun of a vehicle: a cannon, a machine gun, a missile launcher or a flamethrower. A <see cref="VehicleTurret"/> points it and says when
/// the trigger is held. It fires along its barrel, whatever the gunner looks at, and nothing that it fires meets the vehicle that it is on.
/// What a player can change about it is in <see cref="VehicleGunSettings"/>.
/// </summary>
[Title( "Vehicle Gun" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleGun : Component
{
	/// <summary>Name of the mount that has the game's sounds, particles and models.</summary>
	[Property] public string MountName { get; set; }
	/// <summary>What points the gun, or nothing for a gun that is fixed to something.</summary>
	[Property] public VehicleTurret Turret { get; set; }
	/// <summary>The end of the barrel, which faces the way that the barrel does.</summary>
	[Property] public GameObject Muzzle { get; set; }
	/// <summary>The end of a second barrel, for two that fire in turn.</summary>
	[Property] public GameObject OtherMuzzle { get; set; }
	/// <summary>
	/// The ends of all barrels of a gun with more than two, in the order that they fire in after they are loaded. <see cref="Muzzle"/> is
	/// then in the middle between them.
	/// </summary>
	[Property] public List<GameObject> Barrels { get; set; } = [];
	/// <summary>Name that players see.</summary>
	[Property] public string Title { get; set; }
	/// <summary>The button that fires the gun.</summary>
	[Property] public string Action { get; set; } = "attack1";
	/// <summary>Sound of the game for a shot.</summary>
	[Property] public string FireSound { get; set; }
	/// <summary>
	/// Sound that is heard along with a shot, for a gun so big that the game has no sound of its own for it: the boom of one that the game
	/// only has far away.
	/// </summary>
	[Property] public string Boom { get; set; }
	/// <summary>Sound that is heard when the next load is in.</summary>
	[Property] public string LoadSound { get; set; }
	/// <summary>Particles of the game for the flash at the muzzle, or for the fire of a flamethrower.</summary>
	[Property] public string Flash { get; set; }
	/// <summary>Particles of the game for the empty cases that the gun throws out.</summary>
	[Property] public string Casings { get; set; }
	/// <summary>Where the gun throws out its empty cases. It faces the way that they go.</summary>
	[Property] public GameObject Ejector { get; set; }
	/// <summary>The belt of the first barrel, if it moves.</summary>
	[Property] public VehicleGunBelt Belt { get; set; }
	/// <summary>The belt of the second barrel, if it moves.</summary>
	[Property] public VehicleGunBelt OtherBelt { get; set; }

	/// <summary>How many rounds the vehicle has room for.</summary>
	[Property, Sync( SyncFlags.FromHost )] public int Capacity { get; set; }
	/// <summary>How many rounds go into the gun at a time: a belt, or a single shell.</summary>
	[Property, Sync( SyncFlags.FromHost )] public int Load { get; set; } = 1;
	/// <summary>How long loading takes, in seconds.</summary>
	[Property] public float LoadTime { get; set; }
	/// <summary>Rounds per second, while there are any in the gun.</summary>
	[Property] public float FireRate { get; set; } = 10;
	/// <summary>Damage of a round.</summary>
	[Property] public float Damage { get; set; }
	/// <summary>How far a shot can stray for each unit that it goes.</summary>
	[Property] public float Spread { get; set; }
	/// <summary>How hard a shot pushes the vehicle back, in newton-seconds.</summary>
	[Property] public float Kick { get; set; }

	// Only for a gun that fires shells or missiles.

	/// <summary>How far the blast of a shell reaches, in inches. 0 for a gun that doesn't fire shells.</summary>
	[Property] public float BlastRadius { get; set; }
	/// <summary>Speed of a shell in inches per second, or the top speed of a missile. 0 for a bomb, which just drops.</summary>
	[Property] public float ShellSpeed { get; set; }
	/// <summary>Whether shells drop on their way. Those of the game's recoilless rifles don't.</summary>
	[Property] public bool ShellsFall { get; set; } = true;
	/// <summary>Damage of a shell to the vehicle that it hits, on top of its blast.</summary>
	[Property] public float Piercing { get; set; }
	/// <summary>Path of a shell's model in the game.</summary>
	[Property] public string ShellModel { get; set; }
	/// <summary>Particles of the game that a shell leaves behind it.</summary>
	[Property] public string ShellTrail { get; set; }
	/// <summary>Which of the game's explosions a shell makes.</summary>
	[Property] public string BlastFamily { get; set; }
	/// <summary>Whether shells burn at the back, so that they can be seen on their way.</summary>
	[Property] public bool ShellsGlow { get; set; }

	// Only for a gun whose shells are missiles, which fly where its gunner looks.

	/// <summary>How much faster a missile gets while it burns, in inches per second each second. 0 for other guns.</summary>
	[Property] public float Thrust { get; set; }
	/// <summary>How long a missile burns, in seconds.</summary>
	[Property] public float BurnTime { get; set; }
	/// <summary>The missiles on the launcher's rails, in the order that they leave in.</summary>
	[Property] public List<ModelRenderer> Missiles { get; set; } = [];

	// Only for a gun that throws burning fuel, a gallon at a time.

	/// <summary>How far the burning fuel reaches, in inches. 0 for other guns.</summary>
	[Property] public float FlameReach { get; set; }
	/// <summary>Sound that is heard for as long as the gun fires.</summary>
	[Property] public string LoopSound { get; set; }
	/// <summary>Sound that is heard when the gun stops firing.</summary>
	[Property] public string StopSound { get; set; }

	/// <summary>How many rounds are left, with those in the gun.</summary>
	[Sync( SyncFlags.FromHost )] public int Ammo { get; private set; }
	/// <summary>How many rounds are in the gun.</summary>
	[Sync( SyncFlags.FromHost )] public int Loaded { get; private set; }
	/// <summary>Seconds until the next load is in, rounded up.</summary>
	[Sync( SyncFlags.FromHost )] int Wait { get; set; }

	internal const float InchesPerMeter = 39.37f;
	/// <summary>How far a bullet goes, in inches, and the share of its rounds that a box of ammunition gives a gun.</summary>
	const float Range = 20000, Refill = 0.385f;
	/// <summary>How wide a flame spreads, in degrees, and how far the game's own flame can be seen to reach, in inches.</summary>
	const float FlameSpread = 4, FlameLength = 512;
	/// <summary>Particles of the game for a tracer.</summary>
	const string Tracer = "vietnam_turrets_tracer_dshk_primary";

	/// <summary>
	/// Name of the picture for a kill with this gun. The game has no pictures of a vehicle's guns, so it is that of the gun that this one
	/// sounds like.
	/// </summary>
	string Picture => FireSound?.Split( '.' )[0].ToLowerInvariant().Replace( "weapon_turrets_", "prop_mountedgun_" );
	static readonly TagSet BulletTags = new( [DamageTags.Bullet] );

	/// <summary>Whether the gun fires so fast that it is a single flame or a single sound.</summary>
	[Sync( SyncFlags.FromHost )] bool IsSpraying { get; set; }
	readonly Flames _flames = new();
	/// <summary>How long ago the gun last fired like that.</summary>
	TimeSince _sinceSpray;
	/// <summary>Whether this machine shows and plays that.</summary>
	bool _shownSpraying;
	/// <summary>The particles and the sound of that.</summary>
	GameObject _flame;
	SoundHandle _loop;

	/// <summary>When the gun may fire again, and when the next load is in.</summary>
	TimeUntil _nextShot, _loaded;
	/// <summary>Whether the second of two barrels fires next.</summary>
	bool _isOtherNext;

	/// <summary>Where the gun points from. For two barrels, this is between them.</summary>
	internal Transform Line => OtherMuzzle.IsValid()
		? Muzzle.WorldTransform.WithPosition( (Muzzle.WorldPosition + OtherMuzzle.WorldPosition) / 2 )
		: Muzzle.WorldTransform;
	/// <summary>Whether there is a round in the gun.</summary>
	internal bool IsReady => Loaded > 0;
	/// <summary>Whether a load is on its way in.</summary>
	internal bool IsLoading => Loaded <= 0 && Ammo > 0;
	/// <summary>On the host, the seconds until the next load is in.</summary>
	internal float TimeLeft => _loaded;

	/// <summary>What the gunner reads about the rounds that are left.</summary>
	internal string Note
	{
		get
		{
			if ( Ammo <= 0 ) return "empty";
			if ( Loaded <= 0 ) return $"loading {Wait}";
			if ( FlameReach > 0 ) return $"{Loaded} gallons";
			return Load > 1 ? $"{Loaded} / {Ammo - Loaded}" : $"{Ammo}";
		}
	}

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

	/// <summary>Puts a part of what the vehicle has room for back in, as an ammunition box does. Only the host does this.</summary>
	/// <returns>False if the gun is full already.</returns>
	internal bool Resupply()
	{
		if ( !Networking.IsHost || Ammo >= Capacity ) return false;
		Ammo = Math.Min( Capacity, Ammo + Math.Max( 1, (int)MathF.Ceiling( Capacity * Refill ) ) );
		return true;
	}

	/// <summary>Loads and fires the gun for one tick. Only the host does this. The gun is loaded whether anybody is at it or not.</summary>
	/// <param name="gunner">The player who points it.</param>
	/// <param name="isHeld">Whether they hold the trigger.</param>
	internal void Simulate( PlayerController gunner, bool isHeld )
	{
		if ( IsSpraying && (!isHeld || Loaded <= 0 || _sinceSpray > 0.5f) ) IsSpraying = false;
		if ( Loaded <= 0 )
		{
			if ( Ammo <= 0 )
			{
				// Loading starts once there is something to load.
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

	/// <summary>The end of the barrel with that number, from 0.</summary>
	GameObject BarrelOf( int number )
	{
		if ( Barrels.Count > 0 ) return Barrels[number.Clamp( 0, Barrels.Count - 1 )];
		return number == 1 ? OtherMuzzle : Muzzle;
	}

	/// <summary>Number of the barrel that fires next.</summary>
	int NextBarrel()
	{
		if ( Barrels.Count > 0 ) return (Load - Loaded) % Barrels.Count;
		return _isOtherNext && OtherMuzzle.IsValid() ? 1 : 0;
	}

	/// <summary>Fires a round.</summary>
	void Fire( PlayerController gunner )
	{
		var number = NextBarrel();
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
			ThrowFlame( gunner, muzzle );
			return;
		}
		// A gun that has a sound for as long as it fires is so fast that its shots are a single sound.
		if ( LoopSound is not null ) (IsSpraying, _sinceSpray) = (true, 0);
		var body = GameObject.Root.GetComponent<Rigidbody>();
		if ( Thrust > 0 )
		{
			LaunchMissile( gunner, number, muzzle.Position, direction );
			return;
		}
		if ( BlastRadius > 0 ) FireShell( gunner, number, muzzle.Position, direction, body );
		else FireBullet( gunner, number, muzzle.Position, direction );
		// A spade in the ground takes most of the push.
		var kick = Turret?.Spade is { IsDug: true } ? Kick * VehicleSpade.Shove : Kick;
		if ( kick > 0 && body.IsValid() ) body.ApplyImpulseAt( muzzle.Position, muzzle.Backward * kick * InchesPerMeter );
	}

	/// <summary>Throws a gallon of burning fuel.</summary>
	void ThrowFlame( PlayerController gunner, Transform muzzle )
	{
		IsSpraying = true;
		_sinceSpray = 0;
		var trace = Scene.Trace.Ray( muzzle.Position, muzzle.Position )
			.IgnoreGameObjectHierarchy( GameObject.Root ).WithoutTags( SandboxVehicle.NoTarget );
		_flames.Burn(
			trace, muzzle.Position, muzzle.Forward, FlameReach, FlameSpread, Damage, 1 / FireRate, gunner.GameObject, GameObject.Root );
	}

	/// <summary>Launches a missile that flies where the gunner looks.</summary>
	void LaunchMissile( PlayerController gunner, int number, Vector3 from, Vector3 direction )
	{
		var missile = Projectile.Spawn<GuidedMissile>(
			gunner.GameObject, MountName, from, direction * GuidedMissile.LaunchSpeed, Damage, BlastRadius, ShellModel, ShellTrail );
		missile.Family = BlastFamily;
		KillIcon.Give( missile.GameObject, Picture );
		(missile.Launcher, missile.Thrust, missile.BurnTime) = (Turret, Thrust, BurnTime);
		(missile.TopSpeed, missile.Fall, missile.Piercing) = (ShellSpeed, 0, Piercing);
		missile.LaunchIgnoreRoot = GameObject.Root;
		ShowShot( number, from + direction * Range, false, Vector3.Zero, null, null );
	}

	/// <summary>Fires a shell, or drops a bomb.</summary>
	/// <param name="gunner">Whoever fires it.</param>
	/// <param name="number">Number of the barrel.</param>
	/// <param name="from">The end of the barrel.</param>
	/// <param name="direction">Direction that the shell goes in.</param>
	/// <param name="body">The vehicle's body, whose speed the shell starts with.</param>
	void FireShell( PlayerController gunner, int number, Vector3 from, Vector3 direction, Rigidbody body )
	{
		var moving = body.IsValid() ? body.GetVelocityAtPoint( from ) : Vector3.Zero;
		var shell = Projectile.Spawn<ExplosiveRound>(
			gunner.GameObject, MountName, from, direction * ShellSpeed + moving, Damage, BlastRadius, ShellModel, ShellTrail );
		shell.Family = BlastFamily;
		KillIcon.Give( shell.GameObject, Picture );
		// A bomb has no speed of its own.
		shell.TopSpeed = ShellSpeed > 0 ? ShellSpeed * 1.1f + moving.Length : 20000;
		shell.Piercing = Piercing;
		if ( !ShellsFall ) shell.Fall = 0;
		// The gunner is somewhere in the vehicle too.
		shell.LaunchIgnoreRoot = GameObject.Root;
		var end = from + direction * Range;
		if ( ShellsGlow )
			end = Scene.Trace.Ray( from, end )
				.IgnoreGameObjectHierarchy( GameObject.Root ).WithoutTags( SandboxVehicle.NoTarget ).Run().EndPosition;
		ShowShot( number, end, false, Vector3.Zero, null, null );
	}

	/// <summary>Fires a bullet, which hits at once.</summary>
	void FireBullet( PlayerController gunner, int number, Vector3 from, Vector3 direction )
	{
		var hit = Scene.Trace.Ray( from, from + direction * Range ).IgnoreGameObjectHierarchy( GameObject.Root ).AsBullet().Run();
		BaseCombatWeapon.ShootBullet( hit, Damage, DamageForce.FromDamage( Damage ), gunner.GameObject,
			KillIcon.Named( Scene, Picture ) ?? GameObject.Root, BulletTags );
		ShowShot( number, hit.EndPosition, hit.Hit, hit.Normal, hit.GameObject, hit.Surface );
	}

	protected override void OnUpdate()
	{
		// The missiles that are gone are the first ones.
		for ( var i = 0; i < Missiles.Count; i++ )
			if ( Missiles[i].IsValid() ) Missiles[i].Enabled = i >= Load - Loaded;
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

	/// <summary>Stops the flame and the sound that go on for as long as the gun fires.</summary>
	void Extinguish()
	{
		if ( _flame.IsValid() ) ITemporaryEffect.DisableLoopingEffects( _flame );
		_flame = null;
		_loop?.Stop( 0.2f );
		_loop = null;
	}

	/// <summary>Shows everybody a shot, and plays its sounds.</summary>
	/// <param name="number">Number of the barrel.</param>
	/// <param name="end">Where the shot ends.</param>
	/// <param name="isHit">Whether a bullet has hit something there.</param>
	/// <param name="normal">Direction out of what it hit.</param>
	/// <param name="struck">What it hit.</param>
	/// <param name="surface">Surface of what it hit.</param>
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

	/// <summary>Plays the sound of a load for everybody.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Unreliable )]
	void ShowLoaded() => Cue( LoadSound );

	/// <summary>
	/// Plays the boom of a big gun. The game plays this sound at the same strength everywhere. Here it fades as the shot itself does, but
	/// carries further.
	/// </summary>
	void Roar()
	{
		// How many times further it carries than the shot.
		const float Further = 3;
		if ( Sounds.Sound( Boom, MountName ) is not { Sounds.Count: > 0 } boom ) return;
		if ( Sounds.Sound( FireSound, MountName ) is not { } shot ) return;
		var handle = Sound.PlayFile( Game.Random.FromList( boom.Sounds ), 1, Game.Random.Float( 0.8f, 0.9f ) );
		if ( !handle.IsValid() ) return;
		handle.Position = Muzzle.WorldPosition;
		handle.TargetMixer = shot.DefaultMixer.Get();
		(handle.Distance, handle.Falloff, handle.FalloffMode) = (shot.Distance * Further, shot.Falloff, shot.FalloffMode);
		(handle.MinDistance, handle.DistanceAttenuation) = (shot.MinDistance, shot.DistanceAttenuation);
		(handle.AirAbsorption, handle.OcclusionEnabled) = (shot.AirAbsorption, shot.OcclusionEnabled);
		handle.ReverbEnabled = shot.ReverbEnabled;
	}

	/// <summary>Plays one of the game's sounds at the muzzle.</summary>
	void Cue( string name )
	{
		if ( !Application.IsDedicatedServer && Muzzle.IsValid() && Sounds.Sound( name, MountName ) is { } sound ) Muzzle.PlaySound( sound );
	}
}
