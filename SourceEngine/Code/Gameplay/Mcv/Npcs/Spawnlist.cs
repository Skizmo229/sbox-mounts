using System.Text.Json.Nodes;
using Sandbox.Mounting;

namespace Source1.Mcv;

/// <summary>
/// Puts a list of MCV's soldiers, zombies and animals in the Sandbox game's spawn menu. It's made here and not a file, as s&amp;box looks through
/// the files of an installed mount before it has the code of the game that knows what a spawnlist is, and skips it.
/// </summary>
public sealed class Spawnlist : GameObjectSystem<Spawnlist>
{
	internal const string Folder = "spawnlists";

	/// <summary>Each part of the list, with the name and the prefab of what is in it.</summary>
	static readonly (string Title, (string Name, string Prefab)[] Npcs)[] Sections =
	[
		("US", [("Assault", "us_assault"), ("Engineer", "us_engineer"), ("Gunner", "us_gunner"), ("Medic", "us_medic"), ("Radioman", "us_radioman"), ("Sniper", "us_sniper")]),
		("VC", [("Assault", "vc_assault"), ("Engineer", "vc_engineer"), ("Gunner", "vc_gunner"), ("Medic", "vc_medic"), ("Radioman", "vc_radioman"), ("Sniper", "vc_sniper")]),
		("WW2", [("American", "ww2_us"), ("German", "ww2_ger"), ("Soviet", "ww2_sov")]),
		("Zombies",
		[
			("Horde", "zombie_horde"), ("Armor", "zombie_armor"), ("Punji", "zombie_punji"), ("Gunner", "zombie_gunner"), ("Havoc", "zombie_havoc"), ("Bloat", "zombie_bloat"),
			("Orange", "zombie_orange"), ("Napalm", "zombie_napalm"), ("Kamikaze", "zombie_kamikaze"), ("Slasher", "zombie_slasher"), ("Screamer", "zombie_screamer"),
			("Hound", "zombie_hound"), ("Burning Hound", "zombie_hound_burning"), ("Buffalo", "zombie_buffalo"), ("Rat", "zombie_rat"), ("Elephant", "zombie_elephant")
		]),
		("Animals", [("Chicken", "animal_chicken"), ("Rooster", "animal_rooster"), ("Water Buffalo", "animal_buffalo"), ("Rat", "animal_rat"), ("Fish", "animal_fish")])
	];

	bool _isThere;

	public Spawnlist( Scene scene ) : base( scene )
	{
		Offer();
		Listen( Stage.StartUpdate, 0, Offer, nameof( Spawnlist ) );
	}

	void Offer()
	{
		// Only the Sandbox game has these. Its code is new each time that it's started, and a list from before goes by the old one.
		if ( _isThere || Application.IsDedicatedServer || Game.TypeLibrary.GetType( "SpawnlistResource" ) is not { } type || Sandbox.Mounting.Directory.Get( "mcv" ) is not { IsMounted: true } ) return;
		_isThere = true;
		GameResource.Load<GameResource>( $"mount://mcv/{Folder}/{type.TargetType.GetHashCode():x}.spawn" );
	}

	/// <summary>Null when a game is running that has no spawnlists.</summary>
	internal static GameResource Make()
	{
		var list = Game.TypeLibrary.GetType( "SpawnlistResource" )?.Create<GameResource>();
		list?.LoadFromJson( Write().ToJsonString() );
		return list;
	}

	static JsonObject Write()
	{
		var items = new JsonArray();
		foreach ( var (title, npcs) in Sections )
		{
			items.Add( new JsonObject { ["Kind"] = "Title", ["Title"] = title } );
			foreach ( var (name, prefab) in npcs )
				items.Add( new JsonObject { ["Kind"] = "Item", ["Ident"] = $"mountprefab:mount://mcv/entities/npcs/{prefab}.prefab", ["Title"] = name } );
		}
		return new()
		{
			["Title"] = "Military Conflict: Vietnam NPCs", ["Description"] = "MCV's soldiers, zombies and animals, by side", ["Icon"] = "military_tech",
			["RequiredMount"] = "mcv", ["Order"] = 40, ["Items"] = items
		};
	}
}

/// <summary>Has nothing itself, but makes the spawnlist for whoever asks for one in it.</summary>
internal sealed class SpawnlistFolder : ResourceLoader<SourceGameMount>
{
	protected override object Load() => "";

	protected override ResourceLoader ResolveChild( string name, out ResourceType type )
	{
		type = ResourceType.GameResource;
		return name.EndsWith( ".spawn", System.StringComparison.OrdinalIgnoreCase ) ? new SpawnlistLoader() : null;
	}

	sealed class SpawnlistLoader : ResourceLoader<SourceGameMount>
	{
		protected override object Load() => Spawnlist.Make();
	}
}
