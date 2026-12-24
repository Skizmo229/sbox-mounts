using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>Finds out who was found or hit, and where.</summary>
static class Characters
{
	/// <summary>The player or the NPC that a physics object belongs to, or null for anything else.</summary>
	internal static GameObject Of( GameObject thing ) =>
		thing.GetComponentInParent<PlayerController>()?.GameObject ?? thing.GetComponentInParent<BaseNpc>()?.GameObject;

	/// <summary>The part of the body that was hit, as the names of the flinch clips have it.</summary>
	internal static string HitPart( DamageInfo damage ) => NpcFlinch.HitRegion( damage ).Gesture switch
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
