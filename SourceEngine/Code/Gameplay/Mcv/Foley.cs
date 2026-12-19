namespace Source1.Mcv;

/// <summary>
/// What others hear of someone handling a weapon. Their own view has these sounds in its clips, so the scripts name a second
/// set for everyone else.
/// </summary>
static class Foley
{
	internal static void Heard( Weapon weapon, string role )
	{
		if ( weapon.HasOwner && !weapon.Owner.IsProxy && !weapon.Owner.ThirdPerson ) return;
		Sounds.PlayWeaponSound( weapon, role );
	}
}
