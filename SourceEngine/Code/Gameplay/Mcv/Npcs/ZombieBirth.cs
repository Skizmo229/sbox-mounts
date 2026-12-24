using System;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>
/// Makes a zombie elephant give birth to zombie rats while it hunts someone, one every few seconds (elephant_spawn_rat_timer). How many of
/// its rats can be alive at once is our choice: the game limits them by the rules of its waves, which the Sandbox game doesn't have.
/// </summary>
[Hide]
public sealed class ZombieBirth : ZombieBehaviour
{
	/// <summary>Seconds between two births.</summary>
	[Property] public float Interval { get; set; } = 3.5f;
	/// <summary>How many of the elephant's rats can be alive at once.</summary>
	[Property] public int MostAlive { get; set; } = 6;
	TimeUntil _next;
	/// <summary>The rats that this elephant gave birth to.</summary>
	readonly List<GameObject> _young = [];

	protected override void OnStart() => _next = Interval;

	public override bool Think( GameObject target )
	{
		if ( !target.IsValid() || _next > 0 ) return false;
		_next = Interval;
		_young.RemoveAll( rat => !rat.IsValid() || Npcs.HealthOf( rat ) is not { Health: > 0 } );
		if ( _young.Count >= MostAlive || MountContent.Prefab( Mount, "zombie_rat" ) is not { } prefab ) return false;

		// The rat comes out behind the elephant, from under its tail.
		var spot = WorldPosition - WorldRotation.Forward * 90 + Vector3.Up * 24;
		var ground = Scene.Trace.Ray( spot, spot - Vector3.Up * 96 ).IgnoreGameObjectHierarchy( GameObject )
			.WithoutTags( "trigger", "npc", "player", "playerclip" ).Run();
		if ( !ground.Hit ) return false;
		var place = new Transform( ground.EndPosition, Rotation.FromYaw( WorldRotation.Yaw() + 180 ) );
		var rat = GameObject.GetPrefab( prefab.ResourcePath ).Clone( new CloneConfig { Transform = place, StartEnabled = true } );
		if ( !rat.IsValid() ) return false;
		rat.NetworkSpawn();
		_young.Add( rat );
		ZombieEffects.Burst( Mount, "vietnam_zombies_elephant_birth", ground.EndPosition, Rotation.Identity,
			"Vietnam_Zombie_Elephant.Birth" );
		return false;
	}
}
