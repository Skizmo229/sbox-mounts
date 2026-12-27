using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>
/// Shows the names under this mount's icons in the Sandbox game's spawn menu. For mounted games and spawnlists, the menu only shows the
/// name of the icon under the mouse. Its own entities have a style with all names shown, which this uses.
/// </summary>
public sealed class SpawnMenuNames : GameObjectSystem<SpawnMenuNames>
{
	[Title( "Names In The Spawn Menu" ), Group( "Military Conflict: Vietnam" )]
	[ConVar( "mcv_menu_names", ConVarFlags.Saved,
		Help = "Show the names under Military Conflict: Vietnam's icons in the spawn menu. "
			+ "Off shows a name only while you point at its icon." )]
	public static bool ShowNames { get; set; } = true;

	/// <summary>In the menu's own style sheet: names under the icons.</summary>
	const string LabeledGridClass = "labeled-grid";
	const float CheckInterval = 0.1f;

	RealTimeUntil _nextCheck;

	public SpawnMenuNames( Scene scene ) : base( scene ) => Listen( Stage.StartUpdate, 0, UpdateMenu, nameof( SpawnMenuNames ) );

	void UpdateMenu()
	{
		if ( !_nextCheck || Application.IsDedicatedServer ) return;
		_nextCheck = CheckInterval;
		if ( Game.TypeLibrary.GetType( "SpawnMenuHost" ) is not { } type ) return;
		if ( type.Properties.FirstOrDefault( property => property.Name == "IsOpen" )?.GetValue( null ) is not true ) return;

		var menu = Scene.GetAllComponents<PanelComponent>().FirstOrDefault( panel => panel.GetType() == type.TargetType )?.Panel;
		if ( !menu.IsValid() ) return;
		foreach ( var page in menu.Descendants.Where( IsMcvPage ).ToArray() )
		{
			if ( page.Descendants.FirstOrDefault( panel => panel.GetType().Name.Contains( "VirtualGrid" ) ) is not { } grid ) continue;
			grid.SetClass( LabeledGridClass, ShowNames );
			foreach ( var name in grid.Descendants.Where( panel => panel.HasClass( "title" ) ) ) UpdateWrapping( name );
		}
	}

	/// <summary>Lets a long name go on in a second line, over the bottom of the picture. The menu's own style cuts it off.</summary>
	static void UpdateWrapping( Panel label )
	{
		if ( label.Style.WhiteSpace == WhiteSpace.Normal == ShowNames ) return;
		label.Style.WhiteSpace = ShowNames ? WhiteSpace.Normal : null;
		label.Style.Height = ShowNames ? Length.Auto : null;
		label.Style.TextOverflow = ShowNames ? TextOverflow.None : null;
		label.Style.Dirty();
	}

	/// <summary>Whether a panel is an open page of this mount, or a spawnlist that requires it, which can also be an addon's.</summary>
	static bool IsMcvPage( Panel panel )
	{
		var name = panel.GetType().Name;
		if ( name is not ("SpawnlistView" or "MountedEntityList" or "MountContent") || !panel.IsVisible ) return false;
		if ( name != "SpawnlistView" ) return Game.TypeLibrary.GetPropertyValue( panel, "Ident" ) is "mcv";
		return Game.TypeLibrary.GetPropertyValue( panel, "Resource" ) is GameResource list
			&& Game.TypeLibrary.GetPropertyValue( list, "RequiredMount" ) is "mcv";
	}
}
