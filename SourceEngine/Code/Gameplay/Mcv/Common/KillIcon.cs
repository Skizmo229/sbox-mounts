namespace Source1.Mcv;

/// <summary>
/// The picture that a kill notice shows for something that kills people but isn't a weapon itself: a thrown grenade, a shell, a fire. The
/// Sandbox game looks for an inventory item in the killing object and takes that item's picture, so this is an item that nobody can pick
/// up. The game only looks on the host.
/// </summary>
[Hide]
public sealed class KillIcon : BaseInventoryItem
{
	/// <summary>The names of the game's pictures for deaths that don't come from a weapon in somebody's hands.</summary>
	internal const string Flame = "weapon_entityflame", Artillery = "weapon_binoculars_artillery", Barrage = "weapon_binoculars_barrage",
		Napalm = "weapon_binoculars_napalm", Phosphorus = "weapon_binoculars_phosphorus";

	protected override bool OnCanPickup( BaseInventoryComponent inventory ) => false;

	/// <summary>Gives an object the picture of the weapon that it came from.</summary>
	internal static void Give( GameObject thing, BaseCombatWeapon weapon )
	{
		if ( weapon.IsValid() ) Hang( thing, weapon.DisplayIcon );
	}

	/// <summary>Gives an object one of the game's pictures, by the picture's name.</summary>
	internal static void Give( GameObject thing, string name ) => Hang( thing, Picture( name ) );

	/// <summary>Gives an object the same picture as another one.</summary>
	internal static void Pass( GameObject from, GameObject to ) => Hang( to, from.GetComponentInChildren<KillIcon>()?.DisplayIcon );

	/// <summary>
	/// An object with one of the game's pictures, to name as the weapon in damage that comes from no object of its own, such as fire. Null
	/// if the game has no such picture, or on a machine that isn't the host.
	/// </summary>
	internal static GameObject Named( Scene scene, string name )
	{
		if ( !Networking.IsHost || Picture( name ) is not { } picture ) return null;
		var made = scene.GetAllComponents<KillIcon>()
			.FirstOrDefault( icon => icon.GameObject.Parent == scene && icon.DisplayIcon == picture );
		return made is not null ? made.GameObject : Make( scene, picture );
	}

	/// <summary>
	/// Loads pictures before a kill notice shows them. This has to run on every machine: the host only sends the picture's number with a
	/// notice, and a machine that hasn't loaded the picture shows a skull. Machines load a weapon's picture when they first see the weapon,
	/// so this is for everything else.
	/// </summary>
	internal static void Ready( params string[] names )
	{
		foreach ( var name in names ) Picture( name );
	}

	static Texture Picture( string name ) => name is null || Application.IsDedicatedServer ? null : Pictures.Current?.Of( name );

	static void Hang( GameObject thing, Texture picture )
	{
		if ( Networking.IsHost && thing.IsValid() && picture is not null ) Make( thing, picture );
	}

	static GameObject Make( GameObject parent, Texture picture )
	{
		var go = new GameObject( parent, true, "kill icon" ) { NetworkMode = NetworkMode.Never };
		go.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.Hidden;
		go.AddComponent<KillIcon>().DisplayIcon = picture;
		return go;
	}
}
