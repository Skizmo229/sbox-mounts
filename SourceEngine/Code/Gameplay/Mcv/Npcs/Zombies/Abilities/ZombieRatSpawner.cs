using System;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>
/// Makes a zombie elephant give birth to zombie rats while it hunts someone, one every few seconds (elephant_spawn_rat_timer). The game
/// limits their number by the rules of its waves, which this mount doesn't have, so <see cref="MaxAlive"/> is this mount's own.
/// </summary>
[Hide]
public sealed class ZombieRatSpawner : ZombieBehaviour
{
	/// <summary>Seconds between two births.</summary>
	[Property] public float Interval { get; set; } = 3.5f;
	/// <summary>How many of this elephant's rats can be alive at once.</summary>
	[Property] public int MaxAlive { get; set; } = 6;
	TimeUntil _nextBirth;
	readonly List<GameObject> _rats = [];

	protected override void OnStart() => _nextBirth = Interval;

	public override bool Think( GameObject target )
	{
		if ( !target.IsValid() || _nextBirth > 0 ) return false;
		_nextBirth = Interval;
		_rats.RemoveAll( rat => !rat.IsValid() || Npcs.HealthOf( rat ) is not { Health: > 0 } );
		if ( _rats.Count >= MaxAlive || MountContent.Prefab( MountName, "zombie_rat" ) is not { } prefab ) return false;

		// From under the tail.
		var spot = WorldPosition - WorldRotation.Forward * 90 + Vector3.Up * 24;
		var ground = Scene.Trace.Ray( spot, spot - Vector3.Up * 96 ).IgnoreGameObjectHierarchy( GameObject )
			.WithoutTags( "trigger", "npc", "player", "playerclip" ).Run();
		if ( !ground.Hit ) return false;
		var place = new Transform( ground.EndPosition, Rotation.FromYaw( WorldRotation.Yaw() + 180 ) );
		var rat = GameObject.GetPrefab( prefab.ResourcePath ).Clone( new CloneConfig { Transform = place, StartEnabled = true } );
		if ( !rat.IsValid() ) return false;
		rat.NetworkSpawn();
		_rats.Add( rat );
		ZombieEffects.PlayEffect( MountName, "vietnam_zombies_elephant_birth", ground.EndPosition, Rotation.Identity,
			"Vietnam_Zombie_Elephant.Birth" );
		return false;
	}
}
