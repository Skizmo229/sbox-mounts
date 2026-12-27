namespace Source1.Mcv;

/// <summary>
/// The keys that do something with a gun besides shooting. The original game has a key for each. Here they are use + attack1 (bash), use +
/// attack2 (special attack: all barrels, bipod, bayonet or another skin) and use + reload (fire mode and rifle grenade).
/// </summary>
public partial class Firearm
{
	// Whether attack1, attack2 or reload is still held after it was pressed together with use. Until it is let go, it doesn't also shoot,
	// aim or reload.
	bool _bashHeld, _specialHeld, _reloadHeld;
	/// <summary>Whether use was pressed with nothing usable in view, and no other key since.</summary>
	bool _usePressedAlone;
	/// <summary>Whether use was let go that way.</summary>
	bool _zoomTapped;
	static readonly HashSet<string> _explainedKeys = [];

	void HandleUseKeys( WeaponScriptData script )
	{
		_bashHeld &= Input.Down( "attack1" );
		_specialHeld &= Input.Down( "attack2" );
		_reloadHeld = Input.Down( "reload" ) && (_reloadHeld || IsReloading);
		if ( Input.Pressed( "use" ) ) _usePressedAlone = !Owner.Hovered.IsValid();
		if ( Input.Released( "use" ) ) _zoomTapped = _usePressedAlone;
		if ( !Input.Down( "use" ) || IsDeploying ) return;

		if ( Input.Pressed( "attack1" ) && FindClip( "ACT_VM_BASH" ) is { } bash )
		{
			_bashHeld = true;
			_usePressedAlone = false;
			if ( _nextBash <= 0 && !(IsBusy && !IsReloading) ) Bash( bash );
		}
		else if ( Input.Pressed( "attack2" ) && HasSpecialAction( script ) )
		{
			_specialHeld = true;
			_usePressedAlone = false;
			if ( IsBusy || IsReloading ) return;
			if ( script.Barrels > 1 ) FireAllBarrels( script );
			else if ( GrenadeMode ) Hint.Show( Scene, "Take the rifle grenade off first" );
			else if ( script.HasSpecialAttack ) ToggleAttachment( script );
			else NextSkin( script );
		}
		else if ( Input.Pressed( "reload" ) && CanCycleMode )
		{
			_usePressedAlone = false;
			_reloadHeld = true;
			if ( !IsBusy && !IsReloading && NextPrimaryFire <= 0 ) CycleMode();
		}
	}

	/// <summary>Whether use + attack2 does something with this gun.</summary>
	bool HasSpecialAction( WeaponScriptData script ) => script.HasSpecialAttack || HasSkins;

	/// <summary>Whether use was tapped by itself since the last call. That changes the zoom of a scope.</summary>
	internal bool ConsumeZoomTap()
	{
		var tapped = _zoomTapped;
		_zoomTapped = false;
		return tapped;
	}

	/// <summary>What use + reload changes on a weapon without fire modes, in the words of the key hint, or null.</summary>
	protected virtual string CustomModeHint => null;

	/// <summary>Shows the keys that this gun adds, once for each set of keys.</summary>
	void ShowKeyHint( WeaponScriptData script )
	{
		var actions = new List<string>();
		if ( ReloadKeyHint( script ) is { } reloadHint ) actions.Add( $"{WeaponKeys.KeyName( "reload" )} {reloadHint}" );
		if ( CustomModeHint is { } choice ) actions.Add( $"{WeaponKeys.KeyName( "reload" )} {choice}" );
		if ( FindClip( "ACT_VM_BASH" ) is not null ) actions.Add( $"{WeaponKeys.KeyName( "attack1" )} bash" );
		if ( SpecialKeyHint( script ) is { } specialHint ) actions.Add( $"{WeaponKeys.KeyName( "attack2" )} {specialHint}" );
		if ( actions.Count > 0 && _explainedKeys.Add( string.Join( ",", actions ) ) )
			WeaponCardSystem.ShowKeyHint( this, $"Hold {WeaponKeys.KeyName( "use" )} and press: {string.Join( ", ", actions )}" );
	}

	string ReloadKeyHint( WeaponScriptData script )
	{
		var hasModes = script.Modes.Count > 1;
		if ( GrenadeScriptName is null ) return hasModes ? "fire mode" : null;
		return hasModes ? "fire mode and rifle grenade" : "rifle grenade";
	}

	string SpecialKeyHint( WeaponScriptData script )
	{
		if ( script.HasBipod ) return "bipod";
		if ( script.HasBayonet ) return "bayonet";
		if ( script.Barrels > 1 ) return script.Barrels > 2 ? "all barrels" : "both barrels";
		return HasSkins ? "skin" : null;
	}

	/// <summary>
	/// What this gun does besides shooting and aiming, with the keys for it. <see cref="HandleUseKeys"/> handles most of them.
	/// </summary>
	internal IEnumerable<WeaponKey> GetKeys()
	{
		if ( WeaponCardSystem.FindScript( this ) is not { } script ) yield break;
		var hasModes = script.Modes.Count > 1;
		if ( GrenadeScriptName is not null )
		{
			var description = hasModes ? "Change the fire mode, or put on the rifle grenade" : "Put on the rifle grenade, or take it off";
			yield return new( description, ["use", "reload"] );
		}
		else if ( hasModes ) yield return new( "Change the fire mode", ["use", "reload"] );

		if ( script.Barrels > 1 ) yield return new( $"Fire {(script.Barrels > 2 ? "all" : "both")} barrels at once", ["use", "attack2"] );
		else if ( script.HasBipod ) yield return new( "Set up the bipod, on a ledge or crouched on the ground", ["use", "attack2"] );
		else if ( script.HasBayonet ) yield return new( "Put on the bayonet, or take it off", ["use", "attack2"] );
		else if ( script.SkinNames is { Length: > 1 } ) yield return new( "Change its skin", ["use", "attack2"] );

		if ( FindClip( "ACT_VM_BASH" ) is not null )
			yield return new( BayonetFixed ? "Stab with the bayonet" : "Hit with the gun", ["use", "attack1"] );
		if ( script.ScopeFovs.Count > 1 ) yield return new( "Change the zoom of the scope, while you aim", ["use"] );
		if ( LinkedLauncherSlot is { } slot ) yield return new( "Take up the grenade launcher under it", [$"Slot{slot + 1}"] );

		if ( !IsPair || GunPairs.FindSinglePrefab( PrefabPath ) is null ) yield break;
		yield return new( "Drop one of the two", [PairDropSystem.DropAction], "Tap" );
		yield return new( "Drop both", [PairDropSystem.DropAction], "Hold" );
	}
}
