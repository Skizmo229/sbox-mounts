using System;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>
/// A zombie rat bursts by itself some time after it comes (cfg/zombie_skill.cfg's rat_explode_time). The game names the sound for
/// it but says nothing of any harm it does, so it only dies, in a spray of blood.
/// </summary>
[Hide]
public sealed class ZombieFuse : ZombieBehaviour
{
	[Property] public float Delay { get; set; } = 45;
	TimeSince _alive;

	protected override void OnStart() => _alive = 0;

	public override bool Think( GameObject target )
	{
		if ( _alive < Delay || Npc.Health <= 0 ) return false;
		ZombieEffects.Burst( Mount, "vietnam_impact_blood_gib_small", WorldPosition + Vector3.Up * 6, Rotation.Identity, "Vietnam_Zombie_Rat.Explode" );
		Npc.Damage( GameObject, WorldPosition, WorldPosition, DamageTags.Explosion, Npc.Health + 1 );
		return true;
	}
}

/// <summary>
/// A zombie elephant gives birth to zombie rats while it hunts someone, one every few seconds (elephant_spawn_rat_timer). How many
/// may be about at once is ours: the game's wave rules cap them, which the sandbox has none of.
/// </summary>
[Hide]
public sealed class ZombieBirth : ZombieBehaviour
{
	[Property] public float Interval { get; set; } = 3.5f;
	[Property] public int MostAlive { get; set; } = 6;
	TimeUntil _next;
	readonly List<GameObject> _young = [];

	protected override void OnStart() => _next = Interval;

	public override bool Think( GameObject target )
	{
		if ( !target.IsValid() || _next > 0 ) return false;
		_next = Interval;
		_young.RemoveAll( rat => !rat.IsValid() || Npcs.HealthOf( rat ) is not { Health: > 0 } );
		if ( _young.Count >= MostAlive || MountContent.Prefab( Mount, "zombie_rat" ) is not { } prefab ) return false;

		// Out from under its tail.
		var spot = WorldPosition - WorldRotation.Forward * 90 + Vector3.Up * 24;
		var ground = Scene.Trace.Ray( spot, spot - Vector3.Up * 96 ).IgnoreGameObjectHierarchy( GameObject ).WithoutTags( "trigger", "npc", "player", "playerclip" ).Run();
		if ( !ground.Hit ) return false;
		var rat = GameObject.GetPrefab( prefab.ResourcePath ).Clone( new CloneConfig { Transform = new Transform( ground.EndPosition, Rotation.FromYaw( WorldRotation.Yaw() + 180 ) ), StartEnabled = true } );
		if ( !rat.IsValid() ) return false;
		rat.NetworkSpawn();
		_young.Add( rat );
		ZombieEffects.Burst( Mount, "vietnam_zombies_elephant_birth", ground.EndPosition, Rotation.Identity, "Vietnam_Zombie_Elephant.Birth" );
		return false;
	}
}
