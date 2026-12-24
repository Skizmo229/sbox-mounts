namespace Source1.Mcv;

/// <summary>
/// Dresses the models of a weapon in the world, the one that lies on the ground and the one in its holder's hands: it gives each the parts
/// and the skin of the weapon once the model has loaded, and again when they change.
/// </summary>
sealed class WorldDress
{
	// How each of the two models was dressed last.
	(Model Model, bool Bayonet, bool Bipod, bool Grenade, int Skin) _dropped, _held;

	public void Update( Weapon weapon )
	{
		if ( Application.IsDedicatedServer || weapon.Setup.Data is not ScriptWeapon script ) return;
		var gun = weapon as Firearm;
		var skin = (weapon as ISkinChoice)?.ChosenSkin ?? script.Skin;
		Dress( script, weapon.IsHeld ? null : weapon.DroppedGameObject, gun, skin, ref _dropped );
		Dress( script, weapon.WorldModel, gun, skin, ref _held );
	}

	static void Dress( ScriptWeapon script, GameObject root, Firearm gun, int skin, ref (Model, bool, bool, bool, int) dressed )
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
		script.Dress( renderer, skin );
		if ( gun is null ) return;
		if ( gun.BayonetFixed || script.HasBayonet )
			SetPart( renderer, "bayonet", gun.BayonetFixed ? 1 : script.Parts.GetValueOrDefault( "bayonet" ) );
		// Of the choices for this part, the one after the folded legs is the legs set up.
		if ( script.HasBipod ) SetPart( renderer, "bipod", script.Parts.GetValueOrDefault( "bipod" ) + (gun.BipodDown ? 1 : 0) );
		if ( gun is not { GrenadeScript: not null, GrenadeClips: WeaponViewModel.ClipSets.RifleGrenade } ) return;
		SetPart( renderer, "mount", gun.GrenadeMode ? 1 : 0 );
		SetPart( renderer, "grenade", gun.GrenadeMode ? 1 : 0 );
	}

	static void SetPart( SkinnedModelRenderer renderer, string part, int choice )
	{
		if ( renderer.Model.Parts.Get( part ) is not null ) renderer.SetBodyGroup( part, choice );
	}
}
