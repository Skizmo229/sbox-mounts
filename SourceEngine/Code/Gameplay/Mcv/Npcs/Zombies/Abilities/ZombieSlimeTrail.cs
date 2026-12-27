using System;

namespace Source1.Mcv;

/// <summary>Makes a zombie with a leaking barrel on its back leave <see cref="ZombieSlimePool"/>s while it chases someone.</summary>
[Title( "MCV Zombie Slime Trail" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class ZombieSlimeTrail : ZombieBehaviour
{
	/// <summary>Damage of stepping in a pool.</summary>
	[Property] public float Damage { get; set; } = 15;
	/// <summary>Seconds until a pool dries up.</summary>
	[Property] public float PoolLifetime { get; set; } = 21;

	/// <summary>In inches. Chosen for this mount: the game has no setting for it.</summary>
	const float PoolSpacing = 160;
	Vector3 _lastPoolPosition;

	protected override void OnStart() => _lastPoolPosition = WorldPosition;

	public override bool Think( GameObject target )
	{
		if ( !target.IsValid() || Npc.IsAirborne || WorldPosition.Distance( _lastPoolPosition ) < PoolSpacing ) return false;
		_lastPoolPosition = WorldPosition;
		var above = WorldPosition - WorldRotation.Forward * 20 + Vector3.Up * 40;
		var ground = Scene.Trace.Ray( above, above + Vector3.Down * 120 )
			.WithoutTags( "trigger", "player", "npc", "projectile", "debris", "playerclip" ).IgnoreGameObjectHierarchy( GameObject ).Run();
		var isFlat = ground.Normal.z > 0.7f;
		if ( ground.Hit && isFlat ) ZombieSlimePool.Spawn( GameObject, MountName, ground.HitPosition, ground.Normal, Damage, PoolLifetime );
		return false;
	}
}
