using System;
using FlagSide = Source1.Mcv.Teams.FlagSide;
using static Source1.Mcv.Teams;

namespace Source1.Mcv;

/// <summary>
/// A flag of the game's conquest mode, by the rules of the game's server. Players, soldiers and zombies take it by standing beside it. An
/// enemy's flag is first brought down to neutral and then raised for the side beside it, each in its own time. Anyone of the side that
/// holds the flag, or of a second side, blocks the capture. One person more than needed cuts the time to 75%, and two or more cut it to
/// 50%. The host runs the capture, and every machine draws the flag and its state on the screen.
/// </summary>
[Title( "MCV Capture Flag" ), Category( "Source Engine" ), Icon( "flag" )]
public sealed partial class CaptureFlag : Component
{
	/// <summary>What is happening to the flag.</summary>
	public enum States { Idle, Held, Capturing, Neutralizing, Blocked, TooFew }

	/// <summary>The share of the progress that is lost each second once everyone has left, as in the game.</summary>
	const float ProgressDecayRate = 0.1f;
	/// <summary>How far the area goes down below the flag's foot, in inches.</summary>
	const float AreaDepth = 32;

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
	[Property] public bool IsMapFlag { get; set; }
	/// <summary>The flag that the map has here. It only has a renderer once it has been shown.</summary>
	[Property] public GameObject MapFlagObject { get; set; }
	/// <summary>The box that a map wants its flag taken from, relative to the flag. It replaces the circle.</summary>
	[Property] public BBox CaptureArea { get; set; }

	/// <summary>The letter that the flag is called by.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost )] public string Letter { get; set; } = "A";

	/// <summary>The side that holds the flag when it is placed. Changing this while playing gives the flag to that side at once.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Change( nameof( OnStartingOwnerChanged ) )]
	public FlagSide StartingOwner { get; set; } = FlagSide.Neutral;

	/// <summary>
	/// How far from the pole someone counts as standing beside the flag, in inches. The game's areas are boxes, most of them 300 to 900
	/// inches across. For a map's own flag, this only says from how near its state shows on the screen.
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
	/// Whether an enemy's flag has to be brought down first. If not, it goes straight to the side that takes it (the game's
	/// capture_area_no_neutralize).
	/// </summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost )] public bool MustNeutralize { get; set; } = true;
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
	[Sync( SyncFlags.FromHost )] public bool IsWw2Flag { get; private set; }
	/// <summary>How far the flag has been brought down or raised, from 0 to 1.</summary>
	[Sync( SyncFlags.FromHost )] public float Progress { get; private set; }
	[Sync( SyncFlags.FromHost )] public States State { get; private set; }
	/// <summary>How many people are beside the flag, of all sides.</summary>
	[Sync( SyncFlags.FromHost )] public int PeoplePresent { get; private set; }

	internal bool CanBeCaptured => !IsMapFlag || MapObjectives.ShowFlags;

	bool _started;
	/// <summary>-1 before the first update.</summary>
	float _lastUpdateTime = -1;
	/// <summary>In the last frame. Idle if the player at this screen wasn't beside the flag.</summary>
	States _lastStateInside;

	protected override void OnStart()
	{
		if ( Networking.IsHost && !_started ) Owner = StartingOwner;
		_started = true;
	}

	void OnStartingOwnerChanged( FlagSide previous, FlagSide owner )
	{
		if ( !_started || !Networking.IsHost ) return;
		Owner = owner;
		IsWw2Flag = false;
		Progress = 0;
	}

	protected override void OnUpdate()
	{
		if ( !CanBeCaptured ) return;
		UpdateAppearance();
		if ( Application.IsDedicatedServer ) return;
		var player = FindLocalPlayer( Scene );
		if ( !player.IsValid() ) return;
		// The game has a sound for the start of a capture, for people of its own two sides beside the flag.
		var inside = IsInArea( player.GameObject );
		var starts = State is States.Capturing or States.Neutralizing && _lastStateInside is not (States.Capturing or States.Neutralizing);
		if ( inside && starts && Capturer is FlagSide.US or FlagSide.VC )
			PlayLocalSound( Capturer == FlagSide.US ? "cp_capturing_us" : "cp_capturing_vc" );
		_lastStateInside = inside ? State : States.Idle;
		if ( FindHudFlag( player ) == this ) DrawHud( player, inside );
	}

	/// <summary>Moves the progress on, and gives the flag to whoever has taken it. Runs on the host.</summary>
	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost ) return;
		if ( !CanBeCaptured )
		{
			(Progress, State, PeoplePresent, _lastUpdateTime) = (0, States.Idle, 0, -1);
			return;
		}
		var (counts, attackersAreWw2) = CountPeople();
		PeoplePresent = counts.Values.Sum();

		var isDefended = Owner != FlagSide.Neutral && counts.ContainsKey( Owner );
		var attackers = counts.Keys.Where( side => side != Owner ).ToArray();
		// By the game's time and not by fixed steps, of which a busy computer skips some.
		var deltaTime = _lastUpdateTime < 0 ? 0 : Math.Clamp( Time.Now - _lastUpdateTime, 0, 0.5f );
		_lastUpdateTime = Time.Now;

		if ( attackers.Length == 0 )
		{
			// The side that holds the flag undoes an enemy's progress at once. If nobody is there, it runs back.
			if ( isDefended ) Progress = 0;
			else Progress = DropsProgress ? 0 : Math.Max( Progress - ProgressDecayRate * deltaTime, 0 );
			State = isDefended || Owner != FlagSide.Neutral ? States.Held : States.Idle;
			return;
		}
		if ( isDefended || attackers.Length > 1 )
		{
			State = States.Blocked;
			return;
		}

		var attacker = attackers[0];
		var attackerCount = counts[attacker];
		if ( attackerCount < PeopleNeeded )
		{
			State = States.TooFew;
			return;
		}
		var timeScale = (attackerCount - PeopleNeeded) switch { 0 => 1f, 1 => 0.75f, _ => 0.5f };
		if ( Capturer != attacker ) Progress = 0;
		Capturer = attacker;

		var isNeutralizing = Owner != FlagSide.Neutral && MustNeutralize;
		State = isNeutralizing ? States.Neutralizing : States.Capturing;
		Progress += deltaTime / (Math.Max( isNeutralizing ? NeutralizeTime : CaptureTime, 0.1f ) * timeScale);
		if ( Progress < 1 ) return;

		Progress = 0;
		var previous = Owner;
		Owner = isNeutralizing ? FlagSide.Neutral : attacker;
		IsWw2Flag = !isNeutralizing && attackersAreWw2;
		Announce( isNeutralizing, Owner, previous, attacker );
	}

	/// <summary>Counts the people beside the flag by side, and tells whether all attackers are soldiers of the Second World War.</summary>
	(Dictionary<FlagSide, int> Counts, bool AttackersAreWw2) CountPeople()
	{
		var counts = new Dictionary<FlagSide, int>();
		var attackersAreWw2 = true;
		foreach ( var person in FindMembers( Scene ) )
		{
			if ( GetCaptureTeam( person ) is not { } side || side == FlagSide.Neutral || !IsInArea( person ) ) continue;
			// A soldier who only passes by takes nothing from a side that theirs is at peace with. A player may want to.
			if ( side != Owner && AreAtPeace( side, Owner ) && person.GetComponent<Soldier>().IsValid() ) continue;
			counts[side] = counts.GetValueOrDefault( side ) + 1;
			if ( side != Owner ) attackersAreWw2 &= person.GetComponent<Soldier>()?.Army?.IsWw2 == true;
		}
		// The Soviets fight neither side of the Vietnam War. If they blocked each other, both would stand there forever. So the Soviets give
		// way to them, except at a flag of their own.
		if ( Owner != FlagSide.Soviet && (counts.ContainsKey( FlagSide.US ) || counts.ContainsKey( FlagSide.VC )) )
			counts.Remove( FlagSide.Soviet );
		return (counts, attackersAreWw2);
	}

	/// <summary>Whether someone stands beside the flag.</summary>
	public bool IsInArea( GameObject person ) => IsInArea( CombatNpc.Body( person ).Center, Radius );

	/// <param name="radius">How far from the pole the body may be. Doesn't matter for a map's flag, which has a box.</param>
	bool IsInArea( Vector3 bodyCenter, float radius )
	{
		var foot = WorldPosition;
		if ( IsMapFlag ) return CaptureArea.Contains( bodyCenter - foot );
		return bodyCenter.WithZ( 0 ).Distance( foot.WithZ( 0 ) ) <= radius
			&& bodyCenter.z >= foot.z - AreaDepth && bodyCenter.z <= foot.z + Height;
	}

	/// <summary>
	/// A random place to take the flag from, as far as possible from those that others have chosen. Null if nobody can stand beside the
	/// flag.
	/// </summary>
	/// <param name="projectToNavMesh">Finds the nearest place that someone can walk to.</param>
	internal Vector3? FindCaptureSpot( Func<Vector3, Vector3?> projectToNavMesh, IReadOnlyList<Vector3> takenSpots )
	{
		const int Tries = 12;
		// From a soldier's feet to the center of their body.
		var bodyCenter = Vector3.Up * 36;
		(Vector3 Spot, float Room)? best = null;
		for ( var i = 0; i < Tries; i++ )
		{
			if ( projectToNavMesh( PickPointInArea() ) is not { } spot || !IsInArea( spot + bodyCenter, Radius * 0.9f ) ) continue;
			var room = takenSpots.Select( other => other.Distance( spot ) ).DefaultIfEmpty( float.MaxValue ).Min();
			if ( best is not { } so || room > so.Room ) best = (spot, room);
		}
		return best?.Spot;
	}

	Vector3 PickPointInArea()
	{
		if ( IsMapFlag )
			return WorldPosition + CaptureArea.Center + new Vector3(
				CaptureArea.Size.x * Game.Random.Float( -0.4f, 0.4f ),
				CaptureArea.Size.y * Game.Random.Float( -0.4f, 0.4f ),
				CaptureArea.Size.z * Game.Random.Float( -0.5f, 0 ) );
		return WorldPosition + Rotation.FromYaw( Game.Random.Float( 360 ) ).Forward
			* Math.Max( Radius * Game.Random.Float( 0.2f, 0.7f ), 40 );
	}
}
