namespace Source1.Mcv;

/// <summary>A gun in each hand. They share the weapon's rounds and fire in turn, the right one first.</summary>
public partial class Firearm
{
	internal bool IsPair => HoldType == WeaponHolds.DualPistols;
	/// <summary>Whether the last shot was the left gun's.</summary>
	internal bool LeftFired { get; private set; }
	int _pairRounds = -1;

	/// <summary>How many of the rounds are in one of the guns. The left one has the odd round, because the right one has fired once more.</summary>
	internal static int RoundsIn( int rounds, bool left ) => (rounds + (left ? 1 : 0)) / 2;

	/// <summary>The rounds that are left say whose shot it was. Their count can stand still: where ammunition never runs out, or until it has come from the host.</summary>
	void NextHand()
	{
		LeftFired = Clip1 == _pairRounds ? !LeftFired : Clip1 % 2 == 0;
		_pairRounds = Clip1;
		HumanWeaponPose.Choose( this, Holder?.Renderer, LeftFired );
	}

	/// <summary>The right gun alone is reloaded if it's the only one that has fired.</summary>
	string PairReload() => Clip1 switch
	{
		0 => Clip( "ACT_VM_SECONDARY_RELOADEMPTY" ),
		1 => Clip( "ACT_VM_RELOADEMPTY" ),
		_ when ReloadFillTarget - Clip1 == 1 => Clip( "ACT_VM_RELOAD" ),
		_ => null
	} ?? Clip( "ACT_VM_SECONDARY_RELOAD" );

	void TimePairReload()
	{
		var duration = Setup.ViewModel is { } model ? WeaponClips.Duration( model, PairReload() ) : 0;
		if ( duration <= 0 ) return;
		// The shared times are for one gun.
		Setup.MagazineReloadTimes = null;
		ReloadTime = duration;
	}

	internal override string WorldMuzzleAttachment => !IsPair ? base.WorldMuzzleAttachment : LeftFired ? "muzzle2" : "muzzle";
	internal override string LeftGunBone => IsPair ? "ValveBiped.weapon_bone_left" : base.LeftGunBone;
}
