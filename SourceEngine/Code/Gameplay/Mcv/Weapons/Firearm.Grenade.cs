namespace Source1.Mcv;

/// <summary>
/// A rifle that also fires grenades, from a launcher under its barrel or as rifle grenades, and that the player switches between the two.
/// The magazine and the grenade each have a clip and a reserve of their own. The grenade's numbers come from the script of the weapon that
/// is only the grenade.
/// </summary>
public partial class Firearm
{
	/// <summary>
	/// The class of the weapon that is only this rifle's grenade, such as weapon_m1903_riflegrenade. Null for a gun without one.
	/// </summary>
	[Property] public string GrenadeScript { get; set; }
	/// <summary>The set of the viewmodel's clips that shows the rifle with its grenade.</summary>
	[Property] public WeaponViewModel.ClipSets GrenadeClips { get; set; }
	/// <summary>Whether the gun is set to fire its grenade.</summary>
	[Sync( SyncFlags.FromHost )] public bool GrenadeMode { get; private set; }
	/// <summary>
	/// The rounds loaded for the use the gun isn't set to. It is -1 until the player first switches to the grenade, which comes loaded.
	/// </summary>
	[Sync( SyncFlags.FromHost )] int SpareClip { get; set; } = -1;

	ScriptWeapon _grenade;
	/// <summary>The script of the weapon that is only the grenade, or null for a gun without one.</summary>
	ScriptWeapon Grenade => GrenadeScript is null ? null
		: _grenade ??= ContentMount?.FindWeaponScript( null, null, null, GrenadeScript ) as ScriptWeapon;
	/// <summary>The script whose numbers the next shot goes by: the grenade's while the gun is set to it, or else the gun's own.</summary>
	ScriptWeapon Firing => GrenadeMode && Grenade is { } grenade ? grenade : Script;

	internal override bool UsesSwitchedClips => GrenadeMode;

	/// <summary>The ammunition for the gun's magazine, even while the gun is set to its grenade.</summary>
	internal BaseAmmoResource GunAmmo => _gunSettings is { } gun ? gun.Ammo : PrimaryAmmoType;
	/// <summary>How many rounds the gun's magazine holds, even while the gun is set to its grenade.</summary>
	internal int MagazineSize => _gunSettings is { } gun ? gun.ClipSize : PrimaryClipSize;
	/// <summary>The ammunition for the gun's grenade, or null for a gun without one.</summary>
	internal BaseAmmoResource GrenadeAmmo =>
		Grenade?.PrimaryAmmoResource is { } path ? GameResource.Load<BaseAmmoResource>( path ) : null;

	/// <summary>The gun's own settings, kept here while the grenade's are in their place.</summary>
	record struct GunSettings(
		BaseAmmoResource Ammo, int ClipSize,
		float ReloadTime, bool Incremental, bool CanCancel, (float, float)? MagazineTimes,
		float Delay, bool Automatic, SoundEvent Shot, SoundEvent Empty,
		float ShakeAmplitude, float ShakeFrequency, float ShakeDuration );
	/// <summary>The settings to put back, or null while the gun has its own.</summary>
	GunSettings? _gunSettings;

	public override void PrimaryAttack()
	{
		if ( GrenadeMode ) FireRound( Launcher.RoundTypes.Explosive );
		else base.PrimaryAttack();
	}

	/// <summary>Asks the host to switch the gun to its grenade or back.</summary>
	void SwitchGrenade()
	{
		// Nothing can be fired between asking the host and hearing back.
		_occupied = 0.2f;
		RequestGrenade( !GrenadeMode );
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	void RequestGrenade( bool on ) => SetGrenade( on );

	/// <summary>On the host, which decides what a magazine holds: switches the gun to its grenade or back.</summary>
	void SetGrenade( bool on )
	{
		if ( on == GrenadeMode || Grenade is not { } grenade ) return;
		var loaded = Clip1;
		var other = SpareClip >= 0 ? SpareClip : grenade.ClipSize;
		GrenadeMode = on;
		UseGrenadeSettings( on );
		SpareClip = loaded;
		Clip1 = other;
	}

	// The setting that the player at this machine has last been shown.
	bool _shownGrenade;

	/// <summary>Runs each frame, on every machine: gives the gun the settings for what the host says it's set to.</summary>
	void ApplyGrenadeMode()
	{
		// The weapon's own setup writes the gun's settings. It has to have run before those are put aside.
		if ( GrenadeScript is null || Setup.ViewModel is null ) return;
		UseGrenadeSettings( GrenadeMode );
		if ( _shownGrenade == GrenadeMode ) return;
		_shownGrenade = GrenadeMode;
		if ( LocalPlayer && IsActive ) ShowSwitch();
	}

	/// <summary>Gives the gun the grenade's settings, or its own ones back. Does nothing if it has them already.</summary>
	void UseGrenadeSettings( bool grenade )
	{
		if ( grenade ) PutGrenadeSettings();
		else RestoreGunSettings();
	}

	void RestoreGunSettings()
	{
		if ( _gunSettings is not { } gun ) return;
		_gunSettings = null;
		(PrimaryAmmoType, ClipMaxSize) = (gun.Ammo, gun.ClipSize);
		(ReloadTime, IncrementalReloading, CanCancelReload) = (gun.ReloadTime, gun.Incremental, gun.CanCancel);
		Setup.MagazineReloadTimes = gun.MagazineTimes;
		(PrimaryDelay, PrimaryAutomatic, AttackSound, DryFireSound) = (gun.Delay, gun.Automatic, gun.Shot, gun.Empty);
		(ShakeAmplitude, ShakeFrequency, ShakeDuration) = (gun.ShakeAmplitude, gun.ShakeFrequency, gun.ShakeDuration);
	}

	/// <summary>Puts the gun's own settings aside and gives it those of the grenade's script.</summary>
	void PutGrenadeSettings()
	{
		if ( _gunSettings is not null || Grenade is not { } data ) return;
		_gunSettings = new( PrimaryAmmoType, ClipMaxSize, ReloadTime, IncrementalReloading, CanCancelReload, Setup.MagazineReloadTimes,
			PrimaryDelay, PrimaryAutomatic, AttackSound, DryFireSound, ShakeAmplitude, ShakeFrequency, ShakeDuration );
		PrimaryAmmoType = GrenadeAmmo;
		ClipMaxSize = data.ClipSize;
		IncrementalReloading = CanCancelReload = false;
		Setup.MagazineReloadTimes = null;
		var isUnderbarrel = GrenadeClips == WeaponViewModel.ClipSets.Underbarrel;
		if ( WeaponViewModel.Clip( this, isUnderbarrel ? "ACT_VM_RELOAD_SECONDARY" : "ACT_VM_GRENADE_RELOAD" ) is { } reload )
			ReloadTime = WeaponClips.Duration( Setup.ViewModel, reload );
		if ( data.CycleTime is { } cycle ) PrimaryDelay = cycle;
		PrimaryAutomatic = false;
		BurstMode = false;
		if ( Sounds.WeaponSound( data, "single_shot" ) is { } shot ) AttackSound = shot;
		if ( Sounds.WeaponSound( data, "empty" ) is { } empty ) DryFireSound = empty;
		if ( data.Shake.Scale > 0 ) (ShakeAmplitude, ShakeFrequency, ShakeDuration) = data.Shake;
	}

	/// <summary>Shows the player who has the gun that it switched: plays the clip for it and names what the gun fires.</summary>
	void ShowSwitch()
	{
		var isUnderbarrel = GrenadeClips == WeaponViewModel.ClipSets.Underbarrel;
		string activity;
		if ( isUnderbarrel ) activity = GrenadeMode ? "ACT_VM_IDLETOGL" : "ACT_VM_GLTOIDLE";
		else if ( GrenadeMode ) activity = Clip1 > 0 ? "ACT_VM_GRENADE_DRAW" : "ACT_VM_GRENADE_DRAW_EMPTY";
		// The game has no clip for taking a rifle grenade off, so the player draws the rifle again.
		else activity = "ACT_VM_DRAW";
		var clip = WeaponViewModel.Clip( this, activity );
		(WeaponModel as WeaponViewModel)?.OnSwitched( clip );
		var duration = clip is null ? 0 : WeaponClips.Duration( Setup.ViewModel, clip );
		_occupied = duration > 0 ? duration : 0.5f;
		var grenadeName = isUnderbarrel ? "Grenade launcher" : "Rifle grenade";
		Hint.Show( Scene, GrenadeMode ? grenadeName : "Rifle" );
	}

	protected override void OnFixedUpdate()
	{
		base.OnFixedUpdate();
		// A gun that was dropped goes back to its magazine, so that whoever takes it gets the magazine's rounds.
		if ( GrenadeMode && Inventory is null && !IsProxy ) SetGrenade( false );
	}

	protected override bool OnAdding( BaseInventoryComponent inventory )
	{
		if ( JoinPair( inventory ) ) return false;
		// The rounds of a second rifle go to the reserve for the magazine, even while the rifle the holder has is set to its grenade.
		var setToGrenade = inventory.GetComponentsInChildren<Firearm>( true )
			.Where( gun => gun != this && gun._gunSettings is not null ).ToArray();
		foreach ( var gun in setToGrenade ) gun.UseGrenadeSettings( false );
		try
		{
			return base.OnAdding( inventory );
		}
		finally
		{
			foreach ( var gun in setToGrenade ) gun.UseGrenadeSettings( true );
		}
	}

	/// <summary>
	/// On the host: gives the holder of a new gun the spare grenades that the weapon that is only the grenade comes with. One is loaded.
	/// </summary>
	void GiveGrenades( BaseInventoryComponent inventory )
	{
		if ( !Networking.IsHost || WasDropped || Grenade is not { DefaultClip: { } rounds } grenade || GrenadeAmmo is not { } ammo ) return;
		inventory.GiveAmmo( ammo, rounds - grenade.ClipSize );
	}
}
