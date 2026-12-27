using System.Text.Json.Nodes;
using Sandbox.Mounting;

namespace Source1.Mcv;

/// <summary>
/// Puts lists of what this mount has in the Sandbox game's spawn menu, under Your Spawnlists: one with everything, and under it one for
/// each <see cref="SpawnPage"/>. They are made in code. As files, s&amp;box would skip them, because it looks through the files of an
/// installed mount before it has the code of the game, which knows what a spawnlist is.
/// </summary>
public sealed class SpawnlistSystem : GameObjectSystem<SpawnlistSystem>
{
	internal const string Folder = "spawnlists";
	/// <summary>The list with everything.</summary>
	const string CombinedList = "all";

	bool _isRegistered;

	public SpawnlistSystem( Scene scene ) : base( scene )
	{
		TryRegister();
		Listen( Stage.StartUpdate, 0, TryRegister, nameof( SpawnlistSystem ) );
	}

	/// <summary>Runs every frame until the mount is there.</summary>
	void TryRegister()
	{
		// Only the Sandbox game has spawnlists.
		if ( _isRegistered || Application.IsDedicatedServer || Game.TypeLibrary.GetType( "SpawnlistResource" ) is null ) return;
		if ( MilitaryConflictVietnam.Mounted is not { } mount ) return;
		_isRegistered = true;
		Load( CombinedList );
		foreach ( var page in mount.BuildSpawnPages() ) Load( page.Name );
	}

	/// <summary>
	/// Loads a list, which registers it. Every start of the Sandbox game loads its code anew, and a list from before is of the old code's
	/// type. So the path contains the type's hash code.
	/// </summary>
	static GameResource Load( string name )
	{
		var type = Game.TypeLibrary.GetType( "SpawnlistResource" ).TargetType;
		return GameResource.Load<GameResource>( $"mount://mcv/{Folder}/{name}.{type.GetHashCode():x}.spawn" );
	}

	/// <summary>Makes a list. Null if the running game has no spawnlists, or the mount has no page of this name.</summary>
	internal static GameResource Create( MilitaryConflictVietnam mount, string name )
	{
		if ( Game.TypeLibrary.GetType( "SpawnlistResource" ) is not { } type ) return null;
		var pages = mount.BuildSpawnPages();
		var index = pages.FindIndex( page => page.Name == name );
		if ( index < 0 && name != CombinedList ) return null;

		var list = type.Create<GameResource>();
		list.LoadFromJson( (index < 0 ? WriteCombinedList( pages ) : WriteList( pages[index], index )).ToJsonString() );
		if ( index >= 0 ) Game.TypeLibrary.SetProperty( list, "Parent", Load( CombinedList ) );
		return list;
	}

	/// <summary>Its headings start with the names of their pages, except for a page whose only heading is its name.</summary>
	static JsonObject WriteCombinedList( List<SpawnPage> pages )
	{
		var sections = pages.SelectMany( page => page.Sections
			.Select( section => section.Title == page.Title ? section : section with { Title = $"{page.Title}: {section.Title}" } ) );
		var combined = new SpawnPage(
			CombinedList, "Military Conflict: Vietnam", "Everything that this mount has to spawn", "military_tech", [.. sections] );
		return WriteList( combined, order: 40 );
	}

	/// <summary>Writes a list in the form of the Sandbox game's own spawnlist files.</summary>
	/// <param name="order">The menu sorts lists by this number.</param>
	static JsonObject WriteList( SpawnPage page, int order )
	{
		var items = new JsonArray();
		foreach ( var section in page.Sections )
		{
			items.Add( new JsonObject { ["Kind"] = "Title", ["Title"] = section.Title } );
			foreach ( var item in section.Items )
				items.Add( new JsonObject { ["Kind"] = "Item", ["Ident"] = $"mountprefab:{item.Path}", ["Title"] = item.Title } );
		}
		return new()
		{
			["Title"] = page.Title,
			["Description"] = page.Description,
			["Icon"] = page.Icon,
			["RequiredMount"] = "mcv",
			["Order"] = order,
			["Items"] = items
		};
	}
}

/// <summary>The mount's folder of spawnlists. It has no files, but makes a list for whoever asks for one.</summary>
internal sealed class SpawnlistFolder : ResourceLoader<SourceGameMount>
{
	protected override object Load() => "";

	protected override ResourceLoader ResolveChild( string name, out ResourceType type )
	{
		type = ResourceType.GameResource;
		// The name is that of SpawnlistSystem.Load: the list, then a hash code.
		return name.EndsWith( ".spawn", System.StringComparison.OrdinalIgnoreCase ) ? new SpawnlistLoader( name.Split( '.' )[0] ) : null;
	}

	sealed class SpawnlistLoader( string list ) : ResourceLoader<SourceGameMount>
	{
		protected override object Load() => SpawnlistSystem.Create( Host as MilitaryConflictVietnam, list );
	}
}
