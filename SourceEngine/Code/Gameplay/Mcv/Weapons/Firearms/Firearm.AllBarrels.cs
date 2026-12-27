using System;

namespace Source1.Mcv;

/// <summary>
/// The special attack of a double-barreled gun: everything that is loaded in one go, with one kick. A pair of such guns fires all four
/// barrels. With only one shell loaded, this is an ordinary shot.
/// </summary>
public partial class Firearm
{
	/// <summary>Seconds between the sounds of barrels that are fired at once. Each barrel is heard by itself.</summary>
	const float BarrelSoundInterval = 0.015f;

	/// <summary>Barrels fired by the shot that is being shown, or 0 for an ordinary one.</summary>
	int _barrelsFired;
	/// <summary>Barrels of the last shot that are still to be heard.</summary>
	int _pendingBarrelSounds;
	/// <summary>In game time.</summary>
	float _lastBarrelSound;

	void FireAllBarrels( WeaponScriptData script )
	{
		var barrels = Math.Min( Clip1, script.Barrels );
		if ( barrels < 2 )
		{
			if ( barrels == 1 ) FirePrimary();
			else if ( NextPrimaryFire <= 0 ) DryFire();
			return;
		}
		if ( !CanPrimaryAttack() ) return;
		if ( !FiresUnderwater && BlockSubmergedShot( blockBothTriggers: true ) || !TakePrimaryAmmo( barrels ) ) return;
		var volley = FireVolley( Ballistics.Pellets * barrels );
		SetNextFire( PrimaryDelay );
		BarrelEffects( volley, barrels );
		DoRecoil();
	}

	[Rpc.Broadcast( NetFlags.OwnerOnly )]
	void BarrelEffects( ShotEffect[] volley, int barrels )
	{
		_barrelsFired = barrels;
		foreach ( var pellet in volley ) OnShootEffects( pellet );
		_barrelsFired = 0;
		_pendingBarrelSounds = barrels - 1;
		_lastBarrelSound = Time.Now;
	}

	void PlayPendingBarrelSounds()
	{
		// Each sound plays on the frame nearest to its time, but never on the same frame as the one before.
		if ( _pendingBarrelSounds <= 0 || Time.Now <= _lastBarrelSound ) return;
		if ( _lastBarrelSound + BarrelSoundInterval - Time.Now > Time.Delta * 0.5f ) return;
		_pendingBarrelSounds--;
		_lastBarrelSound = Time.Now;
		Sounds.PlayWeaponSound( this, "single_shot" );
	}
}
