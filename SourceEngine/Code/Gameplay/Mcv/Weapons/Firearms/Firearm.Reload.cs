using System;

namespace Source1.Mcv;

/// <summary>Reloading, and the rounds that stay in the chamber meanwhile.</summary>
public partial class Firearm
{
	/// <summary>
	/// The magazine, plus the rounds that stay in the chamber while it is changed. An empty gun has nothing in its chamber, and gets only
	/// the magazine until the next reload. A pair of guns has two chambers.
	/// </summary>
	protected override int ReloadFillTarget =>
		base.ReloadFillTarget + Math.Clamp( Clip1, 0, GrenadeMode ? 0 : Script?.ChamberedRounds ?? 0 );

	public override bool CanReload() => !IsBusy && base.CanReload();

	// Use + reload changes the mode instead. And while reload is still held from that or from the last reload, a full magazine isn't
	// changed just for the round in the chamber.
	protected override bool WantsReload() =>
		!(Input.Down( "use" ) && CanCycleMode) && !(_reloadHeld && Clip1 >= PrimaryClipSize) && base.WantsReload();

	protected override void OnReloadStarted()
	{
		// A rifle with stripper clips takes a whole clip when it's empty, and single rounds otherwise.
		var hasStripperClips = Setup.ViewModel is { } model && Setup.MagazineReloadTimes is not null
			&& ModelSequences.Of( model ).FindActivity( "ACT_VM_SHOTGUN_RELOAD" ) is not null;
		if ( hasStripperClips ) IncrementalReloading = Clip1 > 0;
		if ( IsPair ) SetPairReloadTime();
		Foley.PlayForOthers( this, "player_reload" );
		base.OnReloadStarted();
	}

	protected override void OnReloadInserted()
	{
		base.OnReloadInserted();
		Foley.PlayForOthers( this, "player_reload_loop" );
	}

	internal override string SelectReloadClip()
	{
		if ( IsPair ) return SelectPairReloadClip();
		if ( !BipodDown ) return null;
		return (Clip1 == 0 ? FindClip( "ACT_VM_RELOADEMPTY_DEPLOYED" ) : null) ?? FindClip( "ACT_VM_RELOAD_DEPLOYED" );
	}

	// The shared code takes away what doesn't fit in the magazine, so the round in the chamber of a dropped gun is put aside meanwhile.
	protected override void OnAdded( BaseInventoryComponent inventory )
	{
		var isLoaded = Networking.IsHost && WasDropped && UsesPrimaryClip;
		var chambered = isLoaded ? Math.Clamp( Clip1 - PrimaryClipSize, 0, Script?.ChamberedRounds ?? 0 ) : 0;
		if ( chambered > 0 ) Clip1 -= chambered;
		base.OnAdded( inventory );
		if ( chambered > 0 ) Clip1 += chambered;
		GiveSpareGrenades( inventory );
		LinkLauncher( inventory );
	}
}
