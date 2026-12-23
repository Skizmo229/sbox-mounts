namespace Source1.Mcv;

/// <summary>
/// What a kill notice shows for something that hurts people and isn't a weapon itself: a grenade once it's thrown, a shell, a fire. The Sandbox
/// game asks an item in the thing for its picture, so this is one that nobody can pick up. It asks on the host only.
/// </summary>
[Hide]
public sealed class KillIcon : BaseInventoryItem
{
	/// <summary>The game's own names of its pictures, for what no weapon in hand has done.</summary>
	internal const string Flame = "weapon_entityflame", Artillery = "weapon_binoculars_artillery", Barrage = "weapon_binoculars_barrage",
		Napalm = "weapon_binoculars_napalm", Phosphorus = "weapon_binoculars_phosphorus";

	protected override bool OnCanPickup( BaseInventoryComponent inventory ) => false;

	/// <summary>Gives a thing the picture of the weapon that it came from.</summary>
	internal static void Give( GameObject thing, BaseCombatWeapon weapon )
	{
		if ( weapon.IsValid() ) Hang( thing, weapon.DisplayIcon );
	}

	/// <summary>Gives a thing one of the game's pictures.</summary>
	internal static void Give( GameObject thing, string name ) => Hang( thing, Picture( name ) );

	/// <summary>Gives a thing the picture that another has.</summary>
	internal static void Pass( GameObject from, GameObject to ) => Hang( to, from.GetComponentInChildren<KillIcon>()?.DisplayIcon );

	/// <summary>Something to name as the weapon that did it, for what has no object of its own. Null if the game has no such picture.</summary>
	internal static GameObject Named( Scene scene, string name )
	{
		if ( !Networking.IsHost || Picture( name ) is not { } picture ) return null;
		if ( scene.GetAllComponents<KillIcon>().FirstOrDefault( icon => icon.GameObject.Parent == scene && icon.DisplayIcon == picture ) is { } made ) return made.GameObject;
		return Make( scene, picture );
	}

	/// <summary>
	/// Makes one of the game's pictures before anything shows it. A notice only sends other machines the picture's number, and there it's a skull
	/// if they haven't made it yet. They make a weapon's when they first see the weapon, so this is for all else, on every machine.
	/// </summary>
	internal static void Ready( params string[] names )
	{
		foreach ( var name in names ) Picture( name );
	}

	static Texture Picture( string name ) => name is null || Application.IsDedicatedServer ? null : WeaponOptions.Facts?.Icon( name );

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
