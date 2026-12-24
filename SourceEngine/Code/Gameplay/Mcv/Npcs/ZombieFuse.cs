using System;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>
/// Makes a zombie rat burst some time after it spawns (rat_explode_time in cfg/zombie_skill.cfg). The game has a sound for it but doesn't
/// say that it harms anyone, so the rat only dies in a spray of blood.
/// </summary>
[Hide]
public sealed class ZombieFuse : ZombieBehaviour
{
	/// <summary>Seconds until the rat bursts.</summary>
	[Property] public float Delay { get; set; } = 45;
	TimeSince _alive;

	protected override void OnStart() => _alive = 0;

	public override bool Think( GameObject target )
	{
		if ( _alive < Delay || Npc.Health <= 0 ) return false;
		ZombieEffects.Burst( Mount, "vietnam_impact_blood_gib_small", WorldPosition + Vector3.Up * 6,
				Rotation.Identity, "Vietnam_Zombie_Rat.Explode" );
		Npc.Damage( GameObject, WorldPosition, WorldPosition, DamageTags.Explosion, Npc.Health + 1 );
		return true;
	}
}
