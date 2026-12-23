namespace Source1;

internal static class DamageForce
{
	[ConVar( "phys_pushscale", ConVarFlags.Server | ConVarFlags.Replicated, Min = 0, Help = "Multiplier for mounted Source weapon and NPC damage impulses." )]
	public static float PushScale { get; set; } = 1f;

	internal static float FromDamage( float damage ) => damage * ImpulsePerDamage * PushScale;

	/// <summary>One point of base damage imparts a speed change of 4 units/s to a 75 kg body.</summary>
	internal const float ImpulsePerDamage = 75 * 4;

	/// <summary>The share of a hit's push that something takes, which is all of it for anything that doesn't say otherwise.</summary>
	internal static float ShareOf( GameObject target ) => target.IsValid() && target.GetComponentInParent<IPushShare>() is { } shared ? shared.PushShare : 1;
}

/// <summary>Something whose weight isn't its model's, and that hits push only as hard as they would one of the model's weight.</summary>
internal interface IPushShare
{
	float PushShare { get; }
}
