using System;

namespace Source1.Mcv;

/// <summary>
/// Hurts someone who has breathed the gas of a <see cref="ZombieCloud"/>, and goes on for a while after they have left it. The numbers are
/// the game's vietnam_poison_aftermath settings.
/// </summary>
[Hide]
public sealed class ZombiePoison : Component
{
	// Duration and Interval are in seconds.
	const float Duration = 4, Interval = 0.2f, Damage = 1;
	/// <summary>The color that covers the view of someone who breathes the gas.</summary>
	static readonly Color Sick = new( 0.3f, 0.36f, 0.1f, 0.3f );
	TimeUntil _expires, _next;
	GameObject _source;

	/// <summary>Poisons someone, or makes the poison that they already have last longer.</summary>
	internal static void Give( GameObject victim, GameObject source )
	{
		if ( Npcs.HealthOf( victim ) is not { Health: > 0 } ) return;
		var poison = victim.GetOrAddComponent<ZombiePoison>();
		poison.Flags |= ComponentFlags.NotSaved | ComponentFlags.NotNetworked;
		poison._expires = Duration;
		poison._source = source;
		ZombieEffects.Blind( victim, Sick, 1.5f );
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || _next > 0 ) return;
		_next = Interval;
		if ( _expires <= 0 || Npcs.HealthOf( GameObject ) is not { Health: > 0 } health )
		{
			Destroy();
			return;
		}
		var attacker = _source.IsValid() ? _source : null;
		var harm = new DamageInfo( Damage, attacker, attacker ) { Position = WorldPosition };
		harm.Tags.Add( "gas" );
		health.OnDamage( harm );
	}
}
