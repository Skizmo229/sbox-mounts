namespace Source1.Mcv;

/// <summary>
/// Keeps the bodygroups and the skin of a weapon's two world models up to date: the one on the ground and the one in its holder's hands.
/// That includes the bayonet, the bipod and the rifle grenade.
/// </summary>
sealed class WorldModelAppearance
{
	/// <summary>What each of the two models was last given.</summary>
	(Model Model, bool Bayonet, bool Bipod, bool Grenade, int Skin) _dropped, _held;

	public void Update( Weapon weapon )
	{
		if ( Application.IsDedicatedServer || weapon.Setup.Data is not WeaponScriptData script ) return;
		var gun = weapon as Firearm;
		var skin = (weapon as ISkinChoice)?.ChosenSkin ?? script.Skin;
		Apply( script, weapon.IsHeld ? null : weapon.DroppedGameObject, gun, skin, ref _dropped );
		Apply( script, weapon.WorldModel, gun, skin, ref _held );
	}

	static void Apply( WeaponScriptData script, GameObject root, Firearm gun, int skin, ref (Model, bool, bool, bool, int) dressed )
	{
		if ( !root.IsValid() )
		{
			dressed = default;
			return;
		}
		if ( root.GetComponentInChildren<SkinnedModelRenderer>( true ) is not { Model: { } model } renderer ) return;
		var worn = (model, gun is { BayonetFixed: true }, gun is { BipodDown: true }, gun is { GrenadeMode: true }, skin);
		if ( worn == dressed ) return;
		dressed = worn;
		script.ApplyAppearance( renderer, skin );
		if ( gun is null ) return;
		if ( gun.BayonetFixed || script.HasBayonet )
			WeaponScriptData.SetPart( renderer, "bayonet", gun.BayonetFixed ? 1 : script.Parts.GetValueOrDefault( "bayonet" ) );
		// The choice after the folded legs is the legs set up.
		if ( script.HasBipod )
			WeaponScriptData.SetPart( renderer, "bipod", script.Parts.GetValueOrDefault( "bipod" ) + (gun.BipodDown ? 1 : 0) );
		if ( gun is not { GrenadeScriptName: not null, GrenadeClipSet: WeaponViewModel.ClipSets.RifleGrenade } ) return;
		WeaponScriptData.SetPart( renderer, "mount", gun.GrenadeMode ? 1 : 0 );
		WeaponScriptData.SetPart( renderer, "grenade", gun.GrenadeMode ? 1 : 0 );
	}
}
