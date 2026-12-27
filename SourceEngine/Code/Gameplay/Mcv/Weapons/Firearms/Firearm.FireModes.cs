namespace Source1.Mcv;

/// <summary>
/// The fire modes of a gun, which use + reload cycles through. A rifle grenade goes on after the last one, because use + attack2 is the
/// bayonet on rifles that take one.
/// </summary>
public partial class Firearm
{
	const int BurstRounds = 3;
	/// <summary>Seconds after the last round of a burst.</summary>
	const float BurstPause = 0.25f;

	/// <summary>Index into the script's fire modes. Can be larger than their number.</summary>
	[Sync] public int ModeIndex { get; set; }
	internal FireModes FireMode => Script is { Modes: { Count: > 0 } modes } ? modes[ModeIndex % modes.Count] : FireModes.Semi;

	/// <summary>Whether use + reload does something with this weapon.</summary>
	protected virtual bool CanCycleMode => Script is { Modes.Count: > 1 } || GrenadeScriptName is not null;

	/// <summary>Goes to the next fire mode, after the last one to the rifle grenade, and from there back to the first.</summary>
	protected virtual void CycleMode()
	{
		var script = Script;
		if ( GrenadeMode )
		{
			ModeIndex = 0;
			ToggleGrenadeMode();
		}
		else if ( GrenadeScriptName is not null && (script.Modes.Count < 2 || ModeIndex % script.Modes.Count == script.Modes.Count - 1)
			// The rifle grenade goes on the muzzle, where the bayonet is.
			&& !BayonetFixed )
			ToggleGrenadeMode();
		else if ( script.Modes.Count > 1 ) NextFireMode( script );
		else Hint.Show( Scene, "Take the bayonet off first" );
	}

	void NextFireMode( WeaponScriptData script )
	{
		ModeIndex = (ModeIndex + 1) % script.Modes.Count;
		ApplyFireMode( script );
		PlayAction( FireMode switch
		{
			FireModes.DoubleAction => FindClip( "ACT_VM_FIREMODE1" ),
			FireModes.SingleAction => FindClip( "ACT_VM_FIREMODE2" ),
			_ => BipodDown && FindClip( "ACT_VM_FIREMODE_DEPLOY" ) is { } rested ? rested : FindClip( "ACT_VM_FIREMODE" )
		} );
		Hint.Show( Scene, FireMode switch
		{
			FireModes.Auto => "Automatic",
			FireModes.Semi => "Semi-automatic",
			FireModes.Burst => "Burst",
			FireModes.Slow => "Automatic, slow",
			FireModes.Fast => "Automatic, fast",
			FireModes.SingleAction => "Single action",
			FireModes.DoubleAction => "Double action",
			_ => "Fanning"
		} );
	}

	/// <summary>Runs every frame, because the weapon's setup writes the script's own values back.</summary>
	void ApplyFireMode( WeaponScriptData script )
	{
		if ( script.Modes.Count == 0 || GrenadeMode ) return;
		if ( script.CycleTime is { } cycle ) PrimaryDelay = ScriptCycleTime( cycle );
		PrimaryAutomatic = FireMode is FireModes.Auto or FireModes.Slow or FireModes.Fast or FireModes.Fanning;
		BurstMode = FireMode == FireModes.Burst;
		if ( !BurstMode || Burst is not null ) return;
		var interval = script.ModeIntervals.GetValueOrDefault( FireModes.Burst ) is > 0 and var delay ? delay : PrimaryDelay;
		Burst = new( BurstRounds, interval, interval * BurstRounds + BurstPause );
	}

	// The interval between the rounds of a burst is part of the burst itself.
	internal override float ScriptCycleTime( float cycle ) =>
		Script?.ModeIntervals.GetValueOrDefault( FireMode ) is > 0 and var delay && FireMode != FireModes.Burst ? delay : cycle;
}
