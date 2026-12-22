namespace Source1.Mcv;

/// <summary>
/// A rifle with a launcher under its barrel, or one that takes a rifle grenade, set to one or the other. Each has a magazine
/// and a reserve of its own, and the grenade's numbers come from the script of the weapon that's only the grenade.
/// </summary>
public partial class Firearm
{
	/// <summary>The class of that weapon. Null for a gun without one.</summary>
	[Property] public string GrenadeScript { get; set; }
	/// <summary>Which of the viewmodel's sets of clips it's shown with.</summary>
	[Property] public WeaponViewModel.ClipSets GrenadeClips { get; set; }
	[Sync( SyncFlags.FromHost )] public bool GrenadeMode { get; private set; }
	/// <summary>What the other way has loaded. Less than nothing until it's first taken up, when the grenade is loaded.</summary>
	[Sync( SyncFlags.FromHost )] int SpareClip { get; set; } = -1;

	ScriptWeapon _grenade;
	ScriptWeapon Grenade => GrenadeScript is null ? null : _grenade ??= ContentMount?.FindWeaponScript( null, null, null, GrenadeScript ) as ScriptWeapon;
	/// <summary>Whose numbers a shot goes by.</summary>
	ScriptWeapon Firing => GrenadeMode && Grenade is { } grenade ? grenade : Script;

	internal override bool UsesSwitchedClips => GrenadeMode;

	/// <summary>What the gun carries for its magazine and for its grenade, whichever it's set to.</summary>
	internal BaseAmmoResource GunAmmo => _gunSettings is { } gun ? gun.Ammo : PrimaryAmmoType;
	internal int MagazineSize => _gunSettings is { } gun ? gun.ClipSize : PrimaryClipSize;
	internal BaseAmmoResource GrenadeAmmo => Grenade?.PrimaryAmmoResource is { } path ? GameResource.Load<BaseAmmoResource>( path ) : null;

	/// <summary>What the gun is like, while the grenade's settings are in its place.</summary>
	record struct GunSettings( BaseAmmoResource Ammo, int ClipSize, float ReloadTime, bool Incremental, bool CanCancel, (float, float)? MagazineTimes,
		float Delay, bool Automatic, SoundEvent Shot, SoundEvent Empty, float ShakeAmplitude, float ShakeFrequency, float ShakeDuration );
	GunSettings? _gunSettings;

	public override void PrimaryAttack()
	{
		if ( GrenadeMode ) FireRound( Launcher.RoundTypes.Explosive );
		else base.PrimaryAttack();
	}

	void SwitchGrenade()
	{
		// Nothing is fired between asking and hearing back.
		_occupied = 0.2f;
		RequestGrenade( !GrenadeMode );
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	void RequestGrenade( bool on ) => SetGrenade( on );

	/// <summary>On the host, which has the say over what a magazine holds.</summary>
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

	// Whether this machine's player has been shown the way it's set.
	bool _shownGrenade;

	/// <summary>Each frame: every machine sets the gun up the way the host says it is.</summary>
	void ApplyGrenadeMode()
	{
		// The weapon's own setup writes the gun's settings, so it has to have run before they're put aside.
		if ( GrenadeScript is null || Setup.ViewModel is null ) return;
		UseGrenadeSettings( GrenadeMode );
		if ( _shownGrenade == GrenadeMode ) return;
		_shownGrenade = GrenadeMode;
		if ( LocalPlayer && IsActive ) ShowSwitch();
	}

	void UseGrenadeSettings( bool grenade )
	{
		if ( !grenade )
		{
			if ( _gunSettings is not { } gun ) return;
			_gunSettings = null;
			(PrimaryAmmoType, ClipMaxSize, ReloadTime, IncrementalReloading, CanCancelReload, Setup.MagazineReloadTimes) = (gun.Ammo, gun.ClipSize, gun.ReloadTime, gun.Incremental, gun.CanCancel, gun.MagazineTimes);
			(PrimaryDelay, PrimaryAutomatic, AttackSound, DryFireSound) = (gun.Delay, gun.Automatic, gun.Shot, gun.Empty);
			(ShakeAmplitude, ShakeFrequency, ShakeDuration) = (gun.ShakeAmplitude, gun.ShakeFrequency, gun.ShakeDuration);
			return;
		}
		if ( _gunSettings is not null || Grenade is not { } data ) return;
		_gunSettings = new( PrimaryAmmoType, ClipMaxSize, ReloadTime, IncrementalReloading, CanCancelReload, Setup.MagazineReloadTimes,
			PrimaryDelay, PrimaryAutomatic, AttackSound, DryFireSound, ShakeAmplitude, ShakeFrequency, ShakeDuration );
		PrimaryAmmoType = GrenadeAmmo;
		ClipMaxSize = data.ClipSize;
		IncrementalReloading = CanCancelReload = false;
		Setup.MagazineReloadTimes = null;
		if ( ViewClip( GrenadeClips == WeaponViewModel.ClipSets.Underbarrel ? "ACT_VM_RELOAD_SECONDARY" : "ACT_VM_GRENADE_RELOAD" ) is { } reload )
			ReloadTime = WeaponClips.Duration( Setup.ViewModel, reload );
		if ( data.CycleTime is { } cycle ) PrimaryDelay = cycle;
		PrimaryAutomatic = false;
		BurstMode = false;
		if ( Sounds.WeaponSound( data, "single_shot" ) is { } shot ) AttackSound = shot;
		if ( Sounds.WeaponSound( data, "empty" ) is { } empty ) DryFireSound = empty;
		if ( data.Shake.Scale > 0 ) (ShakeAmplitude, ShakeFrequency, ShakeDuration) = data.Shake;
	}

	/// <summary>A clip of the viewmodel's by its activity alone, with nothing added for how the gun is set.</summary>
	string ViewClip( string activity ) => Setup.ViewModel is { } model ? WeaponViewModel.Clip( ModelSequences.Of( model ), activity ) : null;

	void ShowSwitch()
	{
		var under = GrenadeClips == WeaponViewModel.ClipSets.Underbarrel;
		// The game has no clip for taking a rifle grenade off, so the rifle is drawn again.
		var clip = ViewClip( GrenadeMode
			? under ? "ACT_VM_IDLETOGL" : Clip1 > 0 ? "ACT_VM_GRENADE_DRAW" : "ACT_VM_GRENADE_DRAW_EMPTY"
			: under ? "ACT_VM_GLTOIDLE" : "ACT_VM_DRAW" );
		(WeaponModel as WeaponViewModel)?.OnSwitched( clip );
		var duration = clip is null ? 0 : WeaponClips.Duration( Setup.ViewModel, clip );
		_occupied = duration > 0 ? duration : 0.5f;
		Hint.Show( Scene, GrenadeMode ? under ? "Grenade launcher" : "Rifle grenade" : "Rifle" );
	}

	protected override void OnFixedUpdate()
	{
		base.OnFixedUpdate();
		// Dropped, it's a rifle again: whoever takes it gets the magazine's rounds.
		if ( GrenadeMode && Inventory is null && !IsProxy ) SetGrenade( false );
	}

	protected override bool OnAdding( BaseInventoryComponent inventory )
	{
		if ( JoinPair( inventory ) ) return false;
		// A second rifle's rounds go to the magazine's reserve, whatever the one carried is set to.
		var set = inventory.GetComponentsInChildren<Firearm>( true ).Where( gun => gun != this && gun._gunSettings is not null ).ToArray();
		foreach ( var gun in set ) gun.UseGrenadeSettings( false );
		try { return base.OnAdding( inventory ); }
		finally
		{
			foreach ( var gun in set ) gun.UseGrenadeSettings( true );
		}
	}

	/// <summary>A new one comes with the rounds its grenade's own weapon does.</summary>
	void GiveGrenades( BaseInventoryComponent inventory )
	{
		if ( !Networking.IsHost || WasDropped || Grenade is not { DefaultClip: { } rounds } grenade || GrenadeAmmo is not { } ammo ) return;
		inventory.GiveAmmo( ammo, rounds - grenade.ClipSize );
	}
}
