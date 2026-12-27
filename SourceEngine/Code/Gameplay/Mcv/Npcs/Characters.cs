using System;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>Questions about players and NPCs alike.</summary>
static class Characters
{
	/// <summary>The player or NPC that a physics object belongs to, or null.</summary>
	internal static GameObject FindOwner( GameObject child ) =>
		child.GetComponentInParent<PlayerController>()?.GameObject ?? child.GetComponentInParent<BaseNpc>()?.GameObject;

	/// <summary>The nearest living player or NPC within a radius in inches that passes the filter, or null.</summary>
	internal static GameObject FindNearest( Scene scene, Vector3 position, float radius, Func<GameObject, bool> filter ) =>
		scene.FindInPhysics( new Sphere( position, radius ) )
			.Select( FindOwner )
			.Where( person => person.IsValid() && filter( person ) && Npcs.HealthOf( person ) is { Health: > 0 } )
			.OrderBy( person => person.WorldPosition.DistanceSquared( position ) ).FirstOrDefault();

	/// <summary>The part of the body that was hit, as in the names of the game's flinch clips.</summary>
	internal static string GetFlinchRegion( DamageInfo damage ) => NpcFlinch.HitRegion( damage ).Gesture switch
	{
		"ACT_GESTURE_FLINCH_HEAD" => "head",
		"ACT_GESTURE_FLINCH_STOMACH" => "stomach",
		"ACT_GESTURE_FLINCH_LEFTARM" => "arm_left",
		"ACT_GESTURE_FLINCH_RIGHTARM" => "arm_right",
		"ACT_GESTURE_FLINCH_LEFTLEG" => "leg_left",
		"ACT_GESTURE_FLINCH_RIGHTLEG" => "leg_right",
		_ => "chest"
	};
}
