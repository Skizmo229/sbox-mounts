using System.Text.Json.Nodes;
using Sandbox.Mounting;

namespace Source1.Mcv;

/// <summary>
/// Puts lists of what this mount has in the Sandbox game's spawn menu, under Your Spawnlists: one list with everything, and under it one
/// for each <see cref="SpawnPage"/>. The lists are made here and aren't files: s&amp;box looks through the files of an installed mount
/// before it has the code of the game, which knows what a spawnlist is, and would skip them.
/// </summary>
public sealed class Spawnlist : GameObjectSystem<Spawnlist>
{
	internal const string Folder = "spawnlists";
	/// <summary>The name of the list that has everything.</summary>
	const string Whole = "all";

	/// <summary>Whether the lists have been registered with the game that is running.</summary>
	bool _isThere;

	public Spawnlist( Scene scene ) : base( scene )
	{
		Offer();
		Listen( Stage.StartUpdate, 0, Offer, nameof( Spawnlist ) );
	}

	/// <summary>
	/// Registers the lists with the game that is running, once the mount is there. Until then it tries again every frame.
	/// </summary>
	void Offer()
	{
		// Only the Sandbox game has spawnlists.
		if ( _isThere || Application.IsDedicatedServer || Game.TypeLibrary.GetType( "SpawnlistResource" ) is null ) return;
		if ( Sandbox.Mounting.Directory.Get( "mcv" ) is not MilitaryConflictVietnam { IsMounted: true } mount ) return;
		_isThere = true;
		Load( Whole );
		foreach ( var page in mount.SpawnPages() ) Load( page.Name );
	}

	/// <summary>
	/// Loads a list, which registers it. The Sandbox game's code is loaded anew each time that it's started, and a list from an earlier
	/// time is of the old code's type. So the path has a number of the type in it.
	/// </summary>
	static GameResource Load( string name )
	{
		var type = Game.TypeLibrary.GetType( "SpawnlistResource" ).TargetType;
		return GameResource.Load<GameResource>( $"mount://mcv/{Folder}/{name}.{type.GetHashCode():x}.spawn" );
	}

	/// <summary>Makes a list, or null if the game that is running has no spawnlists or the mount has no such page.</summary>
	/// <param name="mount">The mount.</param>
	/// <param name="name">The name of a page, or of the list that has everything.</param>
	internal static GameResource Make( MilitaryConflictVietnam mount, string name )
	{
		if ( Game.TypeLibrary.GetType( "SpawnlistResource" ) is not { } type ) return null;
		var pages = mount.SpawnPages();
		var index = pages.FindIndex( page => page.Name == name );
		if ( index < 0 && name != Whole ) return null;

		var list = type.Create<GameResource>();
		list.LoadFromJson( (index < 0 ? WriteWhole( pages ) : Write( pages[index], index )).ToJsonString() );
		if ( index >= 0 ) Game.TypeLibrary.SetProperty( list, "Parent", Load( Whole ) );
		return list;
	}

	/// <summary>
	/// The list with everything. Its headings have the names of the pages in them too, except for a page whose only heading is its name.
	/// </summary>
	static JsonObject WriteWhole( List<SpawnPage> pages )
	{
		var sections = pages.SelectMany( page => page.Sections
			.Select( section => section.Title == page.Title ? section : section with { Title = $"{page.Title}: {section.Title}" } ) );
		var whole = new SpawnPage( Whole, "Military Conflict: Vietnam", "Everything that this mount has to spawn", "military_tech",
			[.. sections] );
		return Write( whole, order: 40 );
	}

	/// <summary>A list in the form of the Sandbox game's own spawnlist files.</summary>
	/// <param name="page">What is in the list.</param>
	/// <param name="order">The menu sorts lists by this number.</param>
	static JsonObject Write( SpawnPage page, int order )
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

/// <summary>The mount's folder of spawnlists. It has no files, and makes the list for whoever asks for a file in it.</summary>
internal sealed class SpawnlistFolder : ResourceLoader<SourceGameMount>
{
	protected override object Load() => "";

	protected override ResourceLoader ResolveChild( string name, out ResourceType type )
	{
		type = ResourceType.GameResource;
		// The first part of the name says which list it is (Spawnlist.Load).
		return name.EndsWith( ".spawn", System.StringComparison.OrdinalIgnoreCase ) ? new SpawnlistLoader( name.Split( '.' )[0] ) : null;
	}

	sealed class SpawnlistLoader( string list ) : ResourceLoader<SourceGameMount>
	{
		protected override object Load() => Spawnlist.Make( Host as MilitaryConflictVietnam, list );
	}
}
