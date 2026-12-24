using System;
using System.Threading.Tasks;

namespace Source1.Mcv;

/// <summary>What one soldier carries: a class, and a weapon for each of its slots by its script name, or null for nothing.</summary>
internal sealed record Arms( string Role, string Primary, string Secondary, string Melee, string Explosive1, string Explosive2, string Equipment, string Accessory )
{
	/// <summary>Reads what a player has sent or saved. Null for anything else.</summary>
	internal static Arms Read( string text ) => !string.IsNullOrEmpty( text ) && Json.TryDeserialize<Arms>( text, out var arms ) ? arms : null;
}

/// <summary>
/// Every weapon that a soldier of one army can carry, by the rules of the game's own loadout menu and under its names. It goes by the loadout that
/// the server gives its soldiers (<see cref="SoldierArms"/>).
/// </summary>
internal sealed class Armory
{
	const string Weapon = "Weapons", Explosive = "Explosives", Gear = "Equipment";

	sealed record Slot( string Title, string Group, Func<Arms, string> Of, Func<Arms, string, Arms> With, Func<Armory, Arms, IEnumerable<string>> Names );

	/// <summary>A gun first, which a bayonet has to fit on.</summary>
	static readonly Slot[] Slots =
	[
		new( "Primary", Weapon, arms => arms.Primary, ( arms, name ) => arms with { Primary = name }, ( armory, arms ) => armory.Listed( arms, "primary" ) ),
		new( "Secondary", Weapon, arms => arms.Secondary, ( arms, name ) => arms with { Secondary = name }, ( armory, arms ) => armory.Listed( arms, "secondary" ) ),
		new( "Melee", Weapon, arms => arms.Melee, ( arms, name ) => arms with { Melee = name }, ( armory, arms ) => armory._loadouts.Blades( armory._army.Section, arms.Primary ) ),
		new( "Explosive 1", Explosive, arms => arms.Explosive1, ( arms, name ) => arms with { Explosive1 = name }, ( armory, arms ) => armory.Listed( arms, "explosive", "slot1" ) ),
		// Both can have the same one, if a soldier can carry two of it.
		new( "Explosive 2", Explosive, arms => arms.Explosive2, ( arms, name ) => arms with { Explosive2 = name },
			( armory, arms ) => armory.Listed( arms, "explosive", "slot2" ).Where( name => !name.Equals( arms.Explosive1, StringComparison.OrdinalIgnoreCase ) || armory.Script( name )?.PrimaryReserveMax > 1 ) ),
		new( "Equipment", Gear, arms => arms.Equipment, ( arms, name ) => arms with { Equipment = name }, ( armory, arms ) => armory.Listed( arms, "equipment" ) ),
		new( "Accessory", Gear, arms => arms.Accessory, ( arms, name ) => arms with { Accessory = name }, ( armory, arms ) => armory.Listed( arms, "equipment_accessory1" ) )
	];

	readonly MilitaryConflictVietnam _mount;
	readonly Army _army;
	readonly Loadouts _loadouts;

	Armory( MilitaryConflictVietnam mount, Army army, Loadouts loadouts ) => (_mount, _army, _loadouts) = (mount, army, loadouts);

	/// <summary>Null when the game isn't there.</summary>
	internal static Armory Of( Army army ) => army is not null && Sandbox.Mounting.Directory.Get( "mcv" ) is MilitaryConflictVietnam { IsMounted: true } mount
		&& mount.LoadoutsOf( army ) is { } loadouts ? new( mount, army, loadouts ) : null;

	IEnumerable<string> Listed( Arms arms, params string[] slot ) => _loadouts.Weapons( _army.Section, arms.Role, slot );

	/// <summary>Those that this mount has made a weapon of.</summary>
	string[] Names( Slot slot, Arms arms ) => [.. slot.Names( this, arms ).Where( name => _mount.GetByPath( PathOf( name ) ) is not null )];

	string PathOf( string name ) => $"mount://{_mount.Ident}/entities/weapons/{name["weapon_".Length..].ToLowerInvariant()}.prefab";

	internal ScriptWeapon Script( string name ) => name is null ? null : _mount.FindWeaponScript( null, null, null, name.ToLowerInvariant() ) as ScriptWeapon;

	string Say( string name ) => _mount.WeaponFacts?.Text( name )?.Trim();

	/// <summary>The nearest that the game allows: whatever the class can't have is the first thing that it can.</summary>
	/// <param name="only">The one class that there is to choose from, or null for all.</param>
	internal Arms Fit( Arms arms, string only = null )
	{
		var role = only ?? (Loadouts.Roles.Contains( arms?.Role ) ? arms.Role : Loadouts.Roles[0]);
		// Everyone starts with what the game lists first, and without a gas mask.
		if ( arms?.Role != role ) arms = new( role, "", "", "", "", "", "", null );
		foreach ( var slot in Slots )
		{
			var now = slot.Of( arms );
			// Nobody goes without a main weapon.
			if ( now is null && slot != Slots[0] ) continue;
			var names = Names( slot, arms );
			if ( !names.Contains( now, StringComparer.OrdinalIgnoreCase ) ) arms = slot.With( arms, names.FirstOrDefault() );
		}
		return arms;
	}

	/// <summary>Anything that a class can have, or any class if it's null.</summary>
	internal Arms Random( string role )
	{
		var arms = Fit( null, role ?? Game.Random.FromArray( Loadouts.Roles ) );
		foreach ( var slot in Slots )
			if ( Names( slot, arms ) is { Length: > 0 } names ) arms = slot.With( arms, Game.Random.FromArray( names ) );
		return Fit( arms, role );
	}

	/// <summary>All there is to choose for a soldier who carries this.</summary>
	/// <param name="ofClass">What there would be with another class.</param>
	internal IEnumerable<Shelf<Arms>> Shelves( Arms arms, string only, Func<string, Arms> ofClass )
	{
		if ( only is null )
			yield return new( "Class", "Soldier", false, [.. Loadouts.Roles.Select( role => new Choice<Arms>( ClassOf( role ), role == arms.Role ? arms : Fit( ofClass( role ), role ) ) )] );
		foreach ( var slot in Slots )
		{
			var names = Names( slot, arms );
			if ( names.Length == 0 ) continue;
			// The few that the game has no name for the kind of go before the rest, not under the heading of another kind.
			var kinds = names.GroupBy( name => Script( name )?.WeaponType is { } type ? Say( $"weapon_category_{type}" ) : null ).OrderBy( kind => kind.Key is not null ).ToArray();
			var choices = kinds.SelectMany( kind => kind.Select( name => new Choice<Arms>( NameOf( name ), Fit( slot.With( arms, name ) ), kinds.Length > 1 ? kind.Key : null ) ) );
			if ( slot != Slots[0] ) choices = choices.Prepend( new( "None", slot.With( arms, null ) ) );
			yield return new( slot.Title, slot.Group, false, [.. choices] );
		}
	}

	/// <summary>What the army calls a class.</summary>
	internal string ClassOf( string role ) => Say( _army.TitleOf( role ) ) ?? role;

	internal string NameOf( string name ) => (Script( name ) is { } script ? _mount.WeaponFacts?.Name( script ) : null) ?? name["weapon_".Length..].Replace( '_', ' ' ).ToUpperInvariant();

	/// <summary>The weapon in one of the slots, by its title. The main one for anything else.</summary>
	internal static string In( Arms arms, string title ) => (Slots.FirstOrDefault( slot => slot.Title == title ) ?? Slots[0]).Of( arms );

	static bool IsOurs( Weapon weapon ) => weapon.GameObject.PrefabInstanceSource?.StartsWith( "mount://mcv/", StringComparison.OrdinalIgnoreCase ) == true;

	/// <summary>Runs on the host. Gives a player all of it with full ammunition, in place of what they had of this game. The rest of what they carry stays.</summary>
	internal async Task Give( PlayerController player, Arms arms )
	{
		if ( player.GetComponent<BaseInventoryComponent>() is not { } inventory ) return;
		// The launcher under a rifle goes with it.
		foreach ( var old in inventory.Items.OfType<Weapon>().Where( weapon => IsOurs( weapon ) && !LinkedLauncher.IsLinked( weapon ) ).ToArray() ) inventory.Remove( old );
		await Task.Yield();

		BaseInventoryItem first = null;
		foreach ( var same in Slots.Select( slot => slot.Of( arms ) ).OfType<string>().GroupBy( name => name, StringComparer.OrdinalIgnoreCase ) )
		{
			if ( !inventory.IsValid() ) return;
			var item = inventory.Pickup( PathOf( same.Key ), -1 );
			first ??= item;
			// A slot has room for one grenade.
			if ( item is GrenadeWeapon { PrimaryAmmoType: { } ammo } ) inventory.SetAmmo( ammo, same.Count() );
		}
		if ( first.IsValid() ) inventory.Switch( first );
	}
}
