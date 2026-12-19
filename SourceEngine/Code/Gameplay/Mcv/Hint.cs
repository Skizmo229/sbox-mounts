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

	internal static void Show( Scene scene, string text )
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
			hint._label.Style.FontColor = Color.White;
			hint._label.Style.BackgroundColor = Color.Black.WithAlpha( 0.55f );
			hint._label.Style.PaddingLeft = hint._label.Style.PaddingRight = 16;
			hint._label.Style.PaddingTop = hint._label.Style.PaddingBottom = 8;
		}
		hint._label.Text = text;
		hint._end = Duration;
	}

	protected override void OnUpdate()
	{
		if ( _end ) GameObject.Destroy();
		else _label.Style.Opacity = (_end / Fade).Clamp( 0, 1 );
	}
}
