using System;
using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>
/// Puts the game's own icons into the kill notices of its weapons. The Sandbox game by itself shows the weapon bar's picture, which can be
/// one of the model (see <see cref="WeaponOptions.GameIcon"/>). Notices of other games' weapons aren't touched.
/// </summary>
public sealed class KillNoticeIconSystem : GameObjectSystem<KillNoticeIconSystem>
{
	/// <summary>The game's icon for each picture that the weapon bar can show.</summary>
	static readonly Dictionary<Texture, Texture> _byPicture = new( ReferenceEqualityComparer.Instance );
	/// <summary>The same by the picture's path, for notices that come from another machine.</summary>
	static readonly Dictionary<string, Texture> _byPath = new( StringComparer.OrdinalIgnoreCase );
	/// <summary>Marks panels that are done.</summary>
	const string SwappedClass = "mcv-kill-icon";

	public KillNoticeIconSystem( Scene scene ) : base( scene ) =>
		Listen( Stage.FinishUpdate, 10, SwapNewIcons, nameof( KillNoticeIconSystem ) );

	/// <summary>Tells which icon belongs in a kill notice in place of any of a weapon's pictures.</summary>
	/// <param name="icon">
	/// The game's icon. It is registered as its own replacement too, because a notice that already shows it still has to be mirrored back.
	/// </param>
	/// <param name="pictures">What the weapon bar can show: the icon pointing left, or a picture of the model.</param>
	internal static void Register( Texture icon, params Texture[] pictures )
	{
		if ( !icon.IsValid() ) return;
		foreach ( var shown in pictures.Append( icon ) )
		{
			if ( shown is null ) continue;
			_byPicture[shown] = icon;
			if ( !string.IsNullOrEmpty( shown.ResourcePath ) ) _byPath[shown.ResourcePath] = icon;
		}
	}

	void SwapNewIcons()
	{
		if ( Application.IsDedicatedServer ) return;
		foreach ( var feed in Scene.GetAll<PanelComponent>() )
		{
			// The Sandbox game's feed. Its type is only known by name, because other games don't have it.
			if ( feed.GetType().Name != "Feed" || feed.Panel is not { } root ) continue;
			foreach ( var panel in root.Descendants )
				if ( panel.HasClass( "icon" ) && !panel.HasClass( SwappedClass ) ) SwapIcon( panel );
		}
	}

	static void SwapIcon( Panel panel )
	{
		if ( panel.Style.BackgroundImage is not { } picture || IconFor( picture ) is not { } icon ) return;
		if ( picture != icon ) panel.Style.SetBackgroundImage( icon );
		panel.Style.AspectRatio = (float)icon.Width / icon.Height;
		// The feed mirrors every icon, because the Sandbox game's own point left. This game's icons point right already.
		panel.Style.Set( "transform", "none" );
		panel.AddClass( SwappedClass );
	}

	/// <summary>Null if the picture isn't of this game.</summary>
	static Texture IconFor( Texture picture )
	{
		if ( _byPicture.TryGetValue( picture, out var icon ) ) return icon;
		if ( !string.IsNullOrEmpty( picture.ResourcePath ) && _byPath.TryGetValue( picture.ResourcePath, out icon ) ) return icon;
		// Something that isn't a weapon, such as a fire, has the game's icon from the start.
		return EquipmentIcons.IsUnmirroredIcon( picture.ResourcePath ) ? picture : null;
	}
}
