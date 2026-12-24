using System;

namespace Source1;

public abstract partial class Weapon
{
	/// <summary>The bone of the held model that carries a second gun, for the left hand to hold. Null for the usual names.</summary>
	internal virtual string LeftGunBone => null;
	/// <summary>False for a weapon that draws what leaves its muzzle itself, whatever its animations ask for.</summary>
	internal virtual bool HasMuzzleFlash => true;
	/// <summary>Whether it's set to its other use, which has clips of its own on the same viewmodel.</summary>
	internal virtual bool UsesSwitchedClips => false;
}

public partial class ProjectileWeapon
{
	/// <summary>Lets go of it with no windup, such as to set it down, and says whether it was free to.</summary>
	protected bool Release( string clip, float delay, float duration )
	{
		if ( _primed || _releasePending || _redrawPending ) return false;
		_throwStyle = ThrowStyle.Lob;
		_releaseAttacker = Attacker;
		ThrowEffects( clip, released: true );
		_releasePending = true;
		_releaseAt = delay;
		_redrawAt = duration;
		SetNextFire( Math.Max( PrimaryDelay, duration + RedrawDuration ) );
		return true;
	}

	/// <summary>Whether an underhand throw launches <see cref="SpawnProjectile"/> too, instead of HL2's grenade.</summary>
	protected virtual bool OwnsUnderhandThrow => false;
}

/// <summary>Something whose weight isn't its model's, and that hits push only as hard as they would one of the model's weight.</summary>
internal interface IPushShare
{
	float PushShare { get; }
}

internal static class PushShare
{
	/// <summary>The share of a hit's push that something takes, which is all of it for anything that doesn't say otherwise.</summary>
	internal static float Of( GameObject target ) => target.IsValid() && target.GetComponentInParent<IPushShare>() is { } shared ? shared.PushShare : 1;
}
