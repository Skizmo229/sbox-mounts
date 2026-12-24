namespace Source1.Mcv;

/// <summary>The list of keys that a gun has in the window under its card.</summary>
public partial class Firearm
{
	/// <summary>
	/// What this gun does besides shooting and aiming, with the keys for it. The keys themselves are handled in <see cref="Handle"/>.
	/// </summary>
	internal IEnumerable<WeaponKey> Keys()
	{
		if ( WeaponCards.Script( this ) is not { } script ) yield break;
		var hasModes = script.Modes.Count > 1;
		if ( GrenadeScript is not null )
		{
			var does = hasModes ? "Change the fire mode, or put on the rifle grenade" : "Put on the rifle grenade, or take it off";
			yield return new( does, ["use", "reload"] );
		}
		else if ( hasModes ) yield return new( "Change the fire mode", ["use", "reload"] );

		if ( script.Barrels > 1 ) yield return new( $"Fire {(script.Barrels > 2 ? "all" : "both")} barrels at once", ["use", "attack2"] );
		else if ( script.HasBipod ) yield return new( "Set up the bipod, on a ledge or crouched on the ground", ["use", "attack2"] );
		else if ( script.HasBayonet ) yield return new( "Put on the bayonet, or take it off", ["use", "attack2"] );
		else if ( script.SkinNames is { Length: > 1 } ) yield return new( "Change its skin", ["use", "attack2"] );

		if ( Clip( "ACT_VM_BASH" ) is not null )
			yield return new( BayonetFixed ? "Stab with the bayonet" : "Hit with the gun", ["use", "attack1"] );
		if ( script.ScopeLevels.Count > 1 ) yield return new( "Change the zoom of the scope, while you aim", ["use"] );
		if ( LinkedLauncherSlot is { } slot ) yield return new( "Take up the grenade launcher under it", [$"Slot{slot + 1}"] );

		if ( !IsPair || SingleOf( PrefabPath ) is null ) yield break;
		yield return new( "Drop one of the two", [PairDrops.Action], "Tap" );
		yield return new( "Drop both", [PairDrops.Action], "Hold" );
	}

	/// <summary>The slot of the weapon bar that has the launcher under this rifle's barrel. Null if there is none.</summary>
	int? LinkedLauncherSlot
	{
		get
		{
			if ( LauncherWeapon is null ) return null;
			var launcher = Inventory?.Items.FirstOrDefault( item => item.GetComponent<LinkedLauncher>( true )?.Rifle == this );
			return launcher is { Slot: >= 0 } ? launcher.Slot : null;
		}
	}
}
