using System;
using System.Threading.Tasks;

namespace Source1.Mcv;

/// <summary>What one soldier carries: a class, and for each of its slots the script name of a weapon, or null for nothing.</summary>
internal sealed record Arms( string Role, string Primary, string Secondary, string Melee,
	string Explosive1, string Explosive2, string Equipment, string Accessory )
{
	/// <summary>Reads what a player has sent or saved. Null if the text is anything else.</summary>
	internal static Arms Read( string text ) =>
		!string.IsNullOrEmpty( text ) && Json.TryDeserialize<Arms>( text, out var arms ) ? arms : null;
}

/// <summary>
/// Every weapon that a soldier of one army can carry, by the rules and with the names of the game's own loadout menu. The rules are those
/// of the loadout that the server gives its soldiers (<see cref="SoldierArms"/>).
/// </summary>
internal sealed class Armory
{
	// The headings of the menu.
	const string Weapon = "Weapons", Explosive = "Explosives", Gear = "Equipment";

	/// <summary>One of the slots that a soldier has for weapons.</summary>
	/// <param name="Title">The slot's name in the menu.</param>
	/// <param name="Group">The heading that the slot is under.</param>
	/// <param name="Of">Reads the weapon in the slot.</param>
	/// <param name="With">Puts a weapon in the slot.</param>
	/// <param name="Names">The script names of what can go in the slot, given everything else that the soldier carries.</param>
	sealed record Slot( string Title, string Group, Func<Arms, string> Of, Func<Arms, string, Arms> With,
		Func<Armory, Arms, IEnumerable<string>> Names );

	/// <summary>The slots in the order of the menu. The main weapon comes first, because a bayonet has to fit on it.</summary>
	static readonly Slot[] Slots =
	[
		new( "Primary", Weapon,
			arms => arms.Primary,
			( arms, name ) => arms with { Primary = name },
			( armory, arms ) => armory.Listed( arms, "primary" ) ),
		new( "Secondary", Weapon,
			arms => arms.Secondary,
			( arms, name ) => arms with { Secondary = name },
			( armory, arms ) => armory.Listed( arms, "secondary" ) ),
		new( "Melee", Weapon,
			arms => arms.Melee,
			( arms, name ) => arms with { Melee = name },
			( armory, arms ) => armory._loadouts.Blades( armory._army.Section, arms.Primary ) ),
		new( "Explosive 1", Explosive,
			arms => arms.Explosive1,
			( arms, name ) => arms with { Explosive1 = name },
			( armory, arms ) => armory.Listed( arms, "explosive", "slot1" ) ),
		// Both slots can have the same explosive, if a soldier can carry two of it.
		new( "Explosive 2", Explosive,
			arms => arms.Explosive2,
			( arms, name ) => arms with { Explosive2 = name },
			( armory, arms ) => armory.Listed( arms, "explosive", "slot2" )
				.Where( name => !name.Equals( arms.Explosive1, StringComparison.OrdinalIgnoreCase )
					|| armory.Script( name )?.PrimaryReserveMax > 1 ) ),
		new( "Equipment", Gear,
			arms => arms.Equipment,
			( arms, name ) => arms with { Equipment = name },
			( armory, arms ) => armory.Listed( arms, "equipment" ) ),
		new( "Accessory", Gear,
			arms => arms.Accessory,
			( arms, name ) => arms with { Accessory = name },
			( armory, arms ) => armory.Listed( arms, "equipment_accessory1" ) )
	];

	readonly MilitaryConflictVietnam _mount;
	readonly Army _army;
	readonly Loadouts _loadouts;

	Armory( MilitaryConflictVietnam mount, Army army, Loadouts loadouts ) => (_mount, _army, _loadouts) = (mount, army, loadouts);

	/// <summary>The weapons of an army, or null if the game isn't mounted.</summary>
	internal static Armory Of( Army army ) => army is not null
		&& Sandbox.Mounting.Directory.Get( "mcv" ) is MilitaryConflictVietnam { IsMounted: true } mount
		&& mount.LoadoutsOf( army ) is { } loadouts ? new( mount, army, loadouts ) : null;

	/// <summary>The script names of what the soldier's class can carry in a slot.</summary>
	IEnumerable<string> Listed( Arms arms, params string[] slot ) => _loadouts.Weapons( _army.Section, arms.Role, slot );

	/// <summary>The script names of what can go in a slot, without the weapons that this mount hasn't made.</summary>
	string[] Names( Slot slot, Arms arms ) => [.. slot.Names( this, arms ).Where( name => _mount.GetByPath( PathOf( name ) ) is not null )];

	string PathOf( string name ) => Loadouts.PrefabPath( _mount.Ident, name );

	/// <summary>The script of a weapon, or null if there is none.</summary>
	internal ScriptWeapon Script( string name ) => name is null ? null
		: _mount.FindWeaponScript( null, null, null, name.ToLowerInvariant() ) as ScriptWeapon;

	/// <summary>One of the game's English texts by its name, or null.</summary>
	string Say( string name ) => _mount.WeaponFacts?.Text( name )?.Trim();

	/// <summary>
	/// The nearest that the game allows to what a soldier carries. Whatever the class can't have becomes the first
	/// thing that it can have in that slot.
	/// </summary>
	/// <param name="only">The only class that can be chosen, or null if all can.</param>
	internal Arms Fit( Arms arms, string only = null )
	{
		var role = only ?? (Loadouts.Roles.Contains( arms?.Role ) ? arms.Role : Loadouts.Roles[0]);
		// A class that is new to the player starts with the first thing that the game lists for each slot, and without a gas mask.
		if ( arms?.Role != role ) arms = new( role, "", "", "", "", "", "", null );
		foreach ( var slot in Slots )
		{
			var now = slot.Of( arms );
			// Nobody goes without a main weapon, but the other slots can be empty.
			if ( now is null && slot != Slots[0] ) continue;
			var names = Names( slot, arms );
			if ( !names.Contains( now, StringComparer.OrdinalIgnoreCase ) ) arms = slot.With( arms, names.FirstOrDefault() );
		}
		return arms;
	}

	/// <summary>Random weapons for a class, or for a random class if it's null.</summary>
	internal Arms Random( string role )
	{
		var arms = Fit( null, role ?? Game.Random.FromArray( Loadouts.Roles ) );
		foreach ( var slot in Slots )
			if ( Names( slot, arms ) is { Length: > 0 } names ) arms = slot.With( arms, Game.Random.FromArray( names ) );
		return Fit( arms, role );
	}

	/// <summary>Everything that there is to choose for a soldier who carries this, one shelf for the class and one for each slot.</summary>
	/// <param name="only">The only class that can be chosen, or null if all can.</param>
	/// <param name="ofClass">Gives what the soldier would carry with another class.</param>
	internal IEnumerable<Shelf<Arms>> Shelves( Arms arms, string only, Func<string, Arms> ofClass )
	{
		if ( only is null )
		{
			var classes = Loadouts.Roles.Select( role =>
				new Choice<Arms>( ClassOf( role ), role == arms.Role ? arms : Fit( ofClass( role ), role ) ) );
			yield return new( "Class", "Soldier", false, [.. classes] );
		}
		foreach ( var slot in Slots )
		{
			var names = Names( slot, arms );
			if ( names.Length == 0 ) continue;
			// A few weapons are of a kind that the game has no name for. They go first, so that they don't end
			// up under the heading of another kind.
			var kinds = names.GroupBy( name => Script( name )?.WeaponType is { } type ? Say( $"weapon_category_{type}" ) : null )
				.OrderBy( kind => kind.Key is not null ).ToArray();
			var choices = kinds.SelectMany( kind => kind.Select( name =>
				new Choice<Arms>( NameOf( name ), Fit( slot.With( arms, name ) ), kinds.Length > 1 ? kind.Key : null ) ) );
			if ( slot != Slots[0] ) choices = choices.Prepend( new( "None", slot.With( arms, null ) ) );
			yield return new( slot.Title, slot.Group, false, [.. choices] );
		}
	}

	/// <summary>The name that the army has for a class.</summary>
	internal string ClassOf( string role ) => Say( _army.TitleOf( role ) ) ?? role;

	/// <summary>The name of a weapon as the game shows it, or else made from its script's name.</summary>
	internal string NameOf( string name ) => (Script( name ) is { } script ? _mount.WeaponFacts?.Name( script ) : null)
		?? name["weapon_".Length..].Replace( '_', ' ' ).ToUpperInvariant();

	/// <summary>The weapon in the slot with this title, or the main weapon if no slot has it.</summary>
	internal static string In( Arms arms, string title ) =>
		(Slots.FirstOrDefault( slot => slot.Title == title ) ?? Slots[0]).Of( arms );

	/// <summary>Whether a weapon is one of this mount's.</summary>
	static bool IsOurs( Weapon weapon ) =>
		weapon.GameObject.PrefabInstanceSource?.StartsWith( "mount://mcv/", StringComparison.OrdinalIgnoreCase ) == true;

	/// <summary>
	/// Gives a player all of these weapons with full ammunition, in place of the weapons of this mount that they had. Everything else
	/// that they carry stays. The player is on the army's side while they have any of the weapons. Runs on the host.
	/// </summary>
	internal async Task Give( PlayerController player, Arms arms )
	{
		if ( player.GetComponent<BaseInventoryComponent>() is not { } inventory ) return;
		// A launcher under a rifle is removed together with the rifle.
		var previous = inventory.Items.OfType<Weapon>().Where( weapon => IsOurs( weapon ) && !LinkedLauncher.IsLinked( weapon ) ).ToArray();
		foreach ( var weapon in previous ) inventory.Remove( weapon );
		await Task.Yield();

		var given = new List<BaseInventoryItem>();
		foreach ( var same in Slots.Select( slot => slot.Of( arms ) ).OfType<string>()
			.GroupBy( name => name, StringComparer.OrdinalIgnoreCase ) )
		{
			if ( !inventory.IsValid() ) return;
			var item = inventory.Pickup( PathOf( same.Key ), -1 );
			if ( item.IsValid() ) given.Add( item );
			// The inventory has one item for all grenades of a kind, so two of the same are two rounds.
			if ( item is GrenadeWeapon { PrimaryAmmoType: { } ammo } ) inventory.SetAmmo( ammo, same.Count() );
		}
		if ( given.Count == 0 || !player.IsValid() ) return;
		PlayerSoldier.Equip( player, _army, [.. given] );
		inventory.Switch( given[0] );
	}
}
