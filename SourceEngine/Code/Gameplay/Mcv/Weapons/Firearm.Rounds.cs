namespace Source1.Mcv;

/// <summary>Firing rounds that fly, such as rockets and grenades. A rifle does this too while it's set to its grenade.</summary>
public partial class Firearm
{
	/// <summary>The path of the model of the round that the weapon fires.</summary>
	[Property] public string RoundModel { get; set; }
	/// <summary>The particle effect that trails behind the round.</summary>
	[Property] public string RoundTrail { get; set; }
	/// <summary>The game's name for the kind of explosion that the round makes.</summary>
	[Property] public string BlastFamily { get; set; }
	/// <summary>The sound of that explosion. Null for the usual one.</summary>
	[Property] public string BlastSound { get; set; }

	/// <summary>Fires one round, with the kick and the effects of a shot.</summary>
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
		var stray = Rotation.From( Game.Random.Float( -spread, spread ), Game.Random.Float( -spread, spread ), 0 );
		var aim = Rotation.LookAt( AimRay.Forward ) * stray;
		Launch( AimRay.Position, aim.Forward, round, GrenadeMode );
	}

	/// <summary>On the host: sends a round on its way.</summary>
	/// <param name="eye">Where the holder's eyes are.</param>
	/// <param name="forward">The direction it goes in.</param>
	/// <param name="type">The kind of round.</param>
	/// <param name="grenade">Whether the round is the grenade of a rifle, whose numbers are in another script.</param>
	[Rpc.Host( NetFlags.OwnerOnly )]
	void Launch( Vector3 eye, Vector3 forward, Launcher.RoundTypes type, bool grenade )
	{
		if ( (grenade ? Grenade : Script) is not { } script ) return;
		var attacker = AttackInstigator;
		var velocity = forward * script.LaunchSpeed * Rounds.Metre;
		var mount = MountContent.OfWeapon( this );
		switch ( type )
		{
			case Launcher.RoundTypes.Bolt:
				var bolt = Projectile.Spawn<Bolt>( attacker, mount, eye, velocity, Ballistics.Damage, 0, RoundModel, RoundTrail, this );
				bolt.Script = script;
				break;
			case Launcher.RoundTypes.Flare:
				Projectile.Spawn<Flare>( attacker, mount, eye, velocity, Ballistics.Damage, 0, RoundModel, RoundTrail, this );
				break;
			default:
				var round = Projectile.Spawn<ExplosiveRound>( attacker, mount, eye, velocity,
					script.ExplosionDamage, script.ExplosionRadius, RoundModel, RoundTrail, this );
				round.Family = BlastFamily ?? round.Family;
				round.BlastSound = BlastSound;
				round.IgniteRadius = script.IgniteReach;
				break;
		}
	}
}
