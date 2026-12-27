using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>A line of text low on the screen for a few seconds, where the game shows its own hints.</summary>
[Hide]
public sealed class Hint : Component
{
	/// <summary>In seconds, with the fade at the end.</summary>
	const float DisplayDuration = 4;
	const float FadeDuration = 0.5f;

	Label _label;
	TimeUntil _displayEnds;

	/// <summary>Shows a hint to one player. Runs on the host.</summary>
	internal static void ShowTo( PlayerController player, string text )
	{
		if ( !player.IsValid() ) return;
		using var recipient = Rpc.FilterInclude( player.Network.Owner ?? Connection.Local );
		ShowIfLocal( player, text );
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	static void ShowIfLocal( PlayerController player, string text )
	{
		if ( player.IsValid() && !player.IsProxy ) Show( player.Scene, text );
	}

	/// <summary>Shows a hint to the player at this machine.</summary>
	/// <param name="color">The color of what the hint is about, such as a smoke grenade's, or null for white.</param>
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
		var textColor = color ?? Color.White;
		// A dark color, such as black smoke's, can't be read on the dark background. So the background is then light and the letters are
		// black, with an outline, because dark letters on a light background look thinner than the reverse.
		var isDark = 0.2126f * textColor.r + 0.7152f * textColor.g + 0.0722f * textColor.b < 0.35f;
		hint._label.Style.FontColor = isDark ? Color.Black : textColor;
		hint._label.Style.TextStrokeColor = Color.Black;
		hint._label.Style.TextStrokeWidth = isDark ? 1 : 0;
		hint._label.Style.BackgroundColor = isDark ? Color.White.WithAlpha( 0.85f ) : Color.Black.WithAlpha( 0.55f );
		hint._label.Text = text;
		hint._displayEnds = DisplayDuration;
	}

	protected override void OnUpdate()
	{
		if ( _displayEnds ) GameObject.Destroy();
		else _label.Style.Opacity = (_displayEnds / FadeDuration).Clamp( 0, 1 );
	}
}
