using System;

namespace Source1.Mcv;

/// <summary>
/// A strike that has been called: shells or bombs that fall around a point for some seconds. The game's own table of strikes (server.dll)
/// says how many there are, how far apart they fall in time and space, how hard they hit, and what is heard and seen of them.
/// </summary>
[Hide]
public sealed class Strike : Component
{
	public enum Kinds { None, Artillery, Barrage, Napalm, Phosphorus }
	Kinds _kind;
	/// <summary>Who called the strike.</summary>
	GameObject _attacker;
	string _mount;
	/// <summary>How many rounds are left to fall, and how many have been dropped.</summary>
	int _left, _fired;
	/// <summary>The direction in which a barrage creeps, level with the ground.</summary>
	Vector3 _forward;
	/// <summary>When the next round is dropped, when the radio call is heard, and when the planes for the next bomb are heard.</summary>
	TimeUntil _next, _announce, _whistle;
	/// <summary>Whether the radio call has been heard, and whether planes are still to be heard.</summary>
	bool _announced, _whistling;
	/// <summary>
	/// The burning pieces of the phosphorus bomb that is falling: the seconds until it lands, the place, and the ground's normal there.
	/// Null while there is none.
	/// </summary>
	(float After, Vector3 At, Vector3 Normal)? _pieces;
	TimeSince _sincePieces;

	const ConVarFlags Setting = ConVarFlags.Saved | ConVarFlags.Replicated | ConVarFlags.Server | ConVarFlags.GameSetting;

	// The settings of the creeping barrage. Every default is from the game's own mortar strike. Its first shell lands 6 s after the call,
	// and the radio call is heard after 1 s. Shell n lands n steps further along the caller's line of sight, scattered by up to 0.7 of a
	// step either way.
	[Group( "Military Conflict: Vietnam" ), Range( 1, 30 ), Step( 1 )]
	[ConVar( "mcv_barrage_shells", Setting, Help = "Shells in a creeping barrage." )]
	public static int BarrageShells { get; set; } = 7;
	[Group( "Military Conflict: Vietnam" ), Range( 0, 2000 ), Step( 1 )]
	[ConVar( "mcv_barrage_step", Setting,
		Help = "Units each creeping barrage shell lands beyond the one before, along the caller's line of sight." )]
	public static float BarrageStep { get; set; } = 384;
	[Group( "Military Conflict: Vietnam" ), Range( 0, 1000 ), Step( 0.1f )]
	[ConVar( "mcv_barrage_spread", Setting,
		Help = "Units a creeping barrage shell may land to either side of, and before or past, its step." )]
	public static float BarrageSpread { get; set; } = 268.8f;
	[Group( "Military Conflict: Vietnam" ), Range( 0, 30 ), Step( 0.1f )]
	[ConVar( "mcv_barrage_delay", Setting, Help = "Seconds from the call to the creeping barrage's first shell." )]
	public static float BarrageDelay { get; set; } = 6;
	[Group( "Military Conflict: Vietnam" ), Range( 0, 5 ), Step( 0.05f )]
	[ConVar( "mcv_barrage_gap_min", Setting, Help = "Fewest seconds between creeping barrage shells." )]
	public static float BarrageGapMin { get; set; } = 0.4f;
	[Group( "Military Conflict: Vietnam" ), Range( 0, 5 ), Step( 0.05f )]
	[ConVar( "mcv_barrage_gap_max", Setting, Help = "Most seconds between creeping barrage shells." )]
	public static float BarrageGapMax { get; set; } = 0.6f;
	[Group( "Military Conflict: Vietnam" ), Range( 0, 1000 ), Step( 1 )]
	[ConVar( "mcv_barrage_damage", Setting, Help = "Damage at the centre of a creeping barrage shell's blast." )]
	public static float BarrageDamage { get; set; } = 125;
	[Group( "Military Conflict: Vietnam" ), Range( 0, 2000 ), Step( 1 )]
	[ConVar( "mcv_barrage_radius", Setting, Help = "Radius in units of a creeping barrage shell's blast." )]
	public static float BarrageRadius { get; set; } = 384;

	/// <summary>What the player reads as the name of a strike.</summary>
	internal static string Title( Kinds kind ) => kind switch
	{
		Kinds.Barrage => "Creeping Barrage Strike",
		Kinds.Phosphorus => "Phosphorus Strike",
		_ => $"{kind} Strike"
	};

	/// <summary>
	/// The numbers of one kind of strike, from the game's table. After each round, a random wait between the two limits is picked. The next
	/// round is dropped after that wait, plus the part of the wait over 0.99 s.
	/// </summary>
	/// <param name="Count">How many rounds fall.</param>
	/// <param name="WaitMin">The shortest wait, in seconds.</param>
	/// <param name="WaitMax">The longest wait, in seconds.</param>
	/// <param name="Scatter">How far each round may land from its mark along each axis, in units.</param>
	/// <param name="Damage">The damage at the middle of each blast.</param>
	/// <param name="Radius">How far each blast reaches, in units.</param>
	/// <param name="Family">The game's name for the particle effects of the blast.</param>
	/// <param name="Blast">The sound of the blast, or null for the usual one of its family.</param>
	/// <param name="Burns">Whether the blast sets things on fire.</param>
	/// <param name="Incoming">The sound of the radio call.</param>
	readonly record struct Plan(
		int Count, float WaitMin, float WaitMax, float Scatter, float Damage, float Radius,
		string Family, string Blast, bool Burns, string Incoming );

	static Plan PlanOf( Kinds kind ) => kind switch
	{
		// A single bomb falls on the mark, and the fire it starts does the rest.
		Kinds.Napalm => new( 1, 0, 0, 0, 175, 384, "napamstrike_main", null, true, "NapalmStrike.Incoming" ),
		Kinds.Phosphorus => new( 1, 0, 0, 0, 175, 384,
			"phosphorus", "PhosphorusStrike.PhosphorusBombExplode", true, "PhosphorusStrike.Incoming" ),
		Kinds.Barrage => new(
			Math.Max( BarrageShells, 1 ),
			Math.Max( Math.Min( BarrageGapMin, BarrageGapMax ), 0 ),
			Math.Max( Math.Max( BarrageGapMin, BarrageGapMax ), 0 ),
			BarrageSpread, BarrageDamage, BarrageRadius,
			"mortarshell", "BarrageStrike.MortarStrikeExplode", false, "BarrageStrike.Incoming" ),
		_ => new( 5, 1.48f, 2.02f, 544, 150, 544, "artillery", null, false, "Airstrike.IncomingIntro" )
	};

	/// <summary>Seconds from the call until the first round is dropped, and until the radio call is heard.</summary>
	const float FirstRound = 6, CallHeard = 1;
	/// <summary>How far above the ground rounds start to fall, in units, and how fast they fall, in units a second.</summary>
	const float DropHeight = 3000, FallSpeed = 3000;

	/// <summary>A trace straight up that only the world and the sky stop.</summary>
	static SceneTrace Sky( Scene scene, Vector3 from, float height ) =>
		scene.Trace.Ray( from, from + Vector3.Up * height ).WithoutTags( "trigger", "projectile", "player", "npc", "playerclip" );

	/// <summary>
	/// The place at <paramref name="height"/> above a point, or just under the sky if that is lower. It looks through any roofs and floors
	/// in between.
	/// </summary>
	static Vector3 OpenSky( Scene scene, Vector3 from, float height )
	{
		var top = from.z + height;
		var at = from;
		for ( var i = 0; i < 64 && at.z < top; i++ )
		{
			var up = Sky( scene, at, top - at.z ).Run();
			if ( !up.Hit ) return at.WithZ( top );
			if ( up.HasTag( "source1_sky" ) ) return up.EndPosition + Vector3.Down * 8;
			// The trace has met a roof. This goes on above it, a little at a time while it's inside of the roof.
			at = up.EndPosition + Vector3.Up * (up.StartedSolid ? 16 : 1);
		}
		return at.WithZ( Math.Min( at.z, top ) );
	}

	/// <summary>On the host: starts a strike.</summary>
	/// <param name="kind">The kind of strike.</param>
	/// <param name="target">The mark that the rounds fall around.</param>
	/// <param name="attacker">Who called it.</param>
	/// <param name="mount">The name of the mount that has its sounds and models.</param>
	internal static void Call( Kinds kind, Vector3 target, GameObject attacker, string mount )
	{
		var go = new GameObject( true, "Strike" );
		go.NetworkMode = NetworkMode.Never;
		go.WorldPosition = target;
		var strike = go.AddComponent<Strike>();
		(strike._kind, strike._attacker, strike._mount, strike._left) = (kind, attacker, mount, PlanOf( kind ).Count);
		strike._next = kind == Kinds.Barrage ? Math.Max( BarrageDelay, 0 ) : FirstRound;
		strike._announce = CallHeard;
		// A barrage creeps away from whoever called it. If they stand right on the mark, it goes in a random direction.
		var away = attacker.IsValid() ? (target - attacker.WorldPosition).WithZ( 0 ) : Vector3.Zero;
		strike._forward = away.Length >= 1 ? away.Normal : Rotation.FromYaw( Game.Random.Float( 360 ) ).Forward;
	}

	/// <summary>Plays the sound of a strike that is coming in, a little above the mark, on every machine.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	static void Announce( Vector3 target, string sound, string mount )
	{
		KillIcon.Ready( KillIcon.Artillery, KillIcon.Barrage, KillIcon.Napalm, KillIcon.Phosphorus );
		if ( Application.IsDedicatedServer ) return;
		if ( Sounds.Sound( sound, mount ) is { } incoming ) Sound.Play( incoming, target + Vector3.Up * 200 );
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost ) return;
		var plan = PlanOf( _kind );
		PlayIncoming( plan );
		// The burning pieces fly when the bomb they are from has landed.
		if ( _pieces is { } pieces && _sincePieces >= pieces.After )
		{
			_pieces = null;
			PhosphorusBit.Throw( _attacker, _mount, pieces.At, pieces.Normal, plan.Radius );
		}
		if ( _next > 0 || _pieces is not null ) return;
		if ( _left-- <= 0 )
		{
			GameObject.Destroy();
			return;
		}

		var wait = Game.Random.Float( plan.WaitMin, plan.WaitMax );
		var extra = Math.Max( wait - 0.99f, 0 );
		_next = extra + wait;
		// The planes of the next bomb are heard as many seconds before it as the wait is long.
		if ( _kind == Kinds.Artillery && _left > 0 ) (_whistle, _whistling) = (extra, true);
		DropRound( plan );
	}

	/// <summary>
	/// Plays the radio call when its time has come, and the sound of the planes before each bomb of an air strike but the first.
	/// </summary>
	void PlayIncoming( in Plan plan )
	{
		if ( !_announced && _announce <= 0 )
		{
			_announced = true;
			Announce( WorldPosition, plan.Incoming, _mount );
		}
		if ( _whistling && _whistle <= 0 )
		{
			_whistling = false;
			Announce( WorldPosition, "Airstrike.Incoming", _mount );
		}
	}

	/// <summary>Drops the next round near the mark, or near the next step of a barrage.</summary>
	void DropRound( in Plan plan )
	{
		var scatter = new Vector3( Game.Random.Float( -1, 1 ), Game.Random.Float( -1, 1 ) ) * plan.Scatter;
		var offset = _kind == Kinds.Barrage ? _forward * (_fired * BarrageStep) + scatter : scatter;
		_fired++;
		var above = WorldPosition + new Vector3( offset.x, offset.y, 64 );
		// If the mark is under a roof, the round still falls from the open sky. As in the game, it lands on the roof and not in the room.
		var start = OpenSky( Scene, above, DropHeight );
		var round = Projectile.Spawn<ExplosiveRound>( _attacker, _mount, start, Vector3.Down * FallSpeed, plan.Damage, plan.Radius,
			"models/weapons/shells/gren.mdl" );
		round.Family = plan.Family;
		var picture = _kind switch
		{
			Kinds.Napalm => KillIcon.Napalm,
			Kinds.Phosphorus => KillIcon.Phosphorus,
			Kinds.Barrage => KillIcon.Barrage,
			_ => KillIcon.Artillery
		};
		KillIcon.Give( round.GameObject, picture );
		round.BlastSound = plan.Blast;
		round.IgniteRadius = plan.Burns ? plan.Radius : 0;
		round.Tremor = (_kind switch { Kinds.Napalm => 4, Kinds.Phosphorus => 3, Kinds.Barrage => 1.7f, _ => 2 }, 32, 0.7f);
		if ( _kind is Kinds.Napalm or Kinds.Phosphorus ) StartFire( start, above, picture );
	}

	/// <summary>Has a napalm bomb leave a fire on the ground, and gets the burning pieces of a phosphorus bomb ready.</summary>
	/// <param name="start">Where the bomb starts to fall.</param>
	/// <param name="above">A point just above the place it falls to.</param>
	/// <param name="picture">The picture that kill notices show for the fire.</param>
	void StartFire( Vector3 start, Vector3 above, string picture )
	{
		var ground = Scene.Trace.Ray( start, above + Vector3.Down * 2000 )
			.WithoutTags( "trigger", "projectile", "player", "npc", "playerclip" ).Run();
		if ( !ground.Hit ) return;
		if ( _kind == Kinds.Napalm )
		{
			var fire = GroundFire.Ignite<NapalmFire>( ground.EndPosition + Vector3.Up, _attacker, _mount );
			KillIcon.Give( fire.GameObject, picture );
		}
		// The bomb still has to fall to the ground before its pieces fly.
		else (_pieces, _sincePieces) = ((ground.Distance / FallSpeed, ground.EndPosition, ground.Normal), 0);
	}
}
