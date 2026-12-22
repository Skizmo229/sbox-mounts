namespace Source1.Mcv;

/// <summary>What the window under a gun's card says about its keys.</summary>
public partial class Firearm
{
	/// <summary>What it does besides shooting and aiming, and the keys for it. See <see cref="Handle"/>.</summary>
	internal IEnumerable<WeaponKey> Keys()
	{
		if ( WeaponCards.Script( this ) is not { } script ) yield break;
		var modes = script.Modes.Count > 1;
		if ( modes || GrenadeScript is not null )
			yield return new( GrenadeScript is null ? "Change the fire mode" : modes ? "Change the fire mode, or put on the rifle grenade" : "Put on the rifle grenade, or take it off", ["use", "reload"] );

		if ( script.Barrels > 1 ) yield return new( $"Fire {(script.Barrels > 2 ? "all" : "both")} barrels at once", ["use", "attack2"] );
		else if ( script.HasBipod ) yield return new( "Set up the bipod, on a ledge or crouched on the ground", ["use", "attack2"] );
		else if ( script.HasBayonet ) yield return new( "Put on the bayonet, or take it off", ["use", "attack2"] );
		else if ( script.SkinNames is { Length: > 1 } ) yield return new( "Change its skin", ["use", "attack2"] );

		if ( Clip( "ACT_VM_BASH" ) is not null ) yield return new( BayonetFixed ? "Stab with the bayonet" : "Hit with the gun", ["use", "attack1"] );
		if ( script.ScopeLevels.Count > 1 ) yield return new( "Change the zoom of the scope, while you aim", ["use"] );
		if ( LauncherWeapon is not null && Inventory?.Items.FirstOrDefault( item => item.GetComponent<LinkedLauncher>( true )?.Rifle == this ) is { Slot: >= 0 } launcher )
			yield return new( "Take up the grenade launcher under it", [$"Slot{launcher.Slot + 1}"] );
		if ( !IsPair || SingleOf( PrefabPath ) is null ) yield break;
		yield return new( "Drop one of the two", [PairDrops.Action], "Tap" );
		yield return new( "Drop both", [PairDrops.Action], "Hold" );
	}
}
