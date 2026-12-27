namespace Source1.Mcv;

/// <summary>A pair of guns, one in each hand. They share the weapon's count of rounds and fire in turn, the right one first.</summary>
public partial class Firearm
{
	internal bool IsPair => HoldType == WeaponHolds.DualPistols;
	internal bool LeftGunFired { get; private set; }
	/// <summary>Rounds left after the last shot, to tell whether the count has changed since.</summary>
	int _roundsAtLastShot = -1;
	/// <summary>Rounds in one gun of a pair. The right one fires first, so the left one has the extra round of an odd count.</summary>
	internal static int RoundsInGun( int rounds, bool left ) => (rounds + (left ? 1 : 0)) / 2;

	/// <summary>
	/// Finds out which gun has just fired. The right one goes first, so the left one has when an even count is left. While the count stands
	/// still, with endless ammunition or until the host has sent the new count, the guns take turns.
	/// </summary>
	void UpdateFiringHand()
	{
		LeftGunFired = Clip1 == _roundsAtLastShot ? !LeftGunFired : Clip1 % 2 == 0;
		_roundsAtLastShot = Clip1;
		HumanWeaponPose.SelectAttack( this, Holder?.Renderer, LeftGunFired );
	}

	/// <summary>Only the right gun is reloaded if it's the only one that has fired.</summary>
	string SelectPairReloadClip() => Clip1 switch
	{
		0 => FindClip( "ACT_VM_SECONDARY_RELOADEMPTY" ),
		1 => FindClip( "ACT_VM_RELOADEMPTY" ),
		_ when ReloadFillTarget - Clip1 == 1 => FindClip( "ACT_VM_RELOAD" ),
		_ => null
	} ?? FindClip( "ACT_VM_SECONDARY_RELOAD" );

	void SetPairReloadTime()
	{
		var duration = Setup.ViewModel is { } model ? WeaponClips.Duration( model, SelectPairReloadClip() ) : 0;
		if ( duration <= 0 ) return;
		// The magazine times that every gun gets from its view model are for a single gun.
		Setup.MagazineReloadTimes = null;
		ReloadTime = duration;
	}

	internal override string WorldMuzzleAttachment => !IsPair ? base.WorldMuzzleAttachment : LeftGunFired ? "muzzle2" : "muzzle";
	internal override string LeftGunBone => IsPair ? "ValveBiped.weapon_bone_left" : base.LeftGunBone;
}
