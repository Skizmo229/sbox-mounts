using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>
/// Shows the names under this mount's icons in the Sandbox game's spawn menu. On its pages for mounted games and spawnlists, the menu only
/// shows the name of the icon that the mouse is on. Its own entities have a style with all names shown, which this uses.
/// </summary>
public sealed class SpawnMenuNames : GameObjectSystem<SpawnMenuNames>
{
	[Title( "Names In The Spawn Menu" ), Group( "Military Conflict: Vietnam" )]
	[ConVar( "mcv_menu_names", ConVarFlags.Saved,
		Help = "Show the names under Military Conflict: Vietnam's icons in the spawn menu. Off shows a name only while you point at its icon." )]
	public static bool Shows { get; set; } = true;

	/// <summary>The class of a grid whose icons have their names under them, in the menu's own style sheet.</summary>
	const string Style = "labeled-grid";
	/// <summary>Seconds between looks at the menu while it is open.</summary>
	const float Interval = 0.1f;

	RealTimeUntil _nextLook;

	public SpawnMenuNames( Scene scene ) : base( scene ) => Listen( Stage.StartUpdate, 0, Look, nameof( SpawnMenuNames ) );

	void Look()
	{
		if ( !_nextLook || Application.IsDedicatedServer ) return;
		_nextLook = Interval;
		if ( Game.TypeLibrary.GetType( "SpawnMenuHost" ) is not { } type ) return;
		if ( type.Properties.FirstOrDefault( property => property.Name == "IsOpen" )?.GetValue( null ) is not true ) return;

		var menu = Scene.GetAllComponents<PanelComponent>().FirstOrDefault( panel => panel.GetType() == type.TargetType )?.Panel;
		if ( !menu.IsValid() ) return;
		foreach ( var page in menu.Descendants.Where( IsOurs ).ToArray() )
		{
			if ( page.Descendants.FirstOrDefault( panel => panel.GetType().Name.Contains( "VirtualGrid" ) ) is not { } grid ) continue;
			grid.SetClass( Style, Shows );
			foreach ( var name in grid.Descendants.Where( panel => panel.HasClass( "title" ) ) ) Wrap( name );
		}
	}

	/// <summary>
	/// Lets a long name go on in a second line, over the bottom of the picture. The menu's own style cuts it off after one line.
	/// </summary>
	static void Wrap( Panel name )
	{
		if ( name.Style.WhiteSpace == WhiteSpace.Normal == Shows ) return;
		name.Style.WhiteSpace = Shows ? WhiteSpace.Normal : null;
		name.Style.Height = Shows ? Length.Auto : null;
		name.Style.TextOverflow = Shows ? TextOverflow.None : null;
		name.Style.Dirty();
	}

	/// <summary>
	/// Whether a panel is an open page of this mount: its models, entities, NPCs or weapons, or a spawnlist that needs this mount. An
	/// addon's spawnlist does too, if it says so.
	/// </summary>
	static bool IsOurs( Panel panel )
	{
		var name = panel.GetType().Name;
		if ( name is not ("SpawnlistView" or "MountedEntityList" or "MountContent") || !panel.IsVisible ) return false;
		if ( name != "SpawnlistView" ) return Game.TypeLibrary.GetPropertyValue( panel, "Ident" ) is "mcv";
		return Game.TypeLibrary.GetPropertyValue( panel, "Resource" ) is GameResource list
			&& Game.TypeLibrary.GetPropertyValue( list, "RequiredMount" ) is "mcv";
	}
}
