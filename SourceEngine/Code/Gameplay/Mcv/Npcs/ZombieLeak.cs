using System;

namespace Source1.Mcv;

/// <summary>
/// Makes a zombie with a leaking barrel on its back leave pools of slime while it chases someone. See <see cref="ZombieSlime"/>.
/// </summary>
[Title( "MCV Zombie Leak" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class ZombieLeak : ZombieBehaviour
{
	/// <summary>Damage of stepping in a pool.</summary>
	[Property] public float Damage { get; set; } = 15;
	/// <summary>Seconds until a pool dries up.</summary>
	[Property] public float Lifetime { get; set; } = 21;

	// How far the zombie walks from one pool to the next, in inches. The game's settings don't have this, so the number is ours.
	const float Spacing = 160;
	/// <summary>Where the zombie left the last pool.</summary>
	Vector3 _last;

	protected override void OnStart() => _last = WorldPosition;

	public override bool Think( GameObject target )
	{
		if ( !target.IsValid() || Npc.IsAirborne || WorldPosition.Distance( _last ) < Spacing ) return false;
		_last = WorldPosition;
		var above = WorldPosition - WorldRotation.Forward * 20 + Vector3.Up * 40;
		var ground = Scene.Trace.Ray( above, above + Vector3.Down * 120 )
			.WithoutTags( "trigger", "player", "npc", "projectile", "debris", "playerclip" ).IgnoreGameObjectHierarchy( GameObject ).Run();
		var isFlat = ground.Normal.z > 0.7f;
		if ( ground.Hit && isFlat ) ZombieSlime.Drop( GameObject, Mount, ground.HitPosition, ground.Normal, Damage, Lifetime );
		return false;
	}
}
