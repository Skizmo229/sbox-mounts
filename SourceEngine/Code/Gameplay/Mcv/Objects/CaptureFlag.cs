using System;
using FlagSide = Source1.Mcv.Teams.FlagSide;
using static Source1.Mcv.Teams;

namespace Source1.Mcv;

/// <summary>
/// A flag of the game's conquest mode. Players, soldiers and zombies take it by standing beside it. The rules were read from the game's
/// server. An enemy's flag is first brought down to neutral and then raised for the side beside it, and each of these takes its own time.
/// Anyone of the side that holds the flag, or of a second side, blocks the capture. One more person than needed brings the time down to
/// 75%, two or more to 50%. Once everyone has left, the progress runs back by a tenth every second.
/// </summary>
[Title( "MCV Capture Flag" ), Category( "Source Engine" ), Icon( "flag" )]
public sealed class CaptureFlag : Component
{
	/// <summary>What is happening to the flag.</summary>
	public enum States { Idle, Held, Capturing, Neutralizing, Blocked, TooFew }

	[Property] public string MountName { get; set; } = "mcv";
	/// <summary>The flag itself, whose model and skin show who holds it.</summary>
	[Property] public SkinnedModelRenderer Renderer { get; set; }
	/// <summary>The number of the model's skin with the flag of the US.</summary>
	[Property] public int UsSkin { get; set; }
	/// <summary>The number of the model's skin with the flag of the Viet Cong.</summary>
	[Property] public int VcSkin { get; set; } = 1;
	/// <summary>The number of the model's skin with no one's flag. The zombies have the same one, darkened.</summary>
	[Property] public int NeutralSkin { get; set; } = 2;

	/// <summary>Whether this is one of a map's own flags. Those are only there while <see cref="MapObjectives.ShowFlags"/> is on.</summary>
	[Property] public bool IsMaps { get; set; }
	/// <summary>The flag that the map has here. It only has a renderer once it has been shown.</summary>
	[Property] public GameObject MapFlag { get; set; }
	/// <summary>The box that a map wants its flag taken from, relative to the flag. It replaces the circle.</summary>
	[Property] public BBox Area { get; set; }
	/// <summary>Whether the flag can be taken now.</summary>
	internal bool InPlay => !IsMaps || MapObjectives.ShowFlags;

	/// <summary>The letter that the flag is called by.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost )] public string Letter { get; set; } = "A";

	/// <summary>The side that holds the flag when it is placed. Changing this while playing gives the flag to that side at once.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Change( nameof( OnStartingOwnerChanged ) )]
	public FlagSide StartingOwner { get; set; } = FlagSide.Neutral;

	/// <summary>
	/// How far from the pole someone counts as standing beside the flag, in inches. The game's areas are boxes,
	/// most of them 300 to 900 inches across.
	/// </summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Range( 64, 1024 ), Step( 16 )] public float Radius { get; set; } = 256;
	/// <summary>How far up from the flag's foot the area reaches, in inches. The game's areas are 100 to 480 inches high.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Range( 64, 512 ), Step( 16 )] public float Height { get; set; } = 192;
	/// <summary>
	/// Seconds to raise the flag for a side, with as many people as needed. The game's maps have 3 to 7 seconds, and most have 5.
	/// </summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Range( 1, 60 ), Step( 1 )] public float CaptureTime { get; set; } = 5;
	/// <summary>Seconds to bring down an enemy's flag, before one's own can be raised.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Range( 1, 60 ), Step( 1 )] public float NeutralizeTime { get; set; } = 5;
	/// <summary>How many people of a side it takes to capture the flag.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Range( 1, 8 ), Step( 1 )] public int PeopleNeeded { get; set; } = 1;
	/// <summary>
	/// Whether an enemy's flag has to be brought down first. If not, it goes straight to the side that takes it
	/// (the game's capture_area_no_neutralize).
	/// </summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost )] public bool Neutralizes { get; set; } = true;
	/// <summary>
	/// Whether all progress is lost at once when everyone leaves, instead of running back (the game's capture_area_drop_progress).
	/// </summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost )] public bool DropsProgress { get; set; }

	/// <summary>The side that holds the flag.</summary>
	[Sync( SyncFlags.FromHost )] public FlagSide Owner { get; private set; }
	/// <summary>The side that the progress belongs to.</summary>
	[Sync( SyncFlags.FromHost )] public FlagSide Capturer { get; private set; }
	/// <summary>
	/// Whether everyone who raised the flag was a soldier of the Second World War. The American flag of that war is a different one.
	/// </summary>
	[Sync( SyncFlags.FromHost )] public bool IsOlder { get; private set; }
	/// <summary>How far the flag has been brought down or raised, from 0 to 1.</summary>
	[Sync( SyncFlags.FromHost )] public float Progress { get; private set; }
	[Sync( SyncFlags.FromHost )] public States State { get; private set; }
	/// <summary>How many people are beside the flag, of all sides.</summary>
	[Sync( SyncFlags.FromHost )] public int Present { get; private set; }

	/// <summary>
	/// The share of the progress that is lost each second once everyone has left. This is the game's rate: the
	/// time left is ten times the progress.
	/// </summary>
	const float RunBack = 0.1f;
	// How far below the flag's foot the area starts (inches), from how far away the flag's state is on the screen (as a multiple of its
	// radius), and from how far away players are told that the flag has changed hands (inches).
	const float Below = 32, HudRange = 1.5f, Hearing = 3000;
	static readonly Color ZombieTint = new( 0.55f, 0.7f, 0.45f );

	bool _started;
	// The time of the last update, or -1 before the first.
	float _lastTick = -1;
	// What the flag was last made to look like.
	int _shownSkin = -1;
	FlagSide _shownOwner = (FlagSide)(-1);
	// The model that the flag came with, and the one with the flags of the Second World War, if the game has it.
	Model _shownModel, _newer, _older;
	bool _seeksOlder;
	/// <summary>The state in the last frame while the player at this screen was beside the flag.</summary>
	States _heard;

	protected override void OnStart()
	{
		if ( Networking.IsHost && !_started ) Owner = StartingOwner;
		_started = true;
	}

	void OnStartingOwnerChanged( FlagSide previous, FlagSide owner )
	{
		if ( !_started || !Networking.IsHost ) return;
		Owner = owner;
		IsOlder = false;
		Progress = 0;
	}

	/// <summary>
	/// Whether someone stands beside the flag. The middle of their body has to be within the radius, and between just below the flag's foot
	/// and the top of the area. For a map's flag it has to be in the map's box.
	/// </summary>
	public bool Holds( GameObject person )
	{
		var center = CombatNpc.Body( person ).Center;
		var foot = WorldPosition;
		if ( IsMaps ) return Area.Contains( center - foot );
		return center.WithZ( 0 ).Distance( foot.WithZ( 0 ) ) <= Radius && center.z >= foot.z - Below && center.z <= foot.z + Height;
	}

	/// <summary>
	/// A place to take the flag from, as far as possible from the places that others have chosen. Null if nobody can stand beside the flag.
	/// </summary>
	/// <param name="project">Finds the nearest place that someone can walk to.</param>
	/// <param name="others">The places that others have chosen.</param>
	internal Vector3? FindSpot( Func<Vector3, Vector3?> project, IReadOnlyList<Vector3> others )
	{
		const int tries = 12;
		// From a soldier's feet to the middle of their body, which has to be in the area.
		var middle = Vector3.Up * 36;
		var foot = WorldPosition;
		(Vector3 Spot, float Room)? best = null;
		for ( var i = 0; i < tries; i++ )
		{
			Vector3 aim;
			if ( IsMaps )
			{
				aim = foot + Area.Center + new Vector3(
					Area.Size.x * Game.Random.Float( -0.4f, 0.4f ),
					Area.Size.y * Game.Random.Float( -0.4f, 0.4f ),
					Area.Size.z * Game.Random.Float( -0.5f, 0 ) );
			}
			else
			{
				aim = foot + Rotation.FromYaw( Game.Random.Float( 360 ) ).Forward
					* Math.Max( Radius * Game.Random.Float( 0.2f, 0.7f ), 40 );
			}
			if ( project( aim ) is not { } spot ) continue;
			var center = spot + middle;
			var isOutside = IsMaps ? !Area.Contains( center - foot )
				: center.WithZ( 0 ).Distance( foot.WithZ( 0 ) ) > Radius * 0.9f || center.z < foot.z - Below || center.z > foot.z + Height;
			if ( isOutside ) continue;
			var room = others.Select( other => other.Distance( spot ) ).DefaultIfEmpty( float.MaxValue ).Min();
			if ( best is not { } so || room > so.Room ) best = (spot, room);
		}
		return best?.Spot;
	}

	/// <summary>Moves the progress on, and gives the flag to whoever has taken it. Runs on the host.</summary>
	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost ) return;
		if ( !InPlay )
		{
			(Progress, State, Present, _lastTick) = (0, States.Idle, 0, -1);
			return;
		}
		var (counts, older) = CountPeople();
		Present = counts.Values.Sum();

		var defended = Owner != FlagSide.Neutral && counts.ContainsKey( Owner );
		var attackers = counts.Keys.Where( side => side != Owner ).ToArray();
		// This goes by the game's time and not by fixed steps: a busy computer skips some of those, and the capture times are in seconds.
		var dt = _lastTick < 0 ? 0 : Math.Clamp( Time.Now - _lastTick, 0, 0.5f );
		_lastTick = Time.Now;

		if ( attackers.Length == 0 )
		{
			// The side that holds the flag undoes an enemy's progress at once if it is alone there. If
			// nobody is there, the progress runs back.
			if ( defended ) Progress = 0;
			else Progress = DropsProgress ? 0 : Math.Max( Progress - RunBack * dt, 0 );
			State = defended || Owner != FlagSide.Neutral ? States.Held : States.Idle;
			return;
		}
		if ( defended || attackers.Length > 1 )
		{
			State = States.Blocked;
			return;
		}

		var team = attackers[0];
		var people = counts[team];
		if ( people < PeopleNeeded )
		{
			State = States.TooFew;
			return;
		}
		var share = (people - PeopleNeeded) switch { 0 => 1f, 1 => 0.75f, _ => 0.5f };
		if ( Capturer != team ) Progress = 0;
		Capturer = team;

		var neutralizing = Owner != FlagSide.Neutral && Neutralizes;
		State = neutralizing ? States.Neutralizing : States.Capturing;
		Progress += dt / (Math.Max( neutralizing ? NeutralizeTime : CaptureTime, 0.1f ) * share);
		if ( Progress < 1 ) return;

		Progress = 0;
		var previous = Owner;
		Owner = neutralizing ? FlagSide.Neutral : team;
		IsOlder = !neutralizing && older;
		Announce( neutralizing, Owner, previous, team );
	}

	/// <summary>
	/// How many people of each side are beside the flag, and whether those who are taking it are all soldiers of the Second World War.
	/// </summary>
	(Dictionary<FlagSide, int> Counts, bool Older) CountPeople()
	{
		var counts = new Dictionary<FlagSide, int>();
		var older = true;
		foreach ( var person in People( Scene ) )
		{
			if ( SideOf( person ) is not { } side || side == FlagSide.Neutral || !Holds( person ) ) continue;
			// A soldier who only passes by takes nothing from a side that theirs is at peace with. A player may want to.
			if ( side != Owner && AtPeace( side, Owner ) && person.GetComponent<Soldier>().IsValid() ) continue;
			counts[side] = counts.GetValueOrDefault( side ) + 1;
			if ( side != Owner ) older &= person.GetComponent<Soldier>()?.Army?.IsOlder == true;
		}
		// The Soviets fight neither side of the Vietnam War. If they blocked each other, both would stand there forever.
		if ( counts.ContainsKey( FlagSide.US ) || counts.ContainsKey( FlagSide.VC ) ) counts.Remove( FlagSide.Soviet );
		return (counts, older);
	}

	/// <summary>Tells every player nearby that the flag was brought down or raised, with a sound and a line of text.</summary>
	/// <param name="by">The side that did it.</param>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	void Announce( bool neutralized, FlagSide owner, FlagSide previous, FlagSide by )
	{
		if ( Application.IsDedicatedServer || LocalPlayer( Scene ) is not { } player
			|| player.WorldPosition.Distance( WorldPosition ) > Hearing ) return;
		var mine = OfPlayer( player );
		var sound = !neutralized ? "cp_captured" : previous == mine ? "cp_lost" : "cp_neutralized";
		Play( sound );
		var text = neutralized ? $"Flag {Letter} has been neutralized by the {NameOf( by )}."
			: $"The {NameOf( owner )} have captured flag {Letter}.";
		Hint.Show( Scene, text, ColorOf( neutralized ? by : owner ) );
	}

	/// <summary>Plays one of the game's sounds for this player alone.</summary>
	void Play( string name )
	{
		var file = SoundFile.Load( $"mount://{MountName}/sound/events/{name}.wav.vsnd" );
		if ( file.IsValid() ) Sound.Play( new SoundEvent { UI = true, Sounds = [file] } );
	}

	static PlayerController LocalPlayer( Scene scene ) => scene.GetAllComponents<PlayerController>().FirstOrDefault( x => !x.IsProxy );

	protected override void OnUpdate()
	{
		if ( !InPlay ) return;
		Dress();
		if ( Application.IsDedicatedServer ) return;
		var player = LocalPlayer( Scene );
		if ( !player.IsValid() ) return;
		// The game has a sound for the start of a capture, for the men of its own two sides who are beside the flag.
		var inside = Holds( player.GameObject );
		var starts = State is States.Capturing or States.Neutralizing && _heard is not (States.Capturing or States.Neutralizing);
		if ( inside && starts && Capturer is FlagSide.US or FlagSide.VC )
			Play( Capturer == FlagSide.US ? "cp_capturing_us" : "cp_capturing_vc" );
		_heard = inside ? State : States.Idle;
		if ( Nearest( player ) == this ) DrawHud( player, inside );
	}

	/// <summary>
	/// The flag whose state goes on the player's screen: the closest one in range, so that two flags side
	/// by side don't write over each other.
	/// </summary>
	CaptureFlag Nearest( PlayerController player ) => Scene.GetAllComponents<CaptureFlag>()
		.Where( flag => flag.InPlay && flag.WorldPosition.WithZ( 0 ).Distance( player.WorldPosition.WithZ( 0 ) ) <= flag.Radius * HudRange )
		.OrderBy( flag => flag.WorldPosition.Distance( player.WorldPosition ) ).FirstOrDefault();

	/// <summary>Gives the flag the model and the skin of the side that holds it.</summary>
	void Dress()
	{
		if ( !Renderer.IsValid() && MapFlag.IsValid() ) Renderer = MapFlag.GetComponentInChildren<SkinnedModelRenderer>( true );
		if ( !Renderer.IsValid() || Renderer.Model is not { IsError: false } model ) return;
		_newer ??= model;
		var older = Owner is FlagSide.German or FlagSide.Soviet || IsOlder && Owner == FlagSide.US;
		if ( older && _older is null ) SeekOlder( _newer.ResourcePath );
		// If the game's model for the older war is missing, the flag of the newer war stands in for it.
		older &= _older is not null;
		var skin = Owner switch
		{
			FlagSide.US => older ? OlderUsSkin : UsSkin,
			FlagSide.VC => VcSkin,
			FlagSide.German when older => GermanSkin,
			FlagSide.Soviet when older => SovietSkin,
			_ => NeutralSkin
		};
		if ( older != (model == _older) ) Renderer.Model = model = older ? _older : _newer;
		if ( skin == _shownSkin && Owner == _shownOwner && model == _shownModel ) return;
		(_shownSkin, _shownOwner, _shownModel) = (skin, Owner, model);
		var groups = Enumerable.Range( 0, model.MaterialGroupCount ).Select( model.GetMaterialGroupName ).ToArray();
		Renderer.MaterialGroup = groups.Contains( $"Skin {skin}" ) ? $"Skin {skin}" : groups.FirstOrDefault();
		Renderer.Tint = Owner == FlagSide.Zombies ? ZombieTint : Color.White;
	}

	/// <summary>
	/// The skins of the models with the flags of the Second World War. Number 2 is no one's flag, as on the newer models.
	/// </summary>
	const int OlderUsSkin = 0, GermanSkin = 1, SovietSkin = 3;

	/// <summary>Loads the model of this kind of flag, tripod or pole, with the flags of the Second World War.</summary>
	async void SeekOlder( string path )
	{
		if ( _seeksOlder || path is null ) return;
		_seeksOlder = true;
		var kind = path.Contains( "flag_stick", StringComparison.OrdinalIgnoreCase ) ? "stick" : "tripod";
		path = $"mount://{MountName}/models/entities/flag_{kind}_ww2.mdl.vmdl";
		if ( Sandbox.Mounting.Directory.Get( MountName )?.GetByPath( path ) is null ) return;
		var older = await ModelLoader.LoadAsync( path );
		if ( older is { IsError: false } ) _older = older;
	}

	/// <summary>Draws the flag's name, state and progress at the top of the screen.</summary>
	void DrawHud( PlayerController player, bool inside )
	{
		if ( !Scene.Camera.IsValid() ) return;
		using var painter = Scene.Camera.BeginHud();
		var screen = Scene.Camera.ScreenRect.Size;
		var scale = screen.y / 1080;
		var top = new Vector2( screen.x * 0.5f, screen.y * 0.11f );
		var mine = OfPlayer( player );

		var title = $"FLAG {Letter}  ·  {(Owner == FlagSide.Neutral ? "NEUTRAL" : NameOf( Owner ).ToUpperInvariant())}";
		painter.Fill = Color.Black.WithAlpha( 0.55f );
		painter.Rect( new Rect( top.x - 190 * scale, top.y - 8 * scale, 380 * scale, (inside ? 86 : 62) * scale ) );
		painter.TextStyle = new TextStyle { Color = ColorOf( Owner ), FontSize = 22 * scale, Alignment = TextFlag.Center };
		painter.Text( title, new Rect( top.x - 190 * scale, top.y - 4 * scale, 380 * scale, 28 * scale ) );

		// The words are the game's own.
		var (note, color) = State switch
		{
			States.Capturing => ($"CAPTURING  ({NameOf( Capturer )})", ColorOf( Capturer )),
			States.Neutralizing => ($"NEUTRALIZING  ({NameOf( Capturer )})", ColorOf( Capturer )),
			States.Blocked => ("CAPTURE BLOCKED", new Color( 1, 0.8f, 0.2f )),
			States.TooFew => ("NOT ENOUGH PEOPLE", new Color( 1, 0.8f, 0.2f )),
			_ when Progress > 0 => ("PROGRESS RUNNING BACK", Color.White.WithAlpha( 0.8f )),
			_ when mine == FlagSide.Neutral => ("You are on no side", Color.White.WithAlpha( 0.8f )),
			_ when Owner == FlagSide.Neutral => ("Stand by the flag to capture it", Color.White.WithAlpha( 0.8f )),
			_ => (Owner == mine ? "Held by your side" : "Stand by the flag to take it", Color.White.WithAlpha( 0.8f ))
		};
		painter.TextStyle = new TextStyle { Color = color, FontSize = 17 * scale, Alignment = TextFlag.Center };
		painter.Text( note, new Rect( top.x - 190 * scale, top.y + 22 * scale, 380 * scale, 22 * scale ) );

		var bar = new Rect( top.x - 160 * scale, top.y + 46 * scale, 320 * scale, 7 * scale );
		painter.Fill = Color.White.WithAlpha( 0.15f );
		painter.Rect( bar );
		painter.Fill = ColorOf( Capturer );
		painter.Rect( new Rect( bar.Left, bar.Top, bar.Width * Progress.Clamp( 0, 1 ), bar.Height ) );
		if ( !inside ) return;
		painter.TextStyle = new TextStyle { Color = Color.White.WithAlpha( 0.7f ), FontSize = 14 * scale, Alignment = TextFlag.Center };
		var advice = mine == FlagSide.Neutral ? "Put on a uniform or take a loadout to capture flags"
			: $"You fight for the {NameOf( mine )}";
		painter.Text( advice,
			new Rect( top.x - 190 * scale, top.y + 56 * scale, 380 * scale, 20 * scale ) );
	}

	/// <summary>
	/// Lets one of a map's own flags be captured. This component goes on an object of its own beside the map's flag, because every machine
	/// shows or hides the map's flag by its own setting, but the state of the capture has to reach all of them.
	/// </summary>
	/// <param name="shown">The map's flag.</param>
	/// <param name="point">The map's entity for the flag.</param>
	/// <param name="zone">The map's entity for the area that the flag is taken from.</param>
	/// <param name="area">The box of that area, relative to the flag.</param>
	internal static void AddTo( GameObject world, GameObject shown, string mount, MapEntity point, MapEntity zone, BBox area )
	{
		var letter = ((char)('A' + Math.Clamp( point.Integer( "point_default_letter" ), 0, 25 ))).ToString();
		var obj = new GameObject( world, false, $"Control point {letter}" )
		{
			LocalPosition = point.Vector( "origin" ),
			NetworkMode = NetworkMode.Object
		};
		var flag = obj.AddComponent<CaptureFlag>();
		(flag.IsMaps, flag.Area, flag.MountName, flag.MapFlag, flag.Letter) = (true, area, mount, shown, letter);
		flag.UsSkin = point.Integer( "point_captured_us_skin", flag.UsSkin );
		flag.VcSkin = point.Integer( "point_captured_vc_skin", flag.VcSkin );
		flag.NeutralSkin = point.Integer( "point_neutral_skin", flag.NeutralSkin );
		// 0 is the US, 1 is the Viet Cong and 2 is no one, like the numbers of the skins.
		flag.StartingOwner = point.Integer( "point_default_owner", 2 ) switch { 0 => FlagSide.US, 1 => FlagSide.VC, _ => FlagSide.Neutral };
		flag.CaptureTime = zone.Number( "point_time_for_capture", flag.CaptureTime );
		flag.NeutralizeTime = zone.Number( "point_time_for_neutralize", flag.NeutralizeTime );
		flag.PeopleNeeded = Math.Max( zone.Integer( "point_players_needed", 1 ), 1 );
		// On a map, the box decides who is beside the flag. The radius only says from how near the flag's state shows on the screen.
		flag.Radius = new[] { area.Mins, area.Maxs }.Max( corner => corner.WithZ( 0 ).Length );
		obj.Enabled = true;
	}

	/// <summary>A flag for the spawn menu, with one of the game's models.</summary>
	/// <param name="skins">The numbers of the model's skins for the US, the Viet Cong and no one.</param>
	internal static EntityDefinition Definition( string mount, string name, string title, string model,
		(int Us, int Vc, int Neutral) skins ) =>
		new( mount, EntityKind.Building, name, title, model, null )
		{
			Description = "Stand by it to capture it for your side",
			Build = p =>
			{
				p.Root.NetworkMode = NetworkMode.Object;
				p.Root.Tags.Add( "removable" );
				p.AddModel( p.Root );
				p.Model.Collider = p.Root.AddComponent<ModelCollider>();
				var flag = p.Root.AddComponent<CaptureFlag>();
				flag.MountName = mount;
				flag.Renderer = p.Renderer;
				(flag.UsSkin, flag.VcSkin, flag.NeutralSkin) = skins;
				MenuPicture.Thing.Set( p.Root );
			}
		};
}
