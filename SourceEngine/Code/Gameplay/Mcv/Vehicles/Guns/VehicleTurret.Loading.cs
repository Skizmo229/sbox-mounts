using System;

namespace Source1.Mcv;

/// <summary>
/// Loads the first gun over its loading tray. After a shot the gun comes down level, the tray swings in behind the breech with the next
/// shell, and swings out again. Then the gun goes back to where it was aimed. Left out if the reload time is set too short for it.
/// </summary>
public sealed partial class VehicleTurret
{
	/// <summary>Seconds that the tray takes to swing in or out.</summary>
	const float TraySwingTime = 1.5f;
	/// <summary>Seconds that the tray stays behind the breech.</summary>
	const float RammingTime = 3;
	/// <summary>How near to level the gun has to be for loading, in degrees.</summary>
	const float LevelTolerance = 0.3f;
	const string TraySound = "DoorHandles.Metal_Old_Open";

	/// <summary>Whether the tray is behind the breech, or on its way there.</summary>
	[Sync( SyncFlags.FromHost )] bool IsTrayIn { get; set; }

	enum LoadingStage { None, Leveling, Ramming, Clearing }
	LoadingStage _loadingStage;
	TimeSince _sinceLoadingStage;
	/// <summary>Whether the shell that is on its way in has been started over the tray, or skipped for lack of time.</summary>
	bool _isTrayLoadHandled;
	/// <summary>The pitch that the gun returns to after loading if nobody aims it.</summary>
	float? _pitchBeforeLoading;

	/// <summary>Moves the loading along by one tick. Returns whether the gun has to be level.</summary>
	bool UpdateTrayLoading( VehicleGun gun )
	{
		void EnterStage( LoadingStage stage )
		{
			(_loadingStage, _sinceLoadingStage) = (stage, 0);
			IsTrayIn = stage == LoadingStage.Ramming;
			if ( stage is LoadingStage.Ramming or LoadingStage.Clearing ) PlayTraySound();
		}

		if ( gun.IsReady ) _isTrayLoadHandled = false;
		switch ( _loadingStage )
		{
			case LoadingStage.None:
				if ( _isTrayLoadHandled || !gun.IsReloading ) return false;
				_isTrayLoadHandled = true;
				var requiredTime = RecoilReturnTime + 2 * MathF.Abs( Pitch ) / ElevationSpeed + 2 * TraySwingTime + RammingTime;
				if ( gun.ReloadTimeLeft < requiredTime ) return false;
				_pitchBeforeLoading = Pitch;
				EnterStage( LoadingStage.Leveling );
				return false;
			case LoadingStage.Leveling:
				// The gun stays up until the barrel has slid forward again.
				if ( _sinceLoadingStage < RecoilReturnTime ) return false;
				if ( MathF.Abs( Pitch ) < LevelTolerance ) EnterStage( LoadingStage.Ramming );
				return true;
			case LoadingStage.Ramming:
				if ( _sinceLoadingStage > TraySwingTime + RammingTime ) EnterStage( LoadingStage.Clearing );
				return true;
			default:
				if ( _sinceLoadingStage < TraySwingTime ) return true;
				EnterStage( LoadingStage.None );
				return false;
		}
	}

	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Unreliable )]
	void PlayTraySound()
	{
		if ( Application.IsDedicatedServer || !TrayBone.IsValid() || Guns.Count == 0 ) return;
		if ( Sounds.Sound( TraySound, Guns[0].MountName ) is { } sound ) TrayBone.PlaySound( sound );
	}
}
