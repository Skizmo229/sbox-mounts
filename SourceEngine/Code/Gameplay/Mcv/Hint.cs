using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>A line of text low on the screen for a few seconds, where the game shows its own hints.</summary>
[Hide]
public sealed class Hint : Component
{
	const float Duration = 4, Fade = 0.5f;
	Label _label;
	TimeUntil _end;

	/// <summary>Shows a line to one player, from the host.</summary>
	internal static void Tell( PlayerController player, string text )
	{
		if ( !player.IsValid() ) return;
		using var recipient = Rpc.FilterInclude( player.Network.Owner ?? Connection.Local );
		Receive( player, text );
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	static void Receive( PlayerController player, string text )
	{
		if ( player.IsValid() && !player.IsProxy ) Show( player.Scene, text );
	}

	/// <summary>Tells the player here which keys a weapon in their hands has, unless the window under its card does.</summary>
	internal static void Explain( Weapon weapon, string text )
	{
		if ( !WeaponCards.TellsKeys( weapon ) ) Show( weapon.Scene, text );
	}

	/// <summary>Shows a line to the player here, in white or in a colour that it's about, such as a smoke's.</summary>
	internal static void Show( Scene scene, string text, Color? color = null )
	{
		if ( Application.IsDedicatedServer ) return;
		var hint = scene.GetAllComponents<Hint>().FirstOrDefault();
		if ( !hint.IsValid() )
		{
			var go = new GameObject( scene, true, "MCV hint" ) { NetworkMode = NetworkMode.Never };
			go.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
			var row = go.AddComponent<ScreenPanel>().AddOverlay();
			row.Style.Top = Length.Percent( 72 );
			row.Style.Height = Length.Auto;
			row.Style.JustifyContent = Justify.Center;
			hint = go.AddComponent<Hint>();
			hint._label = new Label { Parent = row };
			hint._label.Style.FontSize = 20;
			hint._label.Style.FontWeight = 800;
			hint._label.Style.PaddingLeft = hint._label.Style.PaddingRight = 16;
			hint._label.Style.PaddingTop = hint._label.Style.PaddingBottom = 8;
		}
		var shade = color ?? Color.White;
		// A dark colour stands on a light ground instead, so that black smoke can still be read. Dark letters on a light ground come out
		// thinner than light ones on a dark one, even as bold, so they're black and outlined in black to match.
		var dark = 0.2126f * shade.r + 0.7152f * shade.g + 0.0722f * shade.b < 0.35f;
		hint._label.Style.FontColor = dark ? Color.Black : shade;
		hint._label.Style.TextStrokeColor = Color.Black;
		hint._label.Style.TextStrokeWidth = dark ? 1 : 0;
		hint._label.Style.BackgroundColor = dark ? Color.White.WithAlpha( 0.85f ) : Color.Black.WithAlpha( 0.55f );
		hint._label.Text = text;
		hint._end = Duration;
	}

	protected override void OnUpdate()
	{
		if ( _end ) GameObject.Destroy();
		else _label.Style.Opacity = (_end / Fade).Clamp( 0, 1 );
	}
}
