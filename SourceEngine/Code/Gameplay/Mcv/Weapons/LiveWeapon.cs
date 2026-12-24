using System;

namespace Source1.Mcv;

/// <summary>
/// The setting on a spawned weapon model that makes it more than a prop. While it is on, players pick the prop up the way they pick up
/// a dropped weapon, and get the weapon that the model shows.
/// </summary>
[Title( "Live Weapon" )]
[Category( "Source 1" )]
[Icon( "pan_tool" )]
public sealed class LiveWeapon : Component, Component.IPressable
{
	/// <summary>Whether players can pick this prop up as a real weapon, by walking over it or pressing use.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost )] public bool Live { get; set; }

	/// <summary>Seconds between two looks for players who touch the prop.</summary>
	const float SweepInterval = 0.25f;
	/// <summary>Seconds a prop waits before it offers itself again, after an inventory refused it.</summary>
	const float RefusedInterval = 2;
	TimeUntil _nextSweep;

	/// <summary>The path of the prefab of the weapon this prop shows, or null when it shows none.</summary>
	string WeaponPath => GetComponent<ModelRenderer>() is { } look ? Find( look ) : null;

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || !_nextSweep ) return;
		_nextSweep = SweepInterval;
		Weigh();
		if ( !Live ) return;
		foreach ( var inventory in Scene.GetAll<BaseInventoryComponent>().ToArray() )
			if ( inventory.PickupMode == BaseInventoryComponent.PickupBehaviour.Touch && Touches( inventory )
				&& Give( inventory ) is not null ) return;
	}

	/// <summary>The look of the model when its weight was last set.</summary>
	(Model Model, string Skin, ulong Parts) _weighed;

	/// <summary>
	/// Gives the prop the weight of the weapon it shows. Runs again when the look of the model changes, as other parts or another skin can
	/// make it another weapon.
	/// </summary>
	void Weigh()
	{
		if ( GetComponent<ModelRenderer>() is not { } look
			|| (look.Model, look.MaterialGroup, look.BodyGroups) is var shown && shown == _weighed ) return;
		_weighed = shown;
		var weight = GetComponent<WeaponWeight>( true );
		var isNew = !weight.IsValid();
		if ( isNew ) weight = AddComponent<WeaponWeight>();
		weight.Real = Shown( look )?.Mass ?? 0;
		if ( isNew && Network.Active ) Network.Refresh( weight );
	}

	/// <summary>
	/// Whether the prop is as close to an inventory as an item has to be to get picked up. The sphere is the one in which an inventory
	/// looks for items. It doesn't find a prop by itself, as a prop isn't an item.
	/// </summary>
	bool Touches( BaseInventoryComponent inventory )
	{
		var reach = new Sphere( inventory.WorldPosition, inventory.PickupRadius );
		return GameObject.GetBounds().ClosestPoint( reach.Center ).Distance( reach.Center ) <= reach.Radius
			&& Scene.FindInPhysics( reach ).Any( found => found.GetComponentInParent<LiveWeapon>() == this );
	}

	/// <summary>
	/// Puts the weapon in the world and has the inventory pick it up, so that the inventory decides as it does for any other weapon.
	/// Returns the weapon, or the pair of guns that the weapon became one of. The returned weapon is destroyed already if the inventory
	/// had one like it and only took its rounds. Null means that the inventory refused the weapon, and leaves the prop where it is.
	/// </summary>
	BaseCombatWeapon Give( BaseInventoryComponent inventory )
	{
		if ( GameObject.IsDestroyed || WeaponPath is not { } path || !HasUse( inventory, path )
			|| GameObject.GetPrefab( path ) is not { } prefab ) return null;

		var clone = prefab.Clone( new CloneConfig { Transform = WorldTransform.WithScale( 1 ), StartEnabled = false } );
		clone.NetworkSpawn( false, inventory.Network.Owner );
		var weapon = clone.GetComponent<BaseCombatWeapon>( true );
		inventory.PickupWorldItem( weapon );
		if ( !clone.IsDestroyed && weapon.Inventory != inventory )
		{
			clone.Destroy();
			_nextSweep = RefusedInterval;
			return null;
		}

		GameObject.Destroy();
		return (weapon as Firearm)?.Joined ?? weapon;
	}

	/// <summary>
	/// Whether an inventory can use the weapon with this prefab. An inventory holds one of each weapon, and takes a second one only for its
	/// rounds, or to make a pair of the two.
	/// </summary>
	static bool HasUse( BaseInventoryComponent inventory, string path )
	{
		var held = inventory.Items.OfType<BaseCombatWeapon>().FirstOrDefault( item => item.GameObject.PrefabInstanceSource == path );
		if ( held is null || Firearm.PartnerFor( inventory, path ) is not null ) return true;
		return held.UsesAmmo && (HasRoom( held.PrimaryAmmoType ) || HasRoom( held.SecondaryAmmoType ));

		bool HasRoom( BaseAmmoResource ammo ) => ammo is not null && inventory.GetAmmo( ammo ) < ammo.MaxReserve;
	}

	/// <summary>The inventory of the player who presses use, or null if the prop is only a prop to them.</summary>
	BaseInventoryComponent InventoryOf( Component source )
	{
		if ( !Live || source?.GetComponentInParent<BaseInventoryComponent>( true ) is not { } inventory ) return null;
		if ( inventory.PickupMode == BaseInventoryComponent.PickupBehaviour.None ) return null;
		return WeaponPath is { } path && HasUse( inventory, path ) ? inventory : null;
	}

	// While the setting is off, this says no, and pressing use carries the prop about as it does any other.
	bool IPressable.CanPress( IPressable.Event e ) => InventoryOf( e.Source ) is not null;

	IPressable.Tooltip? IPressable.GetTooltip( IPressable.Event e )
	{
		if ( InventoryOf( e.Source ) is null ) return null;
		var name = GameObject.GetPrefab( WeaponPath )?.GetComponent<BaseCombatWeapon>( true )?.DisplayName;
		return new IPressable.Tooltip( name, "touch_app", "Pick up" );
	}

	bool IPressable.Press( IPressable.Event e )
	{
		Take( e.Source.GameObject );
		return true;
	}

	[Rpc.Host]
	void Take( GameObject source )
	{
		var player = source?.Root.GetComponent<PlayerController>();
		if ( !player.IsValid() || (Rpc.Caller is not null && player.Network.Owner != Rpc.Caller)
			|| InventoryOf( player ) is not { } inventory ) return;
		var eye = player.EyeTransform.Position;
		if ( eye.Distance( GameObject.GetBounds().ClosestPoint( eye ) ) > player.ReachLength ) return;
		// A weapon the player asked for goes in their hands. One they only walked over does so if it's better than the one they hold.
		if ( Give( inventory ) is { } weapon && weapon.IsValid() && weapon.Inventory == inventory ) inventory.Switch( weapon );
	}

	/// <summary>The path of the prefab of the weapon that a model shows with its parts and skin, or null if it shows none.</summary>
	internal static string Find( ModelRenderer look ) => Shown( look ) is { } weapon ? Prefab( weapon ) : null;

	static string Prefab( ScriptWeapon weapon ) => $"mount://{Rounds.Mount}/entities/weapons/{weapon.ClassName["weapon_".Length..]}.prefab";

	/// <summary>The weapon that a model shows. Several weapons can share one model, each with other parts or another skin.</summary>
	static ScriptWeapon Shown( ModelRenderer look )
	{
		const string extension = ".vmdl";
		if ( look.Model?.ResourcePath is not { } name || !name.EndsWith( extension, StringComparison.OrdinalIgnoreCase ) ) return null;
		if ( Sandbox.Mounting.Directory.Get( MountContent.Of( name ) ) is not MilitaryConflictVietnam mount ) return null;

		// A viewmodel is mounted as a prop under a path that isn't the model's own.
		var viewModel = (mount.GetByPath( name ) as ViewModelPropLoader)?.ViewModel;
		var model = viewModel ?? name[$"mount://{mount.Ident}/".Length..^extension.Length];
		var weapons = (mount.GetWeaponData( model ) ?? []).OfType<ScriptWeapon>()
			.Where( weapon => model.Equals( viewModel is null ? weapon.WorldModel : weapon.ViewModel, StringComparison.OrdinalIgnoreCase )
				&& mount.GetByPath( Prefab( weapon ) ) is not null );
		// Where nothing on the model tells two weapons apart, take the rifle rather than the launcher under it, and then the plain weapon,
		// which has the shorter name.
		return weapons.OrderBy( weapon => Difference( look, weapon ) )
			.ThenBy( weapon => weapon.WeaponType?.ToLowerInvariant() is "grenadelauncher" or "riflegrenade" )
			.ThenBy( weapon => weapon.ClassName.Length )
			.ThenBy( weapon => weapon.ClassName, StringComparer.Ordinal )
			.FirstOrDefault();
	}

	/// <summary>
	/// How much a model differs from the look a weapon gives it, 0 for not at all. A scope or a grenade says more about which weapon it is
	/// than a magazine or a bipod does.
	/// </summary>
	static int Difference( ModelRenderer look, ScriptWeapon weapon )
	{
		var parts = look.Model.Parts.All.Where( part => look.GetBodyGroup( part.Index ) != weapon.Parts.GetValueOrDefault( part.Name ) );
		return parts.Sum( part => part.Name switch
		{
			SkinPart => 0,
			"magazine" => 1,
			"bipod" => 2,
			_ => 4
		} ) + (Skin( look ) == weapon.Skin ? 0 : 4);
	}

	/// <summary>The part of the smoke grenades' models that has one mesh for each skin of the first mesh.</summary>
	const string SkinPart = "body";

	/// <summary>The number of the skin a model shows.</summary>
	static int Skin( ModelRenderer look )
	{
		const string prefix = "Skin ";
		if ( look.MaterialGroup is { } group && group.StartsWith( prefix, StringComparison.Ordinal )
			&& int.TryParse( group.AsSpan( prefix.Length ), out var skin ) ) return skin;
		return look.Model.Parts.Get( SkinPart ) is { } part ? look.GetBodyGroup( part.Index ) : 0;
	}
}

/// <summary>
/// Adds <see cref="LiveWeapon"/> to the weapon models that players spawn. Every game mode announces its spawns in its own way, so this
/// looks for props with the "removable" tag, which marks what a player may remove and which the props of maps don't have.
/// </summary>
public sealed class LiveWeapons : GameObjectSystem<LiveWeapons>
{
	TimeUntil _nextLook;

	public LiveWeapons( Scene scene ) : base( scene ) => Listen( Stage.StartFixedUpdate, 0, Offer, nameof( LiveWeapons ) );

	void Offer()
	{
		if ( !_nextLook || !Networking.IsHost || Sandbox.Mounting.Directory.Get( "mcv" ) is not { IsMounted: true } ) return;
		_nextLook = 0.25f;
		foreach ( var prop in Scene.GetAll<Prop>().ToArray() )
		{
			if ( !prop.Tags.Has( "removable" ) || MountContent.Of( prop.Model ) != "mcv" ) continue;
			if ( prop.GetComponent<LiveWeapon>( true ).IsValid() ) continue;
			if ( prop.GetComponent<ModelRenderer>() is not { } look || LiveWeapon.Find( look ) is null ) continue;
			var setting = prop.AddComponent<LiveWeapon>();
			if ( prop.Network.Active ) prop.Network.Refresh( setting );
		}
	}
}
