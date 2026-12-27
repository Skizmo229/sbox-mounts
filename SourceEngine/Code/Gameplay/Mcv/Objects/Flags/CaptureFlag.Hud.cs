using FlagSide = Source1.Mcv.Teams.FlagSide;
using static Source1.Mcv.Teams;

namespace Source1.Mcv;

// What a player sees and hears of a flag beside the flag itself: its state at the top of the screen, and a notice when it changes hands.
public sealed partial class CaptureFlag
{
	/// <summary>From how far away the state shows on the screen, as a multiple of the flag's radius.</summary>
	const float HudRangeScale = 1.5f;
	/// <summary>From how far away players are told that the flag has changed hands, in inches.</summary>
	const float AnnounceRange = 3000;

	static PlayerController FindLocalPlayer( Scene scene ) => scene.GetAllComponents<PlayerController>().FirstOrDefault( x => !x.IsProxy );

	/// <summary>Tells every player nearby that the flag was brought down or raised.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	void Announce( bool neutralized, FlagSide owner, FlagSide previous, FlagSide capturer )
	{
		if ( Application.IsDedicatedServer || FindLocalPlayer( Scene ) is not { } player
			|| player.WorldPosition.Distance( WorldPosition ) > AnnounceRange ) return;
		var playerTeam = GetPlayerTeam( player );
		var sound = !neutralized ? "cp_captured" : previous == playerTeam ? "cp_lost" : "cp_neutralized";
		PlayLocalSound( sound );
		var text = neutralized ? $"Flag {Letter} has been neutralized by the {GetTeamName( capturer )}."
			: $"The {GetTeamName( owner )} have captured flag {Letter}.";
		Hint.Show( Scene, text, GetTeamColor( neutralized ? capturer : owner ) );
	}

	/// <param name="name">One of the game's sounds.</param>
	void PlayLocalSound( string name )
	{
		var file = SoundFile.Load( $"mount://{MountName}/sound/events/{name}.wav.vsnd" );
		if ( file.IsValid() ) Sound.Play( new SoundEvent { UI = true, Sounds = [file] } );
	}

	/// <summary>The closest flag in range, so that two flags side by side don't write over each other.</summary>
	CaptureFlag FindHudFlag( PlayerController player ) => Scene.GetAllComponents<CaptureFlag>()
		.Where( flag => flag.CanBeCaptured
			&& flag.WorldPosition.WithZ( 0 ).Distance( player.WorldPosition.WithZ( 0 ) ) <= flag.Radius * HudRangeScale )
		.OrderBy( flag => flag.WorldPosition.Distance( player.WorldPosition ) ).FirstOrDefault();

	/// <summary>Sizes are for a screen 1080 pixels high.</summary>
	void DrawHud( PlayerController player, bool inside )
	{
		if ( !Scene.Camera.IsValid() ) return;
		using var painter = Scene.Camera.BeginHud();
		var screen = Scene.Camera.ScreenRect.Size;
		var scale = screen.y / 1080;
		var top = new Vector2( screen.x * 0.5f, screen.y * 0.11f );
		var playerTeam = GetPlayerTeam( player );

		var title = $"FLAG {Letter}  ·  {(Owner == FlagSide.Neutral ? "NEUTRAL" : GetTeamName( Owner ).ToUpperInvariant())}";
		painter.Fill = Color.Black.WithAlpha( 0.55f );
		painter.Rect( new Rect( top.x - 190 * scale, top.y - 8 * scale, 380 * scale, (inside ? 86 : 62) * scale ) );
		painter.TextStyle = new TextStyle { Color = GetTeamColor( Owner ), FontSize = 22 * scale, Alignment = TextFlag.Center };
		painter.Text( title, new Rect( top.x - 190 * scale, top.y - 4 * scale, 380 * scale, 28 * scale ) );

		var (note, color) = DescribeState( playerTeam );
		painter.TextStyle = new TextStyle { Color = color, FontSize = 17 * scale, Alignment = TextFlag.Center };
		painter.Text( note, new Rect( top.x - 190 * scale, top.y + 22 * scale, 380 * scale, 22 * scale ) );

		var bar = new Rect( top.x - 160 * scale, top.y + 46 * scale, 320 * scale, 7 * scale );
		painter.Fill = Color.White.WithAlpha( 0.15f );
		painter.Rect( bar );
		painter.Fill = GetTeamColor( Capturer );
		painter.Rect( new Rect( bar.Left, bar.Top, bar.Width * Progress.Clamp( 0, 1 ), bar.Height ) );
		if ( !inside ) return;
		painter.TextStyle = new TextStyle { Color = Color.White.WithAlpha( 0.7f ), FontSize = 14 * scale, Alignment = TextFlag.Center };
		var advice = playerTeam == FlagSide.Neutral ? "Put on a uniform or take a loadout to capture flags"
			: $"You fight for the {GetTeamName( playerTeam )}";
		painter.Text( advice, new Rect( top.x - 190 * scale, top.y + 56 * scale, 380 * scale, 20 * scale ) );
	}

	/// <summary>The words in capitals are the game's own.</summary>
	(string Text, Color Color) DescribeState( FlagSide playerTeam ) => State switch
	{
		States.Capturing => ($"CAPTURING  ({GetTeamName( Capturer )})", GetTeamColor( Capturer )),
		States.Neutralizing => ($"NEUTRALIZING  ({GetTeamName( Capturer )})", GetTeamColor( Capturer )),
		States.Blocked => ("CAPTURE BLOCKED", new Color( 1, 0.8f, 0.2f )),
		States.TooFew => ("NOT ENOUGH PEOPLE", new Color( 1, 0.8f, 0.2f )),
		_ when Progress > 0 => ("PROGRESS RUNNING BACK", Color.White.WithAlpha( 0.8f )),
		_ when playerTeam == FlagSide.Neutral => ("You are on no side", Color.White.WithAlpha( 0.8f )),
		_ when Owner == FlagSide.Neutral => ("Stand by the flag to capture it", Color.White.WithAlpha( 0.8f )),
		_ => (Owner == playerTeam ? "Held by your side" : "Stand by the flag to take it", Color.White.WithAlpha( 0.8f ))
	};
}
