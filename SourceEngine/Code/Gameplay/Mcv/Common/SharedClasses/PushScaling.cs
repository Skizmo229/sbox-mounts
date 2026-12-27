namespace Source1;

/// <summary>
/// An object that is lighter than its model, but that hits should only move as fast as one of the model's weight. Implemented by
/// WeaponWeight of Military Conflict: Vietnam, used by <see cref="Weapon"/>.
/// </summary>
internal interface IPushScaled
{
	/// <summary>The share of a hit's push that the object takes, from 0 to 1.</summary>
	float PushScale { get; }
}

internal static class PushScaling
{
	/// <summary>The share of a hit's push that an object takes. 1 for anything without <see cref="IPushScaled"/>.</summary>
	internal static float GetScale( GameObject target ) =>
		target.IsValid() && target.GetComponentInParent<IPushScaled>() is { } shared ? shared.PushScale : 1;
}
