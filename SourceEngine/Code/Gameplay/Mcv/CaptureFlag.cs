using System;

namespace Source1.Mcv;

/// <summary>
/// Lets any character say which side it captures flags for, instead of the rules in <see cref="CaptureFlag.SideOf"/>.
/// Return "US", "VC", "German", "Soviet" or "Zombies", or null for one that doesn't count.
/// </summary>
public interface ICaptureTeam
{
	string CaptureTeam { get; }
}

/// <summary>
/// A flag of the game's conquest mode that players, soldiers and zombies take by standing beside it. Read from the game's
/// server: an enemy's flag is first brought down to neutral and then raised for the side beside it, each in its own time; anyone
/// of the side that holds it, or of a second side, blocks the capture; one more person than needed takes 75% of the time, two
/// or more 50%; and once everyone has left, the progress runs back at a tenth a second.
/// </summary>
[Title( "MCV Capture Flag" ), Category( "Source Engine" ), Icon( "flag" )]
public sealed class CaptureFlag : Component
{
	public enum States { Idle, Held, Capturing, Neutralizing, Blocked, TooFew }

	/// <summary>The sides a flag can belong to. It's in here because the engine only sends other players a type that it knows, such as a public one of a component.</summary>
	public enum FlagSide
	{
		Neutral,
		US,
		VC,
		Zombies,
		/// <summary>The one army of the Second World War that fights all the others.</summary>
		German,
		/// <summary>Fight the Germans, and are at peace with both sides of the war in Vietnam.</summary>
		Soviet
	}

	/// <summary>Whether two sides leave each other alone, and the flags that the other holds.</summary>
	internal static bool AtPeace( FlagSide one, FlagSide other ) => one == other
		|| one == FlagSide.Soviet && other is FlagSide.US or FlagSide.VC || other == FlagSide.Soviet && one is FlagSide.US or FlagSide.VC;

	[ConVar( "mcv_team", ConVarFlags.Saved, Help = "The side you capture Military Conflict: Vietnam flags for: us or vc." )]
	public static string PlayerTeam { get; set; } = "us";

	[Property] public string MountName { get; set; } = "mcv";
	[Property] public SkinnedModelRenderer Renderer { get; set; }
	/// <summary>The model's skins for the US, the Viet Cong and no one. Zombies fly the neutral cloth, darkened.</summary>
	[Property] public int UsSkin { get; set; }
	[Property] public int VcSkin { get; set; } = 1;
	[Property] public int NeutralSkin { get; set; } = 2;

	/// <summary>A map's own flag, which is only there while <see cref="MapObjectives.ShowFlags"/> is on.</summary>
	[Property] public bool IsMaps { get; set; }
	/// <summary>The map's flag itself. It only has a renderer once it has been shown.</summary>
	[Property] public GameObject MapFlag { get; set; }
	/// <summary>The box, about the flag, that a map wants it taken from in place of a circle.</summary>
	[Property] public BBox Area { get; set; }
	internal bool InPlay => !IsMaps || MapObjectives.ShowFlags;

	[Property, ClientEditable, Sync( SyncFlags.FromHost )] public string Letter { get; set; } = "A";

	/// <summary>Who holds it when it's placed. Changing it in play hands it over at once.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Change( nameof( OnStartingOwnerChanged ) )]
	public FlagSide StartingOwner { get; set; } = FlagSide.Neutral;

	/// <summary>How far from the pole someone counts as beside it. The game's areas are boxes, most of them 300 to 900 units across.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Range( 64, 1024 ), Step( 16 )] public float Radius { get; set; } = 256;
	/// <summary>How far up from the flag's foot the area reaches. The game's are 100 to 480 units high.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Range( 64, 512 ), Step( 16 )] public float Height { get; set; } = 192;
	/// <summary>Seconds to raise the flag of a side, with as many people as needed. The game's maps use 3 to 7, most 5.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Range( 1, 60 ), Step( 1 )] public float CaptureTime { get; set; } = 5;
	/// <summary>Seconds to bring down an enemy's flag first.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Range( 1, 60 ), Step( 1 )] public float NeutralizeTime { get; set; } = 5;
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Range( 1, 8 ), Step( 1 )] public int PeopleNeeded { get; set; } = 1;
	/// <summary>Off: an enemy's flag goes straight to the side that takes it (the game's capture_area_no_neutralize).</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost )] public bool Neutralizes { get; set; } = true;
	/// <summary>On: progress is lost at once when everyone leaves instead of running back (the game's capture_area_drop_progress).</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost )] public bool DropsProgress { get; set; }

	[Sync( SyncFlags.FromHost )] public FlagSide Owner { get; private set; }
	/// <summary>The side the progress belongs to.</summary>
	[Sync( SyncFlags.FromHost )] public FlagSide Capturer { get; private set; }
	/// <summary>Whether those who raised it are all soldiers of the Second World War, whose American flag is another.</summary>
	[Sync( SyncFlags.FromHost )] public bool IsOlder { get; private set; }
	[Sync( SyncFlags.FromHost )] public float Progress { get; private set; }
	[Sync( SyncFlags.FromHost )] public States State { get; private set; }
	[Sync( SyncFlags.FromHost )] public int Present { get; private set; }

	/// <summary>The game's rate of running back: the time left is ten times the progress.</summary>
	const float RunBack = 0.1f;
	const float Below = 32, HudRange = 1.5f, Hearing = 3000;
	static readonly Color ZombieTint = new( 0.55f, 0.7f, 0.45f );

	bool _started;
	float _lastTick = -1;
	int _shownSkin = -1;
	FlagSide _shownOwner = (FlagSide)(-1);
	Model _shownModel, _newer, _older;
	bool _seeksOlder;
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

	public static Color ColorOf( FlagSide side ) => side switch
	{
		FlagSide.US => new Color( 0.35f, 0.6f, 1f ),
		FlagSide.VC => new Color( 1f, 0.3f, 0.25f ),
		FlagSide.Zombies => new Color( 0.55f, 0.85f, 0.3f ),
		FlagSide.German => new Color( 0.72f, 0.74f, 0.55f ),
		FlagSide.Soviet => new Color( 1f, 0.55f, 0.2f ),
		_ => new Color( 0.85f, 0.85f, 0.85f )
	};

	public static string NameOf( FlagSide side ) => side switch
	{
		FlagSide.US => "US",
		FlagSide.VC => "Viet Cong",
		FlagSide.Zombies => "Zombies",
		FlagSide.German => "Germans",
		FlagSide.Soviet => "Soviets",
		_ => "no one"
	};

	static FlagSide? Parse( string team ) => team?.Trim().ToLowerInvariant() switch
	{
		"us" or "usa" or "american" => FlagSide.US,
		"vc" or "viet cong" or "vietnamese" or "nva" => FlagSide.VC,
		"zombie" or "zombies" => FlagSide.Zombies,
		"german" or "germans" or "germany" => FlagSide.German,
		"soviet" or "soviets" or "ussr" => FlagSide.Soviet,
		_ => null
	};

	/// <summary>The side someone captures for, or null for anyone who doesn't: animals, other games' characters, the dead.</summary>
	public static FlagSide? SideOf( GameObject go ) => go.IsValid() && Npcs.HealthOf( go ) is { Health: > 0 } ? TeamOf( go ) : null;

	/// <summary>The side someone belongs to, alive or dead.</summary>
	internal static FlagSide? TeamOf( GameObject go )
	{
		if ( !go.IsValid() ) return null;
		if ( go.Components.Get<ICaptureTeam>( FindMode.EnabledInSelf ) is { } own ) return Parse( own.CaptureTeam );
		if ( go.GetComponent<PlayerController>() is { } player ) return OfPlayer( player );
		if ( go.GetComponent<Soldier>() is { } soldier ) return soldier.Team is not FlagSide.Neutral and var team ? team : null;
		if ( go.GetComponent<Zombie>().IsValid() ) return FlagSide.Zombies;
		return null;
	}

	/// <summary>Everyone who might count, once each.</summary>
	static IEnumerable<GameObject> People( Scene scene ) => scene.GetAllComponents<PlayerController>().Select( x => x.GameObject )
		.Concat( scene.GetAllComponents<Soldier>().Select( x => x.GameObject ) )
		.Concat( scene.GetAllComponents<Zombie>().Select( x => x.GameObject ) )
		.Concat( scene.GetAllComponents<ICaptureTeam>().OfType<Component>().Select( x => x.GameObject ) )
		.Distinct();

	// Players pick a side with mcv_team. The host reads its own; every other machine tells the host what its says.
	static readonly Dictionary<Guid, FlagSide> _chosen = [];
	static (Guid Host, string Team) _sent;

	/// <summary>Lets the host know which side this machine's player is on, when it doesn't yet.</summary>
	internal static void TellHost()
	{
		if ( Networking.IsHost || Connection.Host is not { } host || _sent == (host.Id, PlayerTeam) ) return;
		_sent = (host.Id, PlayerTeam);
		Choose( PlayerTeam );
	}

	/// <summary>The side a player is on: that of the uniform they wear, or else the one they picked.</summary>
	internal static FlagSide OfPlayer( PlayerController player )
	{
		if ( PlayerSoldier.Of( player.GameObject )?.Army is { } army ) return army.Flag;
		var owner = player.Network.Owner;
		if ( owner is null || owner == Connection.Local ) return Parse( PlayerTeam ) is FlagSide.VC ? FlagSide.VC : FlagSide.US;
		return _chosen.TryGetValue( owner.Id, out var side ) ? side : FlagSide.US;
	}

	[Rpc.Host]
	static void Choose( string team )
	{
		if ( Rpc.Caller is { } caller ) _chosen[caller.Id] = Parse( team ) is FlagSide.VC ? FlagSide.VC : FlagSide.US;
	}

	/// <summary>
	/// Whether someone stands in the area: the middle of their body within the radius, and between just below the foot and the top, or
	/// within the map's box.
	/// </summary>
	public bool Holds( GameObject person )
	{
		var center = CombatNpc.Body( person ).Center;
		var foot = WorldPosition;
		if ( IsMaps ) return Area.Contains( center - foot );
		return center.WithZ( 0 ).Distance( foot.WithZ( 0 ) ) <= Radius && center.z >= foot.z - Below && center.z <= foot.z + Height;
	}

	/// <summary>
	/// A spot to take it from, as far as can be from the spots that others chose, or null when nobody can stand in the area.
	/// </summary>
	/// <param name="project">Finds the nearest place to a spot that someone can walk to.</param>
	internal Vector3? FindSpot( Func<Vector3, Vector3?> project, IReadOnlyList<Vector3> others )
	{
		const int tries = 12;
		// Half of a soldier's height, for the middle of the body to be in the area.
		var middle = Vector3.Up * 36;
		var foot = WorldPosition;
		(Vector3 Spot, float Room)? best = null;
		for ( var i = 0; i < tries; i++ )
		{
			var aim = IsMaps
				? foot + Area.Center + new Vector3( Area.Size.x * Game.Random.Float( -0.4f, 0.4f ), Area.Size.y * Game.Random.Float( -0.4f, 0.4f ), Area.Size.z * Game.Random.Float( -0.5f, 0 ) )
				: foot + Rotation.FromYaw( Game.Random.Float( 360 ) ).Forward * Math.Max( Radius * Game.Random.Float( 0.2f, 0.7f ), 40 );
			if ( project( aim ) is not { } spot ) continue;
			var center = spot + middle;
			if ( IsMaps ? !Area.Contains( center - foot ) : center.WithZ( 0 ).Distance( foot.WithZ( 0 ) ) > Radius * 0.9f || center.z < foot.z - Below || center.z > foot.z + Height ) continue;
			var room = others.Select( other => other.Distance( spot ) ).DefaultIfEmpty( float.MaxValue ).Min();
			if ( best is not { } so || room > so.Room ) best = (spot, room);
		}
		return best?.Spot;
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost ) return;
		if ( !InPlay )
		{
			(Progress, State, Present, _lastTick) = (0, States.Idle, 0, -1);
			return;
		}
		var counts = new Dictionary<FlagSide, int>();
		var older = true;
		foreach ( var person in People( Scene ) )
			if ( SideOf( person ) is { } side && side != FlagSide.Neutral && Holds( person ) )
			{
				// A soldier who only stands about takes nothing from a side at peace with theirs. A player may mean to.
				if ( side != Owner && AtPeace( side, Owner ) && person.GetComponent<Soldier>().IsValid() ) continue;
				counts[side] = counts.GetValueOrDefault( side ) + 1;
				if ( side != Owner ) older &= person.GetComponent<Soldier>()?.Army?.IsOlder == true;
			}
		// The Soviets don't fight either side of the newer war, so neither would ever leave if they were in each other's way.
		if ( counts.ContainsKey( FlagSide.US ) || counts.ContainsKey( FlagSide.VC ) ) counts.Remove( FlagSide.Soviet );
		Present = counts.Values.Sum();

		var defended = Owner != FlagSide.Neutral && counts.ContainsKey( Owner );
		var attackers = counts.Keys.Where( side => side != Owner ).ToArray();
		// Game time, not fixed steps: a busy machine drops steps, and the game counts its capture times in seconds.
		var dt = _lastTick < 0 ? 0 : Math.Clamp( Time.Now - _lastTick, 0, 0.5f );
		_lastTick = Time.Now;

		if ( attackers.Length == 0 )
		{
			// Its own side alone wipes out what an enemy had done; nobody there lets it run back.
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

	[Rpc.Broadcast( NetFlags.HostOnly )]
	void Announce( bool neutralized, FlagSide owner, FlagSide previous, FlagSide by )
	{
		if ( Application.IsDedicatedServer || LocalPlayer( Scene ) is not { } player || player.WorldPosition.Distance( WorldPosition ) > Hearing ) return;
		var mine = OfPlayer( player );
		var sound = neutralized ? previous == mine ? "cp_lost" : "cp_neutralized" : "cp_captured";
		Play( sound );
		var text = neutralized ? $"Flag {Letter} has been neutralized by the {NameOf( by )}." : $"The {NameOf( owner )} have captured flag {Letter}.";
		Hint.Show( Scene, text, ColorOf( neutralized ? by : owner ) );
	}

	void Play( string name )
	{
		var file = SoundFile.Load( $"mount://{MountName}/sound/events/{name}.wav.vsnd" );
		if ( file.IsValid() ) Sound.Play( new SoundEvent { UI = true, Sounds = [file] } );
	}

	static PlayerController LocalPlayer( Scene scene ) => scene.GetAllComponents<PlayerController>().FirstOrDefault( x => !x.IsProxy );

	protected override void OnUpdate()
	{
		TellHost();
		if ( !InPlay ) return;
		Dress();
		if ( Application.IsDedicatedServer ) return;
		var player = LocalPlayer( Scene );
		if ( !player.IsValid() ) return;
		// The game sounds the start of a capture for its own side's men in the area.
		var inside = Holds( player.GameObject );
		if ( inside && State is States.Capturing or States.Neutralizing && _heard is not (States.Capturing or States.Neutralizing) && Capturer is FlagSide.US or FlagSide.VC )
			Play( Capturer == FlagSide.US ? "cp_capturing_us" : "cp_capturing_vc" );
		_heard = inside ? State : States.Idle;
		if ( Nearest( player ) == this ) DrawHud( player, inside );
	}

	/// <summary>Only the closest flag in range draws, so that two flags side by side don't write over each other.</summary>
	CaptureFlag Nearest( PlayerController player ) => Scene.GetAllComponents<CaptureFlag>()
		.Where( flag => flag.InPlay && flag.WorldPosition.WithZ( 0 ).Distance( player.WorldPosition.WithZ( 0 ) ) <= flag.Radius * HudRange )
		.OrderBy( flag => flag.WorldPosition.Distance( player.WorldPosition ) ).FirstOrDefault();

	void Dress()
	{
		if ( !Renderer.IsValid() && MapFlag.IsValid() ) Renderer = MapFlag.GetComponentInChildren<SkinnedModelRenderer>( true );
		if ( !Renderer.IsValid() || Renderer.Model is not { IsError: false } model ) return;
		_newer ??= model;
		var older = Owner is FlagSide.German or FlagSide.Soviet || IsOlder && Owner == FlagSide.US;
		if ( older && _older is null ) SeekOlder( _newer.ResourcePath );
		// Without the older cloth, the newer war's stands in for it.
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

	/// <summary>The skins of the flags' models for the Second World War. Those have one for no one as well, as the newer ones do.</summary>
	const int OlderUsSkin = 0, GermanSkin = 1, SovietSkin = 3;

	/// <summary>Loads the Second World War's model of this kind of flag. The game has one of its tripod and one of its pole.</summary>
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

		// The game's own words for what happens in the area.
		var (note, color) = State switch
		{
			States.Capturing => ($"CAPTURING  ({NameOf( Capturer )})", ColorOf( Capturer )),
			States.Neutralizing => ($"NEUTRALIZING  ({NameOf( Capturer )})", ColorOf( Capturer )),
			States.Blocked => ("CAPTURE BLOCKED", new Color( 1, 0.8f, 0.2f )),
			States.TooFew => ("NOT ENOUGH PEOPLE", new Color( 1, 0.8f, 0.2f )),
			_ when Progress > 0 => ("PROGRESS RUNNING BACK", Color.White.WithAlpha( 0.8f )),
			_ => (Owner == FlagSide.Neutral ? "Stand by the flag to capture it" : Owner == mine ? "Held by your side" : "Stand by the flag to take it", Color.White.WithAlpha( 0.8f ))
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
		painter.Text( $"You fight for the {NameOf( mine )}  (mcv_team us / vc)", new Rect( top.x - 190 * scale, top.y + 56 * scale, 380 * scale, 20 * scale ) );
	}

	/// <summary>
	/// Lets one of a map's own flags be captured. It hangs beside the flag, which every machine shows by its own setting, as what it
	/// knows has to reach them all.
	/// </summary>
	/// <param name="area">The box to take it from, about the flag.</param>
	internal static void AddTo( GameObject world, GameObject shown, string mount, MapEntity point, MapEntity zone, BBox area )
	{
		var letter = ((char)('A' + Math.Clamp( point.Integer( "point_default_letter" ), 0, 25 ))).ToString();
		var obj = new GameObject( world, false, $"Control point {letter}" ) { LocalPosition = point.Vector( "origin" ), NetworkMode = NetworkMode.Object };
		var flag = obj.AddComponent<CaptureFlag>();
		(flag.IsMaps, flag.Area, flag.MountName, flag.MapFlag, flag.Letter) = (true, area, mount, shown, letter);
		flag.UsSkin = point.Integer( "point_captured_us_skin", flag.UsSkin );
		flag.VcSkin = point.Integer( "point_captured_vc_skin", flag.VcSkin );
		flag.NeutralSkin = point.Integer( "point_neutral_skin", flag.NeutralSkin );
		// 0 is the US, 1 the Viet Cong and 2 no one, as the skins are.
		flag.StartingOwner = point.Integer( "point_default_owner", 2 ) switch { 0 => FlagSide.US, 1 => FlagSide.VC, _ => FlagSide.Neutral };
		flag.CaptureTime = zone.Number( "point_time_for_capture", flag.CaptureTime );
		flag.NeutralizeTime = zone.Number( "point_time_for_neutralize", flag.NeutralizeTime );
		flag.PeopleNeeded = Math.Max( zone.Integer( "point_players_needed", 1 ), 1 );
		// How near the flag its state shows on the screen.
		flag.Radius = new[] { area.Mins, area.Maxs }.Max( corner => corner.WithZ( 0 ).Length );
		obj.Enabled = true;
	}

	/// <summary>A flag to spawn: the game's flag model, with its skins for each side.</summary>
	internal static EntityDefinition Definition( string mount, string name, string title, string model, (int Us, int Vc, int Neutral) skins ) =>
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
			}
		};
}
