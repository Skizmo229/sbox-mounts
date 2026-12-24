namespace Source1.Mcv;

/// <summary>
/// A weapon that is a pair of guns, one in each hand. The two share the weapon's count of rounds and fire in turn, the right one first.
/// </summary>
public partial class Firearm
{
	/// <summary>Whether this weapon is a pair of guns.</summary>
	internal bool IsPair => HoldType == WeaponHolds.DualPistols;
	/// <summary>Whether the left gun fired the last shot.</summary>
	internal bool LeftFired { get; private set; }
	/// <summary>The weapon's rounds at the last shot, to tell whether the count has changed since.</summary>
	int _pairRounds = -1;

	/// <summary>
	/// How many of a pair's rounds are in one of its guns. With an odd count the left gun has one more, because the right one has fired
	/// once more.
	/// </summary>
	internal static int RoundsIn( int rounds, bool left ) => (rounds + (left ? 1 : 0)) / 2;

	/// <summary>
	/// Works out which gun has just fired. As the right one goes first, the left one has fired when an even count of rounds is left. The
	/// count can also stand still, where ammunition never runs out or until the host has sent the new count. Then the guns take turns.
	/// </summary>
	void NextHand()
	{
		LeftFired = Clip1 == _pairRounds ? !LeftFired : Clip1 % 2 == 0;
		_pairRounds = Clip1;
		HumanWeaponPose.Choose( this, Holder?.Renderer, LeftFired );
	}

	/// <summary>The clip to reload a pair with. Only the right gun is reloaded if it's the only one that has fired.</summary>
	string PairReload() => Clip1 switch
	{
		0 => Clip( "ACT_VM_SECONDARY_RELOADEMPTY" ),
		1 => Clip( "ACT_VM_RELOADEMPTY" ),
		_ when ReloadFillTarget - Clip1 == 1 => Clip( "ACT_VM_RELOAD" ),
		_ => null
	} ?? Clip( "ACT_VM_SECONDARY_RELOAD" );

	/// <summary>Has a reload of the pair take as long as its clip.</summary>
	void TimePairReload()
	{
		var duration = Setup.ViewModel is { } model ? WeaponClips.Duration( model, PairReload() ) : 0;
		if ( duration <= 0 ) return;
		// The magazine times that every gun gets from its viewmodel are for a single gun.
		Setup.MagazineReloadTimes = null;
		ReloadTime = duration;
	}

	internal override string WorldMuzzleAttachment => !IsPair ? base.WorldMuzzleAttachment : LeftFired ? "muzzle2" : "muzzle";
	internal override string LeftGunBone => IsPair ? "ValveBiped.weapon_bone_left" : base.LeftGunBone;
}
