using System;

namespace Source1.Mcv;

// What soldiers carry.
partial class Loadouts
{
	/// <summary>What a soldier carries beside the primary and the melee weapon, by script names. Null for an empty slot.</summary>
	/// <param name="Equipment">What only this class has, such as a rocket launcher or a medical box.</param>
	internal readonly record struct SecondaryItems( string Sidearm, string[] Grenades, string Equipment );

	internal static string GetPrefabPath( string mountName, string weapon ) =>
		$"mount://{mountName}/entities/weapons/{weapon["weapon_".Length..].ToLowerInvariant()}.prefab";

	/// <summary>What a class can carry in a slot.</summary>
	/// <param name="slot">Block names in the file, such as "primary", or "explosive" and "slot1".</param>
	internal IEnumerable<string> GetWeapons( string section, string role, params string[] slot )
	{
		// Some slots sort their weapons into blocks by kind.
		var names = GetLeafNames( FindBlock( _weaponFile, ["weapons", section, role, .. slot] ) );
		// Some classes have no grenades, and get none from the arsenal either.
		if ( _arsenal is not null && (slot[0] != "explosive" || names.Any()) )
			names = names.Where( _arsenal.IsFromWarYears ).Concat( _arsenal.GetWeapons( role, slot[0] ) );
		return names.Distinct( StringComparer.OrdinalIgnoreCase );

		static IEnumerable<string> GetLeafNames( VmtNode node ) =>
			node?.Children.SelectMany( x => x.IsBlock ? GetLeafNames( x ) : [x.Name] ) ?? [];
	}

	/// <summary>A random class that can carry this primary weapon, or null.</summary>
	internal string PickRoleFor( string section, string weapon ) =>
		PickOne( Roles.Where( role => GetWeapons( section, role, "primary" ).Contains( weapon, StringComparer.OrdinalIgnoreCase ) ) );

	/// <param name="role">Null for any class.</param>
	/// <param name="usable">The weapons that NPCs can fight with.</param>
	internal string PickPrimary( string section, string role, IReadOnlySet<string> usable ) =>
		PickOne( (string.IsNullOrEmpty( role ) ? Roles : [role]).SelectMany( each => GetWeapons( section, each, "primary" ) )
			.Distinct( StringComparer.OrdinalIgnoreCase ).Where( usable.Contains ) );

	/// <summary>
	/// Picks at random for every slot beside the primary weapon: a sidearm, a different grenade for each of the class's grenade slots, and
	/// the class's own equipment.
	/// </summary>
	internal SecondaryItems PickSecondaryItems( string section, string role )
	{
		var grenades = new List<string>();
		// The second slot goes first. Its list is shorter, sometimes a single grenade that the first slot has too.
		foreach ( var slot in (string[])["slot2", "slot1"] )
		{
			var choices = GetWeapons( section, role, "explosive", slot ).Except( grenades, StringComparer.OrdinalIgnoreCase );
			if ( PickOne( choices ) is { } grenade ) grenades.Add( grenade );
		}
		var sidearm = PickOne( GetWeapons( section, role, "secondary" ) );
		return new( sidearm, [.. grenades], PickOne( GetWeapons( section, role, "equipment" ) ) );
	}

	internal string PickMelee( string section, string primary ) => PickOne( GetMeleeWeapons( section, primary ) );

	/// <summary>The melee weapons that go with a primary weapon. Some bayonets only go with the guns that they fit on.</summary>
	internal IEnumerable<string> GetMeleeWeapons( string section, string primary )
	{
		var rules = FindBlock( _weaponFile, "melee", section )?.Children ?? [];
		var names = rules.Where( rule => rule.Value == "all"
				|| (primary is not null && SplitList( rule.Value ).Any( mask => MatchesMask( mask, primary ) )) )
			.Select( rule => rule.Name );
		if ( _arsenal is not null )
			names = names.Where( _arsenal.IsFromWarYears )
				.Concat( _arsenal.MeleeWeapons.Except( rules.Select( rule => rule.Name ), StringComparer.OrdinalIgnoreCase ) );
		return names;
	}

	internal string GetGasMask( string section, string role ) => GetWeapons( section, role, "equipment_accessory1" ).FirstOrDefault();

	/// <param name="mask">A script name, which can have one * for any characters.</param>
	static bool MatchesMask( string mask, string weapon ) => mask.IndexOf( '*' ) is >= 0 and var star
		? weapon.Length >= mask.Length - 1 && weapon.StartsWith( mask[..star], StringComparison.OrdinalIgnoreCase )
			&& weapon.EndsWith( mask[(star + 1)..], StringComparison.OrdinalIgnoreCase )
		: weapon.Equals( mask, StringComparison.OrdinalIgnoreCase );
}
