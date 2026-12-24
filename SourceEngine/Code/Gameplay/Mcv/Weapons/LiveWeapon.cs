using System;

namespace Source1.Mcv;

/// <summary>
/// The setting on a spawned weapon model that makes it more than a prop. While it is on, the prop is taken the way a dropped weapon
/// is, and whoever takes it gets the weapon it shows.
/// </summary>
[Title( "Live Weapon" )]
[Category( "Source 1" )]
[Icon( "pan_tool" )]
public sealed class LiveWeapon : Component, Component.IPressable
{
	/// <summary>Can be picked up as a real weapon, by walking over it or pressing use. Off, it is only a prop.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost )] public bool Live { get; set; }

	const float SweepInterval = 0.25f;
	/// <summary>How long a refused prop waits before it offers itself to anyone near again.</summary>
	const float RefusedInterval = 2;
	TimeUntil _nextSweep;

	/// <summary>The prefab of the weapon this prop shows, null when it shows none.</summary>
	string WeaponPath => GetComponent<ModelRenderer>() is { } look ? Find( look ) : null;

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || !_nextSweep ) return;
		_nextSweep = SweepInterval;
		Weigh();
		if ( !Live ) return;
		foreach ( var inventory in Scene.GetAll<BaseInventoryComponent>().ToArray() )
			if ( inventory.PickupMode == BaseInventoryComponent.PickupBehaviour.Touch && Touches( inventory ) && Give( inventory ) is not null ) return;
	}

	(Model Model, string Skin, ulong Parts) _weighed;

	/// <summary>Other parts or another skin can make it another weapon.</summary>
	void Weigh()
	{
		if ( GetComponent<ModelRenderer>() is not { } look || (look.Model, look.MaterialGroup, look.BodyGroups) is var shown && shown == _weighed ) return;
		_weighed = shown;
		var weight = GetComponent<WeaponWeight>( true );
		var isNew = !weight.IsValid();
		if ( isNew ) weight = AddComponent<WeaponWeight>();
		weight.Real = Shown( look )?.Mass ?? 0;
		if ( isNew && Network.Active ) Network.Refresh( weight );
	}

	/// <summary>Inventories sweep for items with this same sphere, and a prop isn't one.</summary>
	bool Touches( BaseInventoryComponent inventory )
	{
		var reach = new Sphere( inventory.WorldPosition, inventory.PickupRadius );
		return GameObject.GetBounds().ClosestPoint( reach.Center ).Distance( reach.Center ) <= reach.Radius
			&& Scene.FindInPhysics( reach ).Any( found => found.GetComponentInParent<LiveWeapon>() == this );
	}

	/// <summary>
	/// Puts the weapon in the world and has the inventory pick it up, so that it decides as it does for any other. Returns the weapon, or the pair
	/// that it became one of. It is gone already if the inventory had one and only took its rounds. Null leaves the prop where it is.
	/// </summary>
	BaseCombatWeapon Give( BaseInventoryComponent inventory )
	{
		if ( GameObject.IsDestroyed || WeaponPath is not { } path || !HasUse( inventory, path ) || GameObject.GetPrefab( path ) is not { } prefab ) return null;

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

	/// <summary>An inventory has one of each weapon, and takes another for its rounds, or to make a pair of the two.</summary>
	static bool HasUse( BaseInventoryComponent inventory, string path )
	{
		if ( inventory.Items.OfType<BaseCombatWeapon>().FirstOrDefault( item => item.GameObject.PrefabInstanceSource == path ) is not { } held ) return true;
		return Firearm.PartnerFor( inventory, path ) is not null || held.UsesAmmo && (HasRoom( held.PrimaryAmmoType ) || HasRoom( held.SecondaryAmmoType ));
		bool HasRoom( BaseAmmoResource ammo ) => ammo is not null && inventory.GetAmmo( ammo ) < ammo.MaxReserve;
	}

	BaseInventoryComponent InventoryOf( Component source )
	{
		if ( !Live || source?.GetComponentInParent<BaseInventoryComponent>( true ) is not { PickupMode: not BaseInventoryComponent.PickupBehaviour.None } inventory ) return null;
		return WeaponPath is { } path && HasUse( inventory, path ) ? inventory : null;
	}

	// Off, use still carries the prop about.
	bool IPressable.CanPress( IPressable.Event e ) => InventoryOf( e.Source ) is not null;

	IPressable.Tooltip? IPressable.GetTooltip( IPressable.Event e ) => InventoryOf( e.Source ) is null ? null
		: new IPressable.Tooltip( GameObject.GetPrefab( WeaponPath )?.GetComponent<BaseCombatWeapon>( true )?.DisplayName, "touch_app", "Pick up" );

	bool IPressable.Press( IPressable.Event e )
	{
		Take( e.Source.GameObject );
		return true;
	}

	[Rpc.Host]
	void Take( GameObject source )
	{
		var player = source?.Root.GetComponent<PlayerController>();
		if ( !player.IsValid() || (Rpc.Caller is not null && player.Network.Owner != Rpc.Caller) || InventoryOf( player ) is not { } inventory ) return;
		var eye = player.EyeTransform.Position;
		if ( eye.Distance( GameObject.GetBounds().ClosestPoint( eye ) ) > player.ReachLength ) return;
		// Asking for it puts it in hand. Walking over it only does when it's better than what's held.
		if ( Give( inventory ) is { } weapon && weapon.IsValid() && weapon.Inventory == inventory ) inventory.Switch( weapon );
	}

	/// <summary>The prefab of the weapon a model stands for as it is dressed.</summary>
	internal static string Find( ModelRenderer look ) => Shown( look ) is { } weapon ? Prefab( weapon ) : null;

	static string Prefab( ScriptWeapon weapon ) => $"mount://{Rounds.Mount}/entities/weapons/{weapon.ClassName["weapon_".Length..]}.prefab";

	/// <summary>The weapon a model stands for as it is dressed. Several can share one model with other parts or another skin.</summary>
	static ScriptWeapon Shown( ModelRenderer look )
	{
		const string extension = ".vmdl";
		if ( look.Model?.ResourcePath is not { } name || !name.EndsWith( extension, StringComparison.OrdinalIgnoreCase )
			|| Sandbox.Mounting.Directory.Get( MountContent.Of( name ) ) is not MilitaryConflictVietnam mount ) return null;

		// A viewmodel is a prop under a name of its own.
		var view = (mount.GetByPath( name ) as ViewModelPropLoader)?.ViewModel;
		var model = view ?? name[$"mount://{mount.Ident}/".Length..^extension.Length];
		var weapons = (mount.GetWeaponData( model ) ?? []).OfType<ScriptWeapon>()
			.Where( weapon => model.Equals( view is null ? weapon.WorldModel : weapon.ViewModel, StringComparison.OrdinalIgnoreCase ) && mount.GetByPath( Prefab( weapon ) ) is not null );
		// Where nothing on the model tells two apart, it's the rifle rather than the launcher under it, and the plain one, which has the shorter name.
		return weapons.OrderBy( weapon => Difference( look, weapon ) ).ThenBy( weapon => weapon.WeaponType?.ToLowerInvariant() is "grenadelauncher" or "riflegrenade" )
			.ThenBy( weapon => weapon.ClassName.Length ).ThenBy( weapon => weapon.ClassName, StringComparer.Ordinal ).FirstOrDefault();
	}

	/// <summary>How far a model is from the way a weapon wears it. A scope or a grenade makes it another weapon sooner than a magazine does.</summary>
	static int Difference( ModelRenderer look, ScriptWeapon weapon ) =>
		look.Model.Parts.All.Where( part => look.GetBodyGroup( part.Index ) != weapon.Parts.GetValueOrDefault( part.Name ) )
			.Sum( part => part.Name switch { SkinPart => 0, "magazine" => 1, "bipod" => 2, _ => 4 } ) + (Skin( look ) == weapon.Skin ? 0 : 4);

	/// <summary>The smoke grenades' part, with a mesh for each skin of the first.</summary>
	const string SkinPart = "body";

	static int Skin( ModelRenderer look )
	{
		const string prefix = "Skin ";
		return look.MaterialGroup is { } group && group.StartsWith( prefix, StringComparison.Ordinal ) && int.TryParse( group.AsSpan( prefix.Length ), out var skin ) ? skin
			: look.Model.Parts.Get( SkinPart ) is { } part ? look.GetBodyGroup( part.Index ) : 0;
	}
}

/// <summary>
/// Gives the setting to the weapon models players spawn. Games announce their spawns in their own ways, so this looks for props with the tag
/// that marks what a player may remove, which maps' own props don't have.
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
			if ( !prop.Tags.Has( "removable" ) || MountContent.Of( prop.Model ) != "mcv" || prop.GetComponent<LiveWeapon>( true ).IsValid() ) continue;
			if ( prop.GetComponent<ModelRenderer>() is not { } look || LiveWeapon.Find( look ) is null ) continue;
			var setting = prop.AddComponent<LiveWeapon>();
			if ( prop.Network.Active ) prop.Network.Refresh( setting );
		}
	}
}
