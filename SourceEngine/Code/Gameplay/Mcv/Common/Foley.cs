namespace Source1.Mcv;

/// <summary>
/// The sounds that others hear when someone handles a weapon. The weapon's holder hears the sounds in the clips of their own view, so the
/// scripts name a second set for everyone else.
/// </summary>
static class Foley
{
	/// <summary>Plays one of these sounds, unless the listener is the one who holds the weapon and sees it in first person.</summary>
	/// <param name="weapon">The weapon that is handled.</param>
	/// <param name="role">The sound's name in the weapon's script, such as player_reload.</param>
	internal static void Heard( Weapon weapon, string role )
	{
		if ( weapon.HasOwner && !weapon.Owner.IsProxy && !weapon.Owner.ThirdPerson ) return;
		Sounds.PlayWeaponSound( weapon, role );
	}
}
