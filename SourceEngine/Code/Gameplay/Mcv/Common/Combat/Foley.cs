namespace Source1.Mcv;

/// <summary>
/// The sounds that others hear when someone handles a weapon. The holder hears those in the clips of their own view, so the scripts have a
/// second set.
/// </summary>
static class Foley
{
	/// <param name="soundName">Its name in the weapon's script, such as player_reload.</param>
	internal static void PlayForOthers( Weapon weapon, string soundName )
	{
		if ( weapon.HasOwner && !weapon.Owner.IsProxy && !weapon.Owner.ThirdPerson ) return;
		Sounds.PlayWeaponSound( weapon, soundName );
	}
}
