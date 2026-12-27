using System;

namespace Source1.Mcv;

/// <summary>
/// Hurts someone who has breathed the gas of a <see cref="ZombieGasCloud"/>, and goes on for a while after they have left it. Lives on the
/// victim, on the host. The numbers are the game's vietnam_poison_aftermath settings.
/// </summary>
[Hide]
public sealed class ZombiePoison : Component
{
	/// <summary>In seconds.</summary>
	const float Duration = 4;
	/// <summary>In seconds.</summary>
	const float Interval = 0.2f;
	/// <summary>Per <see cref="Interval"/>.</summary>
	const float Damage = 1;
	/// <summary>Color over the view of a player who breathes the gas.</summary>
	static readonly Color ViewTint = new( 0.3f, 0.36f, 0.1f, 0.3f );
	TimeUntil _expires;
	TimeUntil _nextDamage;
	GameObject _attacker;

	/// <summary>Poisons someone, or renews the poison that they already have.</summary>
	internal static void Apply( GameObject victim, GameObject attacker )
	{
		if ( Npcs.HealthOf( victim ) is not { Health: > 0 } ) return;
		var poison = victim.GetOrAddComponent<ZombiePoison>();
		poison.Flags |= ComponentFlags.NotSaved | ComponentFlags.NotNetworked;
		poison._expires = Duration;
		poison._attacker = attacker;
		ZombieEffects.BlindPlayer( victim, ViewTint, 1.5f );
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || _nextDamage > 0 ) return;
		_nextDamage = Interval;
		if ( _expires <= 0 || Npcs.HealthOf( GameObject ) is not { Health: > 0 } health )
		{
			Destroy();
			return;
		}
		var attacker = _attacker.IsValid() ? _attacker : null;
		var harm = new DamageInfo( Damage, attacker, attacker ) { Position = WorldPosition };
		harm.Tags.Add( "gas" );
		health.OnDamage( harm );
	}
}
