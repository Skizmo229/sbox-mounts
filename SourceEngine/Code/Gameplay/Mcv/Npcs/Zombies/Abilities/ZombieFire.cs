using System;

namespace Source1.Mcv;

/// <summary>Makes a zombie hurt enemies who are close to it, and set them on fire.</summary>
[Title( "MCV Zombie Fire" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class ZombieFire : ZombieBehaviour
{
	/// <summary>Damage per <see cref="DamageInterval"/>.</summary>
	[Property] public float Damage { get; set; } = 1;
	/// <summary>In seconds.</summary>
	[Property] public float DamageInterval { get; set; } = 0.2f;
	/// <summary>Seconds that a victim keeps burning.</summary>
	[Property] public float BurnTime { get; set; } = 2;

	/// <summary>In inches.</summary>
	const float BurnRange = 44;
	TimeUntil _nextDamage;

	void Ignite( GameObject victim ) => Burning.Ignite( victim, GameObject, GameObject, BurnTime );

	internal override void OnClawHit( GameObject victim ) => Ignite( victim );

	public override bool Think( GameObject target )
	{
		if ( _nextDamage > 0 ) return false;
		_nextDamage = DamageInterval;
		var center = WorldPosition + Vector3.Up * 36;
		foreach ( var victim in FindVictims( center, BurnRange ).ToArray() )
		{
			if ( Zombie.GetGroundDistance( victim ) > BurnRange || !HasLineOfSight( victim ) ) continue;
			Npc.Damage( victim, center, Npcs.CapturePoint( victim ), "burn", Damage );
			Ignite( victim );
		}
		return false;
	}
}
