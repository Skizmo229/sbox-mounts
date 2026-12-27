using System;

namespace Source1;

// What a weapon can do differently for one game. The virtual members change nothing by default.
public abstract partial class Weapon
{
	/// <summary>The bone with a second gun, for the left hand. Null looks for the bones that other games use.</summary>
	internal virtual string LeftGunBone => null;
	/// <summary>Whether the muzzle flashes of the weapon's animations are shown. False for a weapon that draws them itself.</summary>
	internal virtual bool HasMuzzleFlash => true;
	/// <summary>Whether the weapon is in its alternate mode, such as the launcher under a rifle's barrel (ViewModel.Mcv.cs).</summary>
	internal virtual bool UsesAlternateModeClips => false;

	/// <summary>Ends the reload that the holder's body plays, while the weapon goes on with its own.</summary>
	internal void EndBodyReload() => PostWeaponEvent( WeaponEvents.ReloadCancel );
}

public partial class ProjectileWeapon
{
	/// <summary>Whether underhand throws launch <see cref="SpawnProjectile"/>'s projectile too, instead of HL2's grenade.</summary>
	protected virtual bool UnderhandUsesOwnProjectile => false;

	/// <summary>Lets go of the weapon without winding up for a throw, such as to set it down.</summary>
	/// <param name="releaseDelay">Seconds until the projectile leaves the hand.</param>
	/// <param name="redrawDelay">Seconds until the next one is drawn.</param>
	/// <returns>False if the weapon was busy with another throw.</returns>
	protected bool ReleaseWithoutWindup( string clip, float releaseDelay, float redrawDelay )
	{
		if ( _primed || _releasePending || _redrawPending ) return false;
		_throwStyle = ThrowStyle.Lob;
		_releaseAttacker = Attacker;
		ThrowEffects( clip, released: true );
		_releasePending = true;
		_releaseAt = releaseDelay;
		_redrawAt = redrawDelay;
		SetNextFire( Math.Max( PrimaryDelay, redrawDelay + RedrawDuration ) );
		return true;
	}
}
