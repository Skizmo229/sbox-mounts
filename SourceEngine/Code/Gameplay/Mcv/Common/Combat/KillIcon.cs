namespace Source1.Mcv;

/// <summary>
/// The picture that a kill notice shows for something that kills but isn't a weapon itself: a thrown grenade, a shell, a fire. The Sandbox
/// game takes the picture of an inventory item in the killing object, so this is an item that nobody can pick up. It only looks on the
/// host.
/// </summary>
[Hide]
public sealed class KillIcon : BaseInventoryItem
{
	// The game's pictures for deaths that don't come from a weapon in somebody's hands.
	internal const string Flame = "weapon_entityflame";
	internal const string Artillery = "weapon_binoculars_artillery";
	internal const string Barrage = "weapon_binoculars_barrage";
	internal const string Napalm = "weapon_binoculars_napalm";
	internal const string Phosphorus = "weapon_binoculars_phosphorus";

	protected override bool OnCanPickup( BaseInventoryComponent inventory ) => false;

	internal static void Attach( GameObject target, BaseCombatWeapon weapon )
	{
		if ( weapon.IsValid() ) AttachTexture( target, weapon.DisplayIcon );
	}

	/// <param name="name">The name of one of the game's pictures.</param>
	internal static void Attach( GameObject target, string name ) => AttachTexture( target, FindTexture( name ) );

	internal static void Copy( GameObject from, GameObject to ) =>
		AttachTexture( to, from.GetComponentInChildren<KillIcon>()?.DisplayIcon );

	/// <summary>
	/// An object to name as the weapon in damage that no object does, such as fire. Null if there is no such picture, and except on the
	/// host.
	/// </summary>
	internal static GameObject GetDamageSource( Scene scene, string name )
	{
		if ( !Networking.IsHost || FindTexture( name ) is not { } picture ) return null;
		var existing = scene.GetAllComponents<KillIcon>()
			.FirstOrDefault( icon => icon.GameObject.Parent == scene && icon.DisplayIcon == picture );
		return existing is not null ? existing.GameObject : Create( scene, picture );
	}

	/// <summary>
	/// Loads pictures for later kill notices, on every machine: the host only sends a picture's number, and a machine that hasn't loaded it
	/// shows a skull. A weapon's picture is loaded when it is first seen.
	/// </summary>
	internal static void Preload( params string[] names )
	{
		foreach ( var name in names ) FindTexture( name );
	}

	static Texture FindTexture( string name ) =>
		name is null || Application.IsDedicatedServer ? null : EquipmentIcons.Current?.Find( name );

	static void AttachTexture( GameObject target, Texture picture )
	{
		if ( Networking.IsHost && target.IsValid() && picture is not null ) Create( target, picture );
	}

	static GameObject Create( GameObject parent, Texture picture )
	{
		var go = new GameObject( parent, true, "kill icon" ) { NetworkMode = NetworkMode.Never };
		go.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.Hidden;
		go.AddComponent<KillIcon>().DisplayIcon = picture;
		return go;
	}
}
