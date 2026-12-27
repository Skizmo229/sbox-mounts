using System;

namespace Source1.Mcv;

/// <summary>Fires a round, on the host: a gallon of fuel, a missile, a shell, a bomb or a bullet.</summary>
public sealed partial class VehicleGun
{
	/// <summary>Inches.</summary>
	const float BulletRange = 20000;
	/// <summary>Half angle of the flame's cone.</summary>
	const float FlameSpreadDegrees = 4;

	static readonly TagSet BulletTags = new( [DamageTags.Bullet] );
	readonly FlameJet _flames = new();

	/// <summary>The end of a barrel, by its number from 0.</summary>
	GameObject GetMuzzle( int index )
	{
		if ( Barrels.Count > 0 ) return Barrels[index.Clamp( 0, Barrels.Count - 1 )];
		return index == 1 ? SecondMuzzle : Muzzle;
	}

	/// <summary>Number of the barrel that fires next.</summary>
	int GetNextBarrel()
	{
		if ( Barrels.Count > 0 ) return (RoundsPerLoad - LoadedRounds) % Barrels.Count;
		return _isSecondBarrelNext && SecondMuzzle.IsValid() ? 1 : 0;
	}

	void Fire( PlayerController gunner )
	{
		var barrelIndex = GetNextBarrel();
		_isSecondBarrelNext = barrelIndex == 0;
		var muzzle = GetMuzzle( barrelIndex ).WorldTransform;
		var direction = (muzzle.Forward + GunFire.GetSpread( muzzle.Right, muzzle.Up, Spread )).Normal;
		Ammo--;
		if ( --LoadedRounds <= 0 )
		{
			_reloadEnds = ReloadTime;
			ReloadSecondsLeft = (int)MathF.Ceiling( ReloadTime );
		}

		if ( FlameReach > 0 )
		{
			ThrowFlame( gunner, muzzle );
			return;
		}
		// Such a gun fires too fast for single shots to be heard.
		if ( LoopSound is not null ) (IsFiringContinuously, _sinceContinuousShot) = (true, 0);
		var body = GameObject.Root.GetComponent<Rigidbody>();
		if ( MissileAcceleration > 0 )
		{
			LaunchMissile( gunner, barrelIndex, muzzle.Position, direction );
			return;
		}
		if ( BlastRadius > 0 ) FireShell( gunner, barrelIndex, muzzle.Position, direction, body );
		else FireBullet( gunner, barrelIndex, muzzle.Position, direction );
		// A spade in the ground takes most of the recoil.
		var impulse = Turret?.Spade is { IsDugIn: true } ? RecoilImpulse * VehicleSpade.RecoilFraction : RecoilImpulse;
		if ( impulse > 0 && body.IsValid() ) body.ApplyImpulseAt( muzzle.Position, muzzle.Backward * impulse * Units.InchesPerMeter );
	}

	void ThrowFlame( PlayerController gunner, Transform muzzle )
	{
		IsFiringContinuously = true;
		_sinceContinuousShot = 0;
		var trace = Scene.Trace.Ray( muzzle.Position, muzzle.Position )
			.IgnoreGameObjectHierarchy( GameObject.Root ).WithoutTags( TraceTags.NonTarget );
		var burst = new FlameJet.Burst( muzzle.Position, muzzle.Forward, FlameReach, FlameSpreadDegrees, Damage, 1 / FireRate );
		_flames.DamageTargets( trace, burst, gunner.GameObject, GameObject.Root );
	}

	void LaunchMissile( PlayerController gunner, int barrelIndex, Vector3 from, Vector3 direction )
	{
		var missile = Projectile.Spawn<GuidedMissile>(
			gunner.GameObject, MountName, from, direction * GuidedMissile.LaunchSpeed, Damage, BlastRadius, ShellModel, ShellTrail );
		missile.ExplosionType = ExplosionType;
		KillIcon.Attach( missile.GameObject, KillIconName );
		(missile.Launcher, missile.Acceleration, missile.BurnTime) = (Turret, MissileAcceleration, BurnTime);
		(missile.MaxAxisSpeed, missile.FallAcceleration, missile.PiercingDamage) = (ShellSpeed, 0, PiercingDamage);
		missile.LaunchIgnoreRoot = GameObject.Root;
		ShowShot( barrelIndex, from + direction * BulletRange, false, Vector3.Zero, null, null );
	}

	/// <summary>Fires a shell, or drops a bomb.</summary>
	/// <param name="body">The vehicle's body, whose speed the shell starts with.</param>
	void FireShell( PlayerController gunner, int barrelIndex, Vector3 from, Vector3 direction, Rigidbody body )
	{
		var vehicleVelocity = body.IsValid() ? body.GetVelocityAtPoint( from ) : Vector3.Zero;
		var shell = Projectile.Spawn<ExplosiveRound>(
			gunner.GameObject, MountName, from, direction * ShellSpeed + vehicleVelocity, Damage, BlastRadius, ShellModel, ShellTrail );
		shell.ExplosionType = ExplosionType;
		KillIcon.Attach( shell.GameObject, KillIconName );
		// A bomb has no speed of its own, so it gets a limit that it doesn't reach.
		shell.MaxAxisSpeed = ShellSpeed > 0 ? ShellSpeed * 1.1f + vehicleVelocity.Length : 20000;
		shell.PiercingDamage = PiercingDamage;
		if ( !ShellsFall ) shell.FallAcceleration = 0;
		shell.LaunchIgnoreRoot = GameObject.Root;
		var end = from + direction * BulletRange;
		if ( ShellsGlow )
			end = Scene.Trace.Ray( from, end )
				.IgnoreGameObjectHierarchy( GameObject.Root ).WithoutTags( TraceTags.NonTarget ).Run().EndPosition;
		ShowShot( barrelIndex, end, false, Vector3.Zero, null, null );
	}

	/// <summary>Fires a bullet, which hits at once.</summary>
	void FireBullet( PlayerController gunner, int barrelIndex, Vector3 from, Vector3 direction )
	{
		var hit = Scene.Trace.Ray( from, from + direction * BulletRange ).IgnoreGameObjectHierarchy( GameObject.Root ).AsBullet().Run();
		BaseCombatWeapon.ShootBullet( hit, Damage, DamageForce.FromDamage( Damage ), gunner.GameObject,
			KillIcon.GetDamageSource( Scene, KillIconName ) ?? GameObject.Root, BulletTags );
		ShowShot( barrelIndex, hit.EndPosition, hit.Hit, hit.Normal, hit.GameObject, hit.Surface );
	}
}
