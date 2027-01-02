using System;

namespace Source1.Mcv;

/// <summary>
/// A gun of a vehicle or an aircraft: a cannon, a machine gun, a missile launcher, a flamethrower or bombs. What aims it, such as a
/// <see cref="VehicleTurret"/>, says when the trigger is held. It fires along its barrel, whatever the gunner looks at, and never hits the
/// vehicle that it is on. The host loads and fires it. What players can change about it is in <see cref="VehicleGunSettings"/>.
/// </summary>
[Title( "Vehicle Gun" )]
[Category( "Military Conflict: Vietnam" )]
public sealed partial class VehicleGun : Component
{
	/// <summary>Name of the content mount that has the game's sounds, particles and models.</summary>
	[Property] public string MountName { get; set; }
	/// <summary>What aims the gun. None for a gun that is fixed to an aircraft.</summary>
	[Property] public VehicleTurret Turret { get; set; }
	/// <summary>The end of the barrel, facing the way that the barrel does.</summary>
	[Property] public GameObject Muzzle { get; set; }
	/// <summary>The end of a second barrel, for two that fire in turn.</summary>
	[Property] public GameObject SecondMuzzle { get; set; }
	/// <summary>
	/// The ends of all barrels of a gun with more than two, in the order that they fire after loading. <see cref="Muzzle"/> is then in the
	/// middle between them.
	/// </summary>
	[Property] public List<GameObject> Barrels { get; set; } = [];
	/// <summary>Name that players see.</summary>
	[Property] public string Title { get; set; }
	/// <summary>The button that fires the gun.</summary>
	[Property] public string Action { get; set; } = "attack1";
	/// <summary>The game's sound of a shot.</summary>
	[Property] public string FireSound { get; set; }
	/// <summary>
	/// A second sound for a gun so big that the game has no shot for it: the boom of one that the game only plays far away.
	/// </summary>
	[Property] public string BoomSound { get; set; }
	/// <summary>The game's sound when the next load is in.</summary>
	[Property] public string LoadSound { get; set; }
	/// <summary>The game's particles at the muzzle, or the flame of a flamethrower.</summary>
	[Property] public string MuzzleFlash { get; set; }
	/// <summary>The game's particles of a tracer.</summary>
	[Property] public string Tracer { get; set; } = GunFire.TracerEffect;
	/// <summary>The game's particles of the empty cases.</summary>
	[Property] public string Casings { get; set; }
	/// <summary>Where the empty cases come out, facing the way that they go.</summary>
	[Property] public GameObject Ejector { get; set; }
	/// <summary>The belt of the first barrel, if it moves.</summary>
	[Property] public VehicleGunBelt Belt { get; set; }
	/// <summary>The belt of the second barrel, if it moves.</summary>
	[Property] public VehicleGunBelt SecondBelt { get; set; }

	/// <summary>Rounds that the vehicle has room for. A round of a flamethrower is a gallon of fuel.</summary>
	[Property, Sync( SyncFlags.FromHost )] public int Capacity { get; set; }
	/// <summary>Rounds that go into the gun at a time: a belt, or a single shell.</summary>
	[Property, Sync( SyncFlags.FromHost )] public int RoundsPerLoad { get; set; } = 1;
	/// <summary>Seconds that loading takes.</summary>
	[Property] public float ReloadTime { get; set; }
	/// <summary>Rounds per second while there are any in the gun.</summary>
	[Property] public float FireRate { get; set; } = 10;
	/// <summary>Damage of a round.</summary>
	[Property] public float Damage { get; set; }
	/// <summary>How far a shot can stray for each unit that it goes: the tangent of the cone's half angle.</summary>
	[Property] public float Spread { get; set; }
	/// <summary>Push of a shot on the vehicle, in newton-seconds.</summary>
	[Property] public float RecoilImpulse { get; set; }

	// For guns that fire shells, rockets or missiles.

	/// <summary>Reach of a shell's blast in inches. 0 for a gun that doesn't fire shells.</summary>
	[Property] public float BlastRadius { get; set; }
	/// <summary>Speed of a shell in inches per second, or the top speed of a missile. 0 for a bomb, which just drops.</summary>
	[Property] public float ShellSpeed { get; set; }
	/// <summary>Whether shells drop on their way. Those of the game's recoilless rifles don't.</summary>
	[Property] public bool ShellsFall { get; set; } = true;
	/// <summary>Damage to a vehicle that a shell hits, on top of the blast.</summary>
	[Property] public float PiercingDamage { get; set; }
	/// <summary>Path of a shell's model in the game.</summary>
	[Property] public string ShellModel { get; set; }
	/// <summary>The game's particles that a shell leaves behind it.</summary>
	[Property] public string ShellTrail { get; set; }
	/// <summary>Which of the game's explosions a shell makes.</summary>
	[Property] public string ExplosionType { get; set; }
	/// <summary>Whether shells have a tracer, so that they can be seen on their way.</summary>
	[Property] public bool ShellsGlow { get; set; }

	// For guided missiles, which fly where the gunner looks.

	/// <summary>Acceleration of a missile while it burns, in inches per second squared. 0 for other guns.</summary>
	[Property] public float MissileAcceleration { get; set; }
	/// <summary>Seconds that a missile burns.</summary>
	[Property] public float BurnTime { get; set; }
	/// <summary>The missiles on the launcher's rails, in the order that they leave.</summary>
	[Property] public List<ModelRenderer> Missiles { get; set; } = [];

	// For flamethrowers, and for guns whose shots are a single sound.

	/// <summary>Reach of the flame in inches. 0 for other guns.</summary>
	[Property] public float FlameReach { get; set; }
	/// <summary>The game's sound for as long as the gun fires.</summary>
	[Property] public string LoopSound { get; set; }
	/// <summary>The game's sound when the gun stops firing.</summary>
	[Property] public string StopSound { get; set; }

	/// <summary>Rounds that are left, with those in the gun.</summary>
	[Sync( SyncFlags.FromHost )] public int Ammo { get; private set; }
	/// <summary>Rounds in the gun.</summary>
	[Sync( SyncFlags.FromHost )] public int LoadedRounds { get; private set; }
	/// <summary>Seconds until the next load is in, rounded up.</summary>
	[Sync( SyncFlags.FromHost )] int ReloadSecondsLeft { get; set; }

	// State of the host.

	TimeUntil _nextShot, _reloadEnds;
	bool _isSecondBarrelNext;

	/// <summary>Where the gun points from. For two barrels, this is between them.</summary>
	internal Transform Boresight => SecondMuzzle.IsValid()
		? Muzzle.WorldTransform.WithPosition( (Muzzle.WorldPosition + SecondMuzzle.WorldPosition) / 2 )
		: Muzzle.WorldTransform;
	internal bool IsReady => LoadedRounds > 0;
	internal bool IsReloading => LoadedRounds <= 0 && Ammo > 0;
	/// <summary>On the host, the seconds until the next load is in.</summary>
	internal float ReloadTimeLeft => _reloadEnds;

	/// <summary>What the gunner reads about the rounds that are left.</summary>
	internal string AmmoText
	{
		get
		{
			if ( Ammo <= 0 ) return "empty";
			if ( LoadedRounds <= 0 ) return $"loading {ReloadSecondsLeft}";
			if ( FlameReach > 0 ) return $"{LoadedRounds} gallons";
			return RoundsPerLoad > 1 ? $"{LoadedRounds} / {Ammo - LoadedRounds}" : $"{Ammo}";
		}
	}

	protected override void OnStart()
	{
		KillIcon.Preload( KillIconName );
		if ( !Networking.IsHost ) return;
		Ammo = Capacity;
		LoadedRounds = Math.Min( RoundsPerLoad, Ammo );
	}

	protected override void OnUpdate()
	{
		// The missiles leave in the order of the list.
		for ( var i = 0; i < Missiles.Count; i++ )
			if ( Missiles[i].IsValid() ) Missiles[i].Enabled = i >= RoundsPerLoad - LoadedRounds;
		if ( IsFiringContinuously != _isLoopShown && !Application.IsDedicatedServer && Muzzle.IsValid() ) UpdateContinuousEffects();
	}

	protected override void OnDisabled()
	{
		StopContinuousEffects();
		_isLoopShown = false;
	}

	/// <summary>Changes how many rounds there is room for. What was full stays full.</summary>
	internal void SetCapacity( int capacity, int roundsPerLoad )
	{
		var (isFull, isLoaded) = (Ammo >= Capacity, LoadedRounds >= RoundsPerLoad);
		(Capacity, RoundsPerLoad) = (capacity, roundsPerLoad);
		if ( !Networking.IsHost ) return;
		Ammo = isFull ? Capacity : Math.Min( Ammo, Capacity );
		LoadedRounds = Math.Min( isLoaded ? RoundsPerLoad : Math.Min( LoadedRounds, RoundsPerLoad ), Ammo );
	}

	/// <summary>Puts a part of the capacity back in. Only the host does this.</summary>
	/// <returns>False if the gun was full.</returns>
	internal bool Resupply()
	{
		if ( !Networking.IsHost || Ammo >= Capacity ) return false;
		Ammo = GunFire.Resupply( Ammo, Capacity );
		return true;
	}

	/// <summary>Loads and fires the gun for one tick. Only the host does this. The gun is loaded whether anybody is at it or not.</summary>
	/// <param name="isHeld">Whether the gunner holds the trigger.</param>
	internal void Simulate( PlayerController gunner, bool isHeld )
	{
		if ( IsFiringContinuously && (!isHeld || LoadedRounds <= 0 || _sinceContinuousShot > 0.5f) ) IsFiringContinuously = false;
		if ( LoadedRounds <= 0 )
		{
			if ( Ammo <= 0 )
			{
				// Loading starts when there is something to load.
				_reloadEnds = ReloadTime;
				return;
			}
			ReloadSecondsLeft = (int)MathF.Ceiling( _reloadEnds );
			if ( !_reloadEnds ) return;
			LoadedRounds = Math.Min( RoundsPerLoad, Ammo );
			PlayLoadSound();
		}
		if ( !isHeld || !gunner.IsValid() )
		{
			if ( _nextShot < 0 ) _nextShot = 0;
			return;
		}
		if ( _nextShot > 0 ) return;
		_nextShot = GunFire.GetNextShotDelay( _nextShot, FireRate );
		Fire( gunner );
	}
}
