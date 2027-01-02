using System;
using System.Threading.Tasks;

namespace Source1.Mcv;

/// <summary>
/// Every weapon that a soldier of one army can carry, by the rules and with the names of the game's own loadout menu. Soldiers get theirs
/// by the same rules (<see cref="SoldierWeaponPicker"/>). Weapons go by the names of their scripts, such as weapon_ak47.
/// </summary>
internal sealed class Armory
{
	// The headings of the menu.
	const string WeaponsHeading = "Weapons";
	const string ExplosivesHeading = "Explosives";
	const string EquipmentHeading = "Equipment";

	/// <param name="Group">The heading that the slot is under.</param>
	/// <param name="GetOptions">What can go in the slot, given everything else that the soldier carries.</param>
	sealed record Slot( string Title, string Group, Func<LoadoutChoice, string> GetWeapon,
		Func<LoadoutChoice, string, LoadoutChoice> WithWeapon, Func<Armory, LoadoutChoice, IEnumerable<string>> GetOptions );

	/// <summary>In the order of the menu. The main weapon comes first, because a bayonet has to fit on it.</summary>
	static readonly Slot[] Slots =
	[
		new( "Primary", WeaponsHeading,
			loadout => loadout.Primary,
			( loadout, name ) => loadout with { Primary = name },
			( armory, loadout ) => armory.GetListedWeapons( loadout, "primary" ) ),
		new( "Secondary", WeaponsHeading,
			loadout => loadout.Secondary,
			( loadout, name ) => loadout with { Secondary = name },
			( armory, loadout ) => armory.GetListedWeapons( loadout, "secondary" ) ),
		new( "Melee", WeaponsHeading,
			loadout => loadout.Melee,
			( loadout, name ) => loadout with { Melee = name },
			( armory, loadout ) => armory._loadouts.GetMeleeWeapons( armory._army.LoadoutSection, loadout.Primary ) ),
		new( "Explosive 1", ExplosivesHeading,
			loadout => loadout.Explosive1,
			( loadout, name ) => loadout with { Explosive1 = name },
			( armory, loadout ) => armory.GetListedWeapons( loadout, "explosive", "slot1" ) ),
		// Both slots can have the same explosive, if a soldier can carry two of it.
		new( "Explosive 2", ExplosivesHeading,
			loadout => loadout.Explosive2,
			( loadout, name ) => loadout with { Explosive2 = name },
			( armory, loadout ) => armory.GetListedWeapons( loadout, "explosive", "slot2" )
				.Where( name => !name.Equals( loadout.Explosive1, StringComparison.OrdinalIgnoreCase )
					|| armory.FindScript( name )?.PrimaryReserveMax > 1 ) ),
		new( "Equipment", EquipmentHeading,
			loadout => loadout.Equipment,
			( loadout, name ) => loadout with { Equipment = name },
			( armory, loadout ) => armory.GetListedWeapons( loadout, "equipment" ) ),
		new( "Accessory", EquipmentHeading,
			loadout => loadout.Accessory,
			( loadout, name ) => loadout with { Accessory = name },
			( armory, loadout ) => armory.GetListedWeapons( loadout, "equipment_accessory1" ) )
	];

	readonly MilitaryConflictVietnam _mount;
	readonly Army _army;
	readonly Loadouts _loadouts;

	Armory( MilitaryConflictVietnam mount, Army army, Loadouts loadouts ) => (_mount, _army, _loadouts) = (mount, army, loadouts);

	/// <summary>Null if the game isn't mounted.</summary>
	internal static Armory Create( Army army ) => army is not null && MilitaryConflictVietnam.Mounted is { } mount
		&& mount.GetCrateLoadouts( army ) is { } loadouts ? new( mount, army, loadouts ) : null;

	/// <summary>
	/// The nearest that the game allows. What the class can't have becomes the first thing that it can have in that slot.
	/// </summary>
	/// <param name="requiredRole">The only class that can be chosen, or null if all can.</param>
	internal LoadoutChoice MakeValid( LoadoutChoice loadout, string requiredRole = null )
	{
		var role = requiredRole ?? (Loadouts.Roles.Contains( loadout?.Role ) ? loadout.Role : Loadouts.Roles[0]);
		// A class that is new to the player starts with the first thing that the game lists for each slot, and without a gas mask.
		if ( loadout?.Role != role ) loadout = new( role, "", "", "", "", "", "", null );
		foreach ( var slot in Slots )
		{
			var current = slot.GetWeapon( loadout );
			// Nobody goes without a main weapon, but the other slots can be empty.
			if ( current is null && slot != Slots[0] ) continue;
			var names = GetAvailableWeapons( slot, loadout );
			if ( !names.Contains( current, StringComparer.OrdinalIgnoreCase ) )
				loadout = slot.WithWeapon( loadout, names.FirstOrDefault() );
		}
		return loadout;
	}

	/// <param name="role">The class, or null for a random one.</param>
	internal LoadoutChoice CreateRandom( string role )
	{
		var loadout = MakeValid( null, role ?? Game.Random.FromArray( Loadouts.Roles ) );
		foreach ( var slot in Slots )
			if ( GetAvailableWeapons( slot, loadout ) is { Length: > 0 } names )
				loadout = slot.WithWeapon( loadout, Game.Random.FromArray( names ) );
		return MakeValid( loadout, role );
	}

	/// <summary>One category for the class and one for each slot, with what the soldier would carry after each choice.</summary>
	/// <param name="requiredRole">The only class that can be chosen, or null if all can.</param>
	/// <param name="getLoadoutForRole">Returns what the soldier would carry with another class.</param>
	internal IEnumerable<ChoiceCategory<LoadoutChoice>> GetCategories( LoadoutChoice loadout, string requiredRole,
		Func<string, LoadoutChoice> getLoadoutForRole )
	{
		if ( requiredRole is null )
		{
			var classes = Loadouts.Roles.Select( role => new Choice<LoadoutChoice>(
				GetClassTitle( role ), role == loadout.Role ? loadout : MakeValid( getLoadoutForRole( role ), role ) ) );
			yield return new( "Class", "Soldier", false, [.. classes] );
		}
		foreach ( var slot in Slots )
		{
			var names = GetAvailableWeapons( slot, loadout );
			if ( names.Length == 0 ) continue;
			// The game has no name for the kind of a few weapons. They go first, so that they don't end up under another kind's heading.
			var kinds = names
				.GroupBy( name => FindScript( name )?.WeaponType is { } type ? _mount.Localize( $"weapon_category_{type}" ) : null )
				.OrderBy( kind => kind.Key is not null ).ToArray();
			var choices = kinds.SelectMany( kind => kind.Select( name => new Choice<LoadoutChoice>(
				GetWeaponTitle( name ), MakeValid( slot.WithWeapon( loadout, name ) ), kinds.Length > 1 ? kind.Key : null ) ) );
			if ( slot != Slots[0] ) choices = choices.Prepend( new( "None", slot.WithWeapon( loadout, null ) ) );
			yield return new( slot.Title, slot.Group, false, [.. choices] );
		}
	}

	/// <summary>By the game's loadout file.</summary>
	IEnumerable<string> GetListedWeapons( LoadoutChoice loadout, params string[] slot ) =>
		_loadouts.GetWeapons( _army.LoadoutSection, loadout.Role, slot );

	/// <summary>Without the weapons that this mount hasn't made.</summary>
	string[] GetAvailableWeapons( Slot slot, LoadoutChoice loadout ) =>
		[.. slot.GetOptions( this, loadout ).Where( name => _mount.GetByPath( GetPrefabPath( name ) ) is not null )];

	string GetPrefabPath( string name ) => Loadouts.GetPrefabPath( _mount.Ident, name );

	internal WeaponScriptData FindScript( string name ) => name is null ? null
		: _mount.FindWeaponScript( null, null, null, name.ToLowerInvariant() ) as WeaponScriptData;

	internal string GetClassTitle( string role ) => _mount.Localize( _army.GetRoleTitleToken( role ) ) ?? role;

	/// <summary>The game's name for a weapon, or one made from its script's name.</summary>
	internal string GetWeaponTitle( string name ) => (FindScript( name ) is { } script ? _mount.WeaponFacts?.GetName( script ) : null)
		?? name["weapon_".Length..].Replace( '_', ' ' ).ToUpperInvariant();

	/// <summary>The main weapon if there is no slot with this title.</summary>
	internal static string GetWeaponInSlot( LoadoutChoice loadout, string title ) =>
		(Slots.FirstOrDefault( slot => slot.Title == title ) ?? Slots[0]).GetWeapon( loadout );

	/// <summary>
	/// Gives a player these weapons with full ammunition, in place of all weapons of this mount that they had. The player is on the army's
	/// side while they have any of them. Runs on the host.
	/// </summary>
	internal async Task Give( PlayerController player, LoadoutChoice loadout )
	{
		if ( player.GetComponent<BaseInventoryComponent>() is not { } inventory ) return;
		// A launcher under a rifle is removed together with the rifle.
		var previous = inventory.Items.OfType<Weapon>()
			.Where( weapon => IsMcvWeapon( weapon ) && !LinkedLauncher.IsLinked( weapon ) ).ToArray();
		foreach ( var weapon in previous ) inventory.Remove( weapon );
		await Task.Yield();

		var given = new List<BaseInventoryItem>();
		foreach ( var same in Slots.Select( slot => slot.GetWeapon( loadout ) ).OfType<string>()
			.GroupBy( name => name, StringComparer.OrdinalIgnoreCase ) )
		{
			if ( !inventory.IsValid() ) return;
			var item = inventory.Pickup( GetPrefabPath( same.Key ), -1 );
			if ( item.IsValid() ) given.Add( item );
			// The inventory has one item for all grenades of a kind, so two of the same are two rounds.
			if ( item is GrenadeWeapon { PrimaryAmmoType: { } ammo } ) inventory.SetAmmo( ammo, same.Count() );
		}
		if ( given.Count == 0 || !player.IsValid() ) return;
		PlayerSoldier.SetLoadout( player, _army, [.. given] );
		inventory.Switch( given[0] );
	}

	static bool IsMcvWeapon( Weapon weapon ) =>
		weapon.GameObject.PrefabInstanceSource?.StartsWith( "mount://mcv/", StringComparison.OrdinalIgnoreCase ) == true;
}
