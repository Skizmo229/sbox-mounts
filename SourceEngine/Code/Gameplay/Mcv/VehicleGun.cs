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
	[Property] public string Title { get; set; }
	/// <summary>The button that fires it.</summary>
	[Property] public string Action { get; set; } = "attack1";
	[Property] public string FireSound { get; set; }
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

	/// <summary>What it has left, with what is in it.</summary>
	[Sync( SyncFlags.FromHost )] public int Ammo { get; private set; }
	[Sync( SyncFlags.FromHost )] public int Loaded { get; private set; }
	/// <summary>The seconds until the next load is in, rounded up.</summary>
	[Sync( SyncFlags.FromHost )] int Wait { get; set; }

	internal const float InchesPerMeter = 39.37f;
	const float Range = 20000, Refill = 0.385f;
	const string Tracer = "vietnam_turrets_tracer_dshk_primary";

	/// <summary>The game has no pictures of a vehicle's guns. This is of the gun that it sounds like.</summary>
	string Picture => FireSound?.Split( '.' )[0].ToLowerInvariant().Replace( "weapon_turrets_", "prop_mountedgun_" );
	static readonly TagSet BulletTags = new( [DamageTags.Bullet] );

	TimeUntil _nextShot, _loaded;
	bool _isOtherNext;

	/// <summary>Where it points, which is between two barrels.</summary>
	internal Transform Line => OtherMuzzle.IsValid() ? Muzzle.WorldTransform.WithPosition( (Muzzle.WorldPosition + OtherMuzzle.WorldPosition) / 2 ) : Muzzle.WorldTransform;
	internal bool IsReady => Loaded > 0;
	internal string Note => Ammo <= 0 ? "empty" : Loaded <= 0 ? $"loading {Wait}" : Load > 1 ? $"{Loaded} / {Ammo - Loaded}" : $"{Ammo}";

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

	void Fire( PlayerController gunner )
	{
		var isOther = _isOtherNext && OtherMuzzle.IsValid();
		_isOtherNext = !isOther;
		var muzzle = (isOther ? OtherMuzzle : Muzzle).WorldTransform;
		var around = Game.Random.Float( 0, MathF.Tau );
		var stray = MathF.Sqrt( Game.Random.Float() ) * Spread;
		var direction = (muzzle.Forward + (muzzle.Right * MathF.Cos( around ) + muzzle.Up * MathF.Sin( around )) * stray).Normal;
		Ammo--;
		if ( --Loaded <= 0 )
		{
			_loaded = LoadTime;
			Wait = (int)MathF.Ceiling( LoadTime );
		}

		var body = GameObject.Root.GetComponent<Rigidbody>();
		if ( BlastRadius > 0 )
		{
			var moving = body.IsValid() ? body.GetVelocityAtPoint( muzzle.Position ) : Vector3.Zero;
			var shell = Projectile.Spawn<ExplosiveRound>( gunner.GameObject, MountName, muzzle.Position, direction * ShellSpeed + moving, Damage, BlastRadius, ShellModel, ShellTrail );
			shell.Family = BlastFamily;
			KillIcon.Give( shell.GameObject, Picture );
			shell.TopSpeed = ShellSpeed * 1.1f;
			shell.Piercing = Piercing;
			if ( !ShellsFall ) shell.Fall = 0;
			// The gunner is somewhere in here too.
			shell.LaunchIgnoreRoot = GameObject.Root;
			var end = muzzle.Position + direction * Range;
			if ( ShellsGlow ) end = Scene.Trace.Ray( muzzle.Position, end ).IgnoreGameObjectHierarchy( GameObject.Root ).WithoutTags( "trigger", "projectile", "playerclip" ).Run().EndPosition;
			ShowShot( isOther, end, false, Vector3.Zero, null, null );
		}
		else
		{
			var hit = Scene.Trace.Ray( muzzle.Position, muzzle.Position + direction * Range )
				.IgnoreGameObjectHierarchy( GameObject.Root ).AsBullet().Run();
			BaseCombatWeapon.ShootBullet( hit, Damage, DamageForce.FromDamage( Damage ), gunner.GameObject, KillIcon.Named( Scene, Picture ) ?? GameObject.Root, BulletTags );
			ShowShot( isOther, hit.EndPosition, hit.Hit, hit.Normal, hit.GameObject, hit.Surface );
		}
		if ( Kick > 0 && body.IsValid() ) body.ApplyImpulseAt( muzzle.Position, muzzle.Backward * Kick * InchesPerMeter );
	}

	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Unreliable )]
	void ShowShot( bool isOther, Vector3 end, bool isHit, Vector3 normal, GameObject struck, Surface surface )
	{
		var barrel = isOther ? OtherMuzzle : Muzzle;
		if ( Application.IsDedicatedServer || !barrel.IsValid() ) return;
		Cue( FireSound );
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

	void Cue( string name )
	{
		if ( !Application.IsDedicatedServer && Muzzle.IsValid() && Sounds.Sound( name, MountName ) is { } sound ) Muzzle.PlaySound( sound );
	}
}
