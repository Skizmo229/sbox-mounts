using System;

namespace Source1;

// What a weapon can do differently for one game. By default these members change nothing.
public abstract partial class Weapon
{
	/// <summary>
	/// The bone of the third-person model that carries a second gun, for the left hand to hold. Null looks for the bones that other games
	/// use.
	/// </summary>
	internal virtual string LeftGunBone => null;
	/// <summary>
	/// Whether the muzzle flashes that the weapon's animations ask for are shown. False for a weapon that draws what leaves its muzzle
	/// itself.
	/// </summary>
	internal virtual bool HasMuzzleFlash => true;
	/// <summary>
	/// Whether the weapon is set to its other use, such as a launcher under a rifle's barrel, which has clips of its own on the same view
	/// model.
	/// </summary>
	internal virtual bool UsesSwitchedClips => false;

	/// <summary>Ends the reload that the holder's body plays, while the weapon goes on with its own.</summary>
	internal void EndBodyReload() => PostWeaponEvent( WeaponEvents.ReloadCancel );
}

public partial class ProjectileWeapon
{
	/// <summary>Lets go of the weapon without winding up for a throw, such as to set it down.</summary>
	/// <param name="clip">The clip to play.</param>
	/// <param name="delay">Seconds until the projectile leaves the hand.</param>
	/// <param name="duration">Seconds until the next one is drawn.</param>
	/// <returns>False if the weapon was busy with another throw.</returns>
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

	/// <summary>
	/// Whether an underhand throw launches the projectile of <see cref="SpawnProjectile"/> too, instead of HL2's grenade.
	/// </summary>
	protected virtual bool OwnsUnderhandThrow => false;
}

/// <summary>
/// An object that is lighter than its model, and that hits should still move only as fast as one of the model's weight. Implemented by
/// Military Conflict: Vietnam's WeaponWeight, and asked for by <see cref="Weapon"/> through <see cref="Source1.PushShare.Of"/>.
/// </summary>
internal interface IPushShare
{
	/// <summary>The share of a hit's push that the object takes, from 0 to 1.</summary>
	float PushShare { get; }
}

/// <summary>Looks up <see cref="IPushShare"/>.</summary>
internal static class PushShare
{
	/// <summary>The share of a hit's push that an object takes. 1 for anything without <see cref="IPushShare"/>.</summary>
	internal static float Of( GameObject target ) =>
		target.IsValid() && target.GetComponentInParent<IPushShare>() is { } shared ? shared.PushShare : 1;
}
