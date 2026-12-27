using System;

namespace Source1.Mcv;

/// <summary>
/// One of the game's emplaced guns: a machine gun, the Mk 19 grenade launcher or a recoilless rifle. A player mans it with the use key, and
/// leaves with the same key or by walking off. It overheats, runs dry until an ammunition box is used beside it, and explodes when it takes
/// too much damage. The host fires it. Every machine plays its clips, sounds and effects from the synced state.
/// </summary>
[Title( "Mounted Gun" ), Category( "Military Conflict: Vietnam" )]
public sealed partial class MountedGun : BaseChair, Component.IDamageable, ITakesAmmunition
{
	/// <summary>Inches.</summary>
	const float BulletRange = 8192;

	/// <summary>Name of the content mount that has the game's sounds, particles and models.</summary>
	[Property] public string MountName { get; set; }
	/// <summary>The gun's model.</summary>
	[Property] public SkinnedModelRenderer Renderer { get; set; }
	/// <summary>Name that players see.</summary>
	[Property] public string Title { get; set; }
	/// <summary>Name of the gun in the game's sound scripts, such as M2Browning.</summary>
	[Property] public string SoundName { get; set; }
	/// <summary>How many rounds the gun holds.</summary>
	[Property] public int Capacity { get; set; } = 300;
	/// <summary>Rounds per second.</summary>
	[Property] public float FireRate { get; set; } = 8;
	/// <summary>Damage of a round.</summary>
	[Property] public float Damage { get; set; } = 55;
	/// <summary>How far a shot can stray for each unit that it goes: the tangent of the cone's half angle.</summary>
	[Property] public float Spread { get; set; }

	// Heat runs from 0 (cold) to 1 (overheated). The defaults are the game's own (its server's vietnam_mountedgun_* settings).

	/// <summary>
	/// Heat that each round adds. The game: 0.013 for the machine guns (77 rounds from cold), 0.1 for the Mk 19, 0 for the recoilless guns.
	/// </summary>
	[Property, Group( "Heat" ), Title( "Heat Per Shot (share of full)" )] public float HeatPerShot { get; set; }
	/// <summary>
	/// Seconds after the next round was due before a gun that isn't overheated starts to cool. The game: 0.5 (a quarter of its overheat
	/// time).
	/// </summary>
	[Property, Group( "Heat" ), Title( "Cooling Delay (s)" )] public float CoolingDelay { get; set; } = 0.5f;
	/// <summary>
	/// Heat that the gun loses per second while it rests. The game: 1.4 (twice its cooldown rate), so 0.7 s from full to cold.
	/// </summary>
	[Property, Group( "Heat" ), Title( "Cooling Rate (share of full / s)" )] public float CoolingRate { get; set; } = 1.4f;
	/// <summary>Seconds after the next round was due before an overheated gun starts to cool. The game: 2.</summary>
	[Property, Group( "Heat" ), Title( "Overheat Time (s)" )] public float OverheatTime { get; set; } = 2;
	/// <summary>Heat that an overheated gun loses per second once it cools. The game: 0.7, so 1.4 s from full to cold.</summary>
	[Property, Group( "Heat" ), Title( "Overheat Cooling Rate (share of full / s)" )]
	public float OverheatCoolingRate { get; set; } = 0.7f;
	/// <summary>An overheated gun fires again once it has cooled to this heat. The game: 0.</summary>
	[Property, Group( "Heat" ), Title( "Fires Again At (share of full)" )] public float ReadyHeat { get; set; }
	/// <summary>Factor on the cooling while the gun's barrels still turn. The game: 0.8.</summary>
	[Property, Group( "Heat" ), Title( "Spinning Cooling Scale (x)" )] public float SpinningCoolingScale { get; set; } = 0.8f;
	/// <summary>Seconds that rotary barrels take to get up to speed before the first round. 0 for any other gun.</summary>
	[Property] public float SpinUpTime { get; set; }
	/// <summary>Seconds that the barrels take to stop.</summary>
	[Property] public float SpinDownTime { get; set; }
	/// <summary>Name of the bone that turns the barrels.</summary>
	[Property] public string SpinBone { get; set; }
	/// <summary>Factor from degrees up to the aiming pose. Over 1 for a model whose barrel rises less than its pose says.</summary>
	[Property] public float UpPoseScale { get; set; } = 1;

	// For guns whose rounds explode.

	/// <summary>Reach of a round's blast in inches. 0 for a gun that fires bullets.</summary>
	[Property] public float BlastRadius { get; set; }
	/// <summary>Inches per second.</summary>
	[Property] public float RoundSpeed { get; set; }
	/// <summary>How fast a round falls, in inches per second squared.</summary>
	[Property] public float RoundGravity { get; set; }
	/// <summary>Path of the model of a round.</summary>
	[Property] public string RoundModel { get; set; }
	/// <summary>The game's particles that a round leaves behind it.</summary>
	[Property] public string RoundTrail { get; set; }
	/// <summary>Which of the game's explosions a round makes.</summary>
	[Property] public string ExplosionType { get; set; }

	/// <summary>The game's particles at the muzzle.</summary>
	[Property] public string MuzzleFlash { get; set; }
	/// <summary>The game's particles of the empty cases.</summary>
	[Property] public string Casings { get; set; }
	/// <summary>Whether each round is loaded by hand, which is heard after a shot.</summary>
	[Property] public bool IsHandLoaded { get; set; }
	/// <summary>Damage that the gun takes before it explodes.</summary>
	[Property] public float MaxHealth { get; set; } = 500;
	/// <summary>Damage of that explosion.</summary>
	[Property] public float ExplodeDamage { get; set; } = 40;
	/// <summary>Radius of that explosion in inches.</summary>
	[Property] public float ExplodeRadius { get; set; } = 20;
	/// <summary>Seconds until an exploded gun is back. 0 for one that is gone for good.</summary>
	[Property] public float RespawnTime { get; set; }

	/// <summary>Rounds that are left.</summary>
	[Sync( SyncFlags.FromHost )] public int Ammo { get; private set; }
	/// <summary>From 0 (cold) to 1 (overheated).</summary>
	[Sync( SyncFlags.FromHost ), Change( nameof( OnHeatChanged ) )] public float Heat { get; private set; }
	/// <summary>Whether the gun has overheated and has to cool before it fires again.</summary>
	[Sync( SyncFlags.FromHost )] public bool IsOverheated { get; private set; }
	/// <summary>Damage that the gun can still take.</summary>
	[Sync( SyncFlags.FromHost )] public float Health { get; private set; }
	/// <summary>Whether the gun has exploded.</summary>
	[Sync( SyncFlags.FromHost )] public bool IsBroken { get; private set; }
	/// <summary>How fast the barrels turn, from 0 to the 1 that they fire at.</summary>
	[Sync( SyncFlags.FromHost )] public float SpinFraction { get; private set; }

	static readonly TagSet BulletTags = new( [DamageTags.Bullet] );

	// State of the host.

	/// <summary>The gunner while they hold the trigger.</summary>
	PlayerController _triggerOwner;
	TimeUntil _nextShot, _nextRespawn;
	TimeSince _sinceShot;

	protected override void OnStart()
	{
		base.OnStart();
		var picture = $"prop_mountedgun_{SoundName?.ToLowerInvariant()}";
		KillIcon.Preload( picture );
		if ( !Networking.IsHost ) return;
		Ammo = Capacity;
		Health = MaxHealth;
		KillIcon.Attach( GameObject, picture );
	}

	protected override void OnUpdate()
	{
		var player = GetOccupant();
		var manned = player.IsValid();
		if ( _gunnerBody.IsValid() && player?.Renderer != _gunnerBody ) ReleaseHands();
		UpdateVisibility();
		var local = manned && !player.IsProxy && !Application.IsDedicatedServer;
		if ( manned != _wasManned )
		{
			_sinceMannedChanged = 0;
			if ( !IsBroken ) PlaySound( $"Weapon_Foley_Turrets_{SoundName}.{(manned ? "BeginUse" : "StopUse")}" );
		}
		if ( local )
		{
			// Gunners can walk off the gun, as in the game.
			var isWalking = Input.Pressed( "forward" ) || Input.Pressed( "backward" )
				|| Input.Pressed( "left" ) || Input.Pressed( "right" );
			if ( _sinceMannedChanged > MinMannedTime && isWalking ) AskToLeave( player );
			DrawHud();
		}
		var pressed = local && Input.Down( "attack1" );
		if ( pressed != _wasTriggerSent )
		{
			_wasTriggerSent = pressed;
			if ( local ) SetTrigger( player, pressed );
		}
		Animate( player, manned );
		UpdateEffects();
		_wasManned = manned;
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost ) return;
		if ( IsBroken )
		{
			if ( RespawnTime > 0 && _nextRespawn ) Respawn();
			return;
		}
		if ( !_triggerOwner.IsValid() || _triggerOwner != GetOccupant() ) _triggerOwner = null;
		UpdateHeat();
		var held = _triggerOwner.IsValid() && !IsOverheated && Ammo > 0;
		if ( SpinUpTime > 0 ) SpinFraction = SpinFraction.Approach( held ? 1 : 0, Time.Delta / (held ? SpinUpTime : SpinDownTime) );
		var firing = held && (SpinUpTime <= 0 || SpinFraction >= 1);
		if ( !firing )
		{
			if ( _nextShot < 0 ) _nextShot = 0;
			return;
		}
		if ( _nextShot > 0 ) return;
		_nextShot = GunFire.GetNextShotDelay( _nextShot, FireRate );
		Fire( _triggerOwner );
	}

	protected override void OnDisabled()
	{
		_motorSound?.Stop();
		_motorSound = null;
		StopFireLoop();
		_triggerOwner = null;
		_wasTriggerSent = _wasSpinning = false;
		ResetBarrels();
		ReleaseHands();
	}

	protected override void OnDestroy() => _animation.Dispose();

	/// <summary>Puts a part of the capacity back in, as an ammunition box does.</summary>
	bool ITakesAmmunition.Resupply()
	{
		if ( !Networking.IsHost || IsBroken || Ammo >= Capacity ) return false;
		Ammo = GunFire.Resupply( Ammo, Capacity );
		return true;
	}

	/// <summary>
	/// Cools the gun by one tick, as the game does. Cooling starts some time after the next round would have been due. An overheated gun
	/// waits longer, cools slower, and only fires again once it is cool enough.
	/// </summary>
	void UpdateHeat()
	{
		// Seconds since the next round would have been due.
		var restTime = _sinceShot - (FireRate > 0 ? 1 / FireRate : 0);
		if ( restTime > (IsOverheated ? OverheatTime : CoolingDelay) )
		{
			var rate = IsOverheated ? OverheatCoolingRate : CoolingRate;
			Heat = Heat.Approach( 0, Time.Delta * rate * (SpinFraction > 0 ? SpinningCoolingScale : 1) );
		}
		if ( IsOverheated && Heat <= ReadyHeat ) IsOverheated = false;
	}

	/// <summary>Fires a round.</summary>
	void Fire( PlayerController player )
	{
		var aim = WorldRotation * Rotation.From( GetAimAngles( player ) );
		var muzzle = Renderer.GetAttachment( "muzzle" )?.Position ?? WorldTransform.PointToWorld( Vector3.Up * 30 ) + aim.Forward * 30;
		var eye = CalculateEyeTransform( player ).Position;
		var sight = Scene.Trace.Ray( eye, eye + aim.Forward * BulletRange )
			.IgnoreGameObjectHierarchy( GameObject ).IgnoreGameObjectHierarchy( player.GameObject ).AsBullet().Run();
		// From the muzzle to what is under the crosshair, unless that is too near or too far to the side.
		var toSightPoint = sight.EndPosition - muzzle;
		var isUsable = toSightPoint.Length > 64 && Vector3.Dot( toSightPoint.Normal, aim.Forward ) > 0.9f;
		var direction = isUsable ? toSightPoint.Normal : aim.Forward;
		direction = (direction + GunFire.GetSpread( aim.Right, aim.Up, Spread )).Normal;

		Ammo--;
		_sinceShot = 0;
		Heat = MathF.Min( 1, Heat + HeatPerShot );
		if ( Heat >= 1 ) IsOverheated = true;
		if ( BlastRadius > 0 ) FireExplosiveRound( player, muzzle, direction );
		else FireBullet( player, muzzle, direction );
	}

	void FireExplosiveRound( PlayerController player, Vector3 muzzle, Vector3 direction )
	{
		var round = Projectile.Spawn<ExplosiveRound>(
			player.GameObject, MountName, muzzle, direction * RoundSpeed, Damage, BlastRadius, RoundModel, RoundTrail );
		round.ExplosionType = ExplosionType;
		KillIcon.Copy( GameObject, round.GameObject );
		round.FallAcceleration = RoundGravity;
		round.LaunchIgnoreRoot = GameObject;
		ShowShot( muzzle + direction * 64, false, Vector3.Zero, null, null );
	}

	/// <summary>Fires a bullet, which hits at once.</summary>
	void FireBullet( PlayerController player, Vector3 muzzle, Vector3 direction )
	{
		var hit = Scene.Trace.Ray( muzzle, muzzle + direction * BulletRange )
			.IgnoreGameObjectHierarchy( GameObject ).IgnoreGameObjectHierarchy( player.GameObject ).AsBullet().Run();
		BaseCombatWeapon.ShootBullet( hit, Damage, DamageForce.FromDamage( Damage ), player.GameObject, GameObject, BulletTags );
		ShowShot( hit.EndPosition, hit.Hit, hit.Normal, hit.GameObject, hit.Surface );
	}

	public override void OnDamage( in DamageInfo damage )
	{
		if ( !Networking.IsHost ) return;
		// The chair passes a blast on to the gunner.
		base.OnDamage( damage );
		if ( IsBroken || damage.Damage <= 0 ) return;
		Health -= damage.Damage;
		if ( Health > 0 ) return;
		IsBroken = true;
		_triggerOwner = null;
		if ( GetOccupant() is { } player ) AskToLeave( player );
		_nextRespawn = RespawnTime;
		var at = GameObject.GetBounds().Center;
		ShowExplosion( at );
		new Explosion
		{
			Source = GameObject,
			Attacker = damage.Attacker,
			Position = at,
			Radius = ExplodeRadius,
			Damage = ExplodeDamage,
			ForceScale = 1
		}.Spawn( playPrefabSound: false, playPrefabParticle: false );
		if ( RespawnTime <= 0 ) Invoke( 0.5f, GameObject.Destroy );
	}

	void Respawn()
	{
		Ammo = Capacity;
		Health = MaxHealth;
		Heat = 0;
		SpinFraction = 0;
		IsOverheated = false;
		IsBroken = false;
	}
}
