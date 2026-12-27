namespace Source1.Mcv;

/// <summary>Firing rounds that fly: rockets, grenades, bolts and flares. Launchers do this, and rifles in grenade mode.</summary>
public partial class Firearm
{
	/// <summary>Path of the model of the round that the weapon fires, relative to the mount.</summary>
	[Property] public string RoundModel { get; set; }
	/// <summary>Particle effect that trails behind the round.</summary>
	[Property] public string RoundTrail { get; set; }
	/// <summary>The game's name for the kind of explosion, such as rpgrocket. Null for the one of an underbarrel grenade.</summary>
	[Property] public string ExplosionType { get; set; }
	/// <summary>Sound of the explosion. Null for the usual one.</summary>
	[Property] public string ExplosionSound { get; set; }

	private protected void FireRound( Launcher.RoundTypes round )
	{
		if ( IsHeld && !TakePrimaryAmmo( 1 ) )
		{
			DryFire();
			return;
		}
		TimeSinceShoot = 0;
		SetNextFire( PrimaryDelay );
		ShootEffects();
		KickView();
		var spread = CurrentSpread.x * 0.5f;
		var spreadRotation = Rotation.From( Game.Random.Float( -spread, spread ), Game.Random.Float( -spread, spread ), 0 );
		var aim = Rotation.LookAt( AimRay.Forward ) * spreadRotation;
		SpawnRound( AimRay.Position, aim.Forward, round, GrenadeMode );
	}

	/// <param name="grenade">Whether the round is the grenade of a rifle, whose numbers are in another script.</param>
	[Rpc.Host( NetFlags.OwnerOnly )]
	void SpawnRound( Vector3 eye, Vector3 forward, Launcher.RoundTypes type, bool grenade )
	{
		if ( (grenade ? GrenadeData : Script) is not { } script ) return;
		var attacker = AttackInstigator;
		var velocity = forward * script.LaunchSpeed * Units.InchesPerMeter;
		var mount = MountContent.OfWeapon( this );
		switch ( type )
		{
			case Launcher.RoundTypes.Bolt:
				var bolt = Projectile.Spawn<CrossbowBolt>( attacker, mount, eye, velocity,
					Ballistics.Damage, 0, RoundModel, RoundTrail, this );
				bolt.Script = script;
				break;
			case Launcher.RoundTypes.Flare:
				Projectile.Spawn<Flare>( attacker, mount, eye, velocity, Ballistics.Damage, 0, RoundModel, RoundTrail, this );
				break;
			default:
				var round = Projectile.Spawn<ExplosiveRound>( attacker, mount, eye, velocity,
					script.ExplosionDamage, script.ExplosionRadius, RoundModel, RoundTrail, this );
				round.ExplosionType = ExplosionType ?? round.ExplosionType;
				round.ExplosionSound = ExplosionSound;
				round.IgniteRadius = script.TotalIgniteRadius;
				break;
		}
	}
}
