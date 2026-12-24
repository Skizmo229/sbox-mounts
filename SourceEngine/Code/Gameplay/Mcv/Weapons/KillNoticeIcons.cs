using System;
using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>
/// Has kill notices show the game's own icons of its weapons. By itself, the Sandbox game shows the picture that the weapon has in the
/// weapon bar, which is a picture of its model unless <see cref="WeaponOptions.GameIcon"/> is on. Only the pictures of this game's weapons
/// are noted here, so the kill notices of other games are left as they are.
/// </summary>
public sealed class KillNoticeIcons : GameObjectSystem<KillNoticeIcons>
{
	/// <summary>The game's icon for each picture that a weapon can have in the weapon bar, by the picture and by its path.</summary>
	static readonly Dictionary<Texture, Texture> _byPicture = new( ReferenceEqualityComparer.Instance );
	static readonly Dictionary<string, Texture> _byPath = new( StringComparer.OrdinalIgnoreCase );
	/// <summary>The class of a panel whose icon has been swapped.</summary>
	const string Done = "mcv-kill-icon";

	public KillNoticeIcons( Scene scene ) : base( scene ) => Listen( Stage.FinishUpdate, 10, Swap, nameof( KillNoticeIcons ) );

	/// <summary>
	/// Notes the game's icon of a weapon, with the pictures that the weapon bar can have of it: the same icon pointing left, or a picture
	/// of the model. The icon itself is noted as well, so that a notice that already has it is turned too. Notices from another machine are
	/// found by the path of their picture.
	/// </summary>
	/// <param name="icon">The game's icon.</param>
	/// <param name="pictures">The pictures of the weapon in the weapon bar.</param>
	internal static void Note( Texture icon, params Texture[] pictures )
	{
		if ( !icon.IsValid() ) return;
		foreach ( var shown in pictures.Append( icon ) )
		{
			if ( shown is null ) continue;
			_byPicture[shown] = icon;
			if ( !string.IsNullOrEmpty( shown.ResourcePath ) ) _byPath[shown.ResourcePath] = icon;
		}
	}

	/// <summary>Swaps the icons of new kill notices.</summary>
	void Swap()
	{
		if ( Application.IsDedicatedServer ) return;
		foreach ( var feed in Scene.GetAll<PanelComponent>() )
		{
			if ( feed.GetType().Name != "Feed" || feed.Panel is not { } root ) continue;
			foreach ( var panel in root.Descendants )
				if ( panel.HasClass( "icon" ) && !panel.HasClass( Done ) ) SwapIcon( panel );
		}
	}

	static void SwapIcon( Panel panel )
	{
		if ( panel.Style.BackgroundImage is not { } picture || IconFor( picture ) is not { } icon ) return;
		if ( picture != icon ) panel.Style.SetBackgroundImage( icon );
		panel.Style.AspectRatio = (float)icon.Width / icon.Height;
		// The feed mirrors every weapon's icon, as the Sandbox game's own icons point the other way. This game's icons are meant to be seen
		// the way they are drawn.
		panel.Style.Set( "transform", "none" );
		panel.AddClass( Done );
	}

	/// <summary>The game's icon for a picture in a notice, or null if the picture isn't of this game.</summary>
	static Texture IconFor( Texture picture )
	{
		if ( _byPicture.TryGetValue( picture, out var icon ) ) return icon;
		if ( !string.IsNullOrEmpty( picture.ResourcePath ) && _byPath.TryGetValue( picture.ResourcePath, out icon ) ) return icon;
		// A thing that isn't a weapon has the game's picture from the start.
		return Pictures.IsPicture( picture.ResourcePath ) ? picture : null;
	}
}
