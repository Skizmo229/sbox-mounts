namespace Source1.Mcv;

/// <summary>
/// A rifle that fires rifle grenades too. Use + reload switches it (<see cref="CycleMode"/>), and the host decides. The magazine and the
/// grenade have a clip and a reserve each, and the grenade's numbers come from the script of the weapon that is only the grenade.
/// </summary>
public partial class Firearm
{
	/// <summary>Script of the weapon that is only this rifle's grenade, such as weapon_m1903_riflegrenade, or null.</summary>
	[Property] public string GrenadeScriptName { get; set; }
	/// <summary>
	/// The view model's clips for the rifle with its grenade. This mount only sets RifleGrenade. Underbarrel is for addons: a rifle of the
	/// game has its launcher as a weapon of its own (<see cref="LauncherWeapon"/>).
	/// </summary>
	[Property] public WeaponViewModel.ClipSets GrenadeClipSet { get; set; }
	/// <summary>Whether the gun is set to fire its grenade.</summary>
	[Sync( SyncFlags.FromHost )] public bool GrenadeMode { get; private set; }
	/// <summary>Rounds loaded for the mode that the gun isn't in. -1 until the first switch to the grenade, which comes loaded.</summary>
	[Sync( SyncFlags.FromHost )] int InactiveClip { get; set; } = -1;

	bool IsGrenadeUnderbarrel => GrenadeClipSet == WeaponViewModel.ClipSets.Underbarrel;

	WeaponScriptData _grenadeData;
	WeaponScriptData GrenadeData => GrenadeScriptName is null ? null
		: _grenadeData ??= ContentMount?.FindWeaponScript( null, null, null, GrenadeScriptName ) as WeaponScriptData;

	/// <summary>The script that the next shot goes by.</summary>
	WeaponScriptData ActiveScript => GrenadeMode && GrenadeData is { } grenade ? grenade : Script;

	/// <summary>The ammunition of the magazine, in grenade mode too.</summary>
	internal BaseAmmoResource MagazineAmmo => _savedGunSettings is { } gun ? gun.Ammo : PrimaryAmmoType;
	/// <summary>Rounds that the magazine holds, in grenade mode too.</summary>
	internal int MagazineSize => _savedGunSettings is { } gun ? gun.ClipSize : PrimaryClipSize;

	/// <summary>The ammunition of the grenade, or null for a gun without one.</summary>
	internal BaseAmmoResource GrenadeAmmo =>
		GrenadeData?.PrimaryAmmoResource is { } path ? GameResource.Load<BaseAmmoResource>( path ) : null;

	internal override bool UsesAlternateModeClips => GrenadeMode;

	/// <summary>The gun's own values of what the grenade's script replaces.</summary>
	record struct GunSettings(
		BaseAmmoResource Ammo, int ClipSize,
		float ReloadTime, bool IncrementalReloading, bool CanCancelReload, (float, float)? MagazineReloadTimes,
		float PrimaryDelay, bool PrimaryAutomatic, SoundEvent AttackSound, SoundEvent DryFireSound,
		float ShakeAmplitude, float ShakeFrequency, float ShakeDuration )
	{
		internal static GunSettings Read( Firearm gun ) => new(
			gun.PrimaryAmmoType, gun.ClipMaxSize,
			gun.ReloadTime, gun.IncrementalReloading, gun.CanCancelReload, gun.Setup.MagazineReloadTimes,
			gun.PrimaryDelay, gun.PrimaryAutomatic, gun.AttackSound, gun.DryFireSound,
			gun.ShakeAmplitude, gun.ShakeFrequency, gun.ShakeDuration );

		internal readonly void ApplyTo( Firearm gun )
		{
			(gun.PrimaryAmmoType, gun.ClipMaxSize) = (Ammo, ClipSize);
			(gun.ReloadTime, gun.IncrementalReloading, gun.CanCancelReload) = (ReloadTime, IncrementalReloading, CanCancelReload);
			gun.Setup.MagazineReloadTimes = MagazineReloadTimes;
			(gun.PrimaryDelay, gun.PrimaryAutomatic) = (PrimaryDelay, PrimaryAutomatic);
			(gun.AttackSound, gun.DryFireSound) = (AttackSound, DryFireSound);
			(gun.ShakeAmplitude, gun.ShakeFrequency, gun.ShakeDuration) = (ShakeAmplitude, ShakeFrequency, ShakeDuration);
		}
	}

	/// <summary>Null while the gun has its own settings.</summary>
	GunSettings? _savedGunSettings;
	/// <summary>The mode that this machine's player was last told about.</summary>
	bool _shownGrenadeMode;

	public override void PrimaryAttack()
	{
		_hammerFalls = null;
		if ( GrenadeMode ) FireRound( Launcher.RoundTypes.Explosive );
		else base.PrimaryAttack();
	}

	protected override void OnFixedUpdate()
	{
		base.OnFixedUpdate();
		// A dropped gun goes back to its magazine, so that whoever takes it gets the magazine's rounds.
		if ( GrenadeMode && Inventory is null && !IsProxy ) SetGrenadeMode( false );
	}

	protected override bool OnAdding( BaseInventoryComponent inventory )
	{
		if ( TryJoinPair( inventory ) ) return false;
		// The rounds of a second rifle go to the magazine's reserve, also while the holder's own rifle is in grenade mode.
		var setToGrenade = inventory.GetComponentsInChildren<Firearm>( true )
			.Where( gun => gun != this && gun._savedGunSettings is not null ).ToArray();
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

	void ToggleGrenadeMode()
	{
		// Nothing can be fired until the host has answered.
		_busyEnds = 0.2f;
		RequestGrenadeMode( !GrenadeMode );
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	void RequestGrenadeMode( bool on ) => SetGrenadeMode( on );

	/// <summary>Runs on the host, which decides what a magazine holds.</summary>
	void SetGrenadeMode( bool on )
	{
		if ( on == GrenadeMode || GrenadeData is not { } grenade ) return;
		var loaded = Clip1;
		var other = InactiveClip >= 0 ? InactiveClip : grenade.ClipSize;
		GrenadeMode = on;
		UseGrenadeSettings( on );
		InactiveClip = loaded;
		Clip1 = other;
	}

	/// <summary>Runs every frame on every machine: applies the mode that the host has set.</summary>
	void ApplyGrenadeMode()
	{
		// The weapon's setup has to have written the gun's settings before they are put aside.
		if ( GrenadeScriptName is null || Setup.ViewModel is null ) return;
		UseGrenadeSettings( GrenadeMode );
		if ( _shownGrenadeMode == GrenadeMode ) return;
		_shownGrenadeMode = GrenadeMode;
		if ( IsLocalPlayer && IsActive ) ShowGrenadeModeChange();
	}

	/// <summary>Does nothing if the gun has those settings already.</summary>
	void UseGrenadeSettings( bool grenade )
	{
		if ( grenade ) ApplyGrenadeSettings();
		else RestoreGunSettings();
	}

	void ApplyGrenadeSettings()
	{
		if ( _savedGunSettings is not null || GrenadeData is not { } data ) return;
		_savedGunSettings = GunSettings.Read( this );
		PrimaryAmmoType = GrenadeAmmo;
		ClipMaxSize = data.ClipSize;
		IncrementalReloading = CanCancelReload = false;
		Setup.MagazineReloadTimes = null;
		if ( WeaponViewModel.FindClip( this, IsGrenadeUnderbarrel ? "ACT_VM_RELOAD_SECONDARY" : "ACT_VM_GRENADE_RELOAD" ) is { } reload )
			ReloadTime = WeaponClips.Duration( Setup.ViewModel, reload );
		if ( data.CycleTime is { } cycle ) PrimaryDelay = cycle;
		PrimaryAutomatic = false;
		BurstMode = false;
		if ( Sounds.WeaponSound( data, "single_shot" ) is { } shot ) AttackSound = shot;
		if ( Sounds.WeaponSound( data, "empty" ) is { } empty ) DryFireSound = empty;
		data.Shake.ApplyTo( this );
	}

	void RestoreGunSettings()
	{
		if ( _savedGunSettings is not { } gun ) return;
		_savedGunSettings = null;
		gun.ApplyTo( this );
	}

	void ShowGrenadeModeChange()
	{
		string activity;
		if ( IsGrenadeUnderbarrel ) activity = GrenadeMode ? "ACT_VM_IDLETOGL" : "ACT_VM_GLTOIDLE";
		else if ( GrenadeMode ) activity = Clip1 > 0 ? "ACT_VM_GRENADE_DRAW" : "ACT_VM_GRENADE_DRAW_EMPTY";
		// The game has no clip for taking a rifle grenade off, so the rifle is drawn again.
		else activity = "ACT_VM_DRAW";
		var clip = WeaponViewModel.FindClip( this, activity );
		(WeaponModel as WeaponViewModel)?.OnModeSwitched( clip );
		var duration = GetClipDuration( clip );
		_busyEnds = duration > 0 ? duration : MissingClipDuration;
		var grenadeName = IsGrenadeUnderbarrel ? "Grenade launcher" : "Rifle grenade";
		Hint.Show( Scene, GrenadeMode ? grenadeName : "Rifle" );
	}

	/// <summary>On the host: a new gun brings the spare grenades of the weapon that is only the grenade. One of them is loaded.</summary>
	void GiveSpareGrenades( BaseInventoryComponent inventory )
	{
		if ( !Networking.IsHost || WasDropped ) return;
		if ( GrenadeData is not { DefaultClip: { } rounds } grenade || GrenadeAmmo is not { } ammo ) return;
		inventory.GiveAmmo( ammo, rounds - grenade.ClipSize );
	}
}
