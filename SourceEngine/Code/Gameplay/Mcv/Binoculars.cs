using System;
using Sandbox.UI;

namespace Source1.Mcv;

/// <summary>Binoculars, raised with attack2. A radio operator's call a strike on what they look at with attack1.</summary>
public sealed class Binoculars : Firearm
{
	[Property] public Strike.Kinds Support { get; set; }
	/// <summary>A side's own binoculars, which change between strikes, <see cref="Support"/> first.</summary>
	[Property] public bool ChangesStrike { get; set; }
	[Sync] public int StrikeChoice { get; set; }

	[Group( "Military Conflict: Vietnam" )]
	[ConVar( "mcv_binoculars_all_strikes", ConVarFlags.Saved | ConVarFlags.Replicated | ConVarFlags.Server | ConVarFlags.GameSetting,
		Help = "US and VC binoculars call all four strikes, instead of air strikes for the US and artillery for the VC." )]
	public static bool AllStrikes { get; set; }

	// The Americans call in aircraft and the Viet Cong their guns. With all of them, a side's own two still come first.
	Strike.Kinds[] Strikes => Support == Strike.Kinds.Napalm
		? AllStrikes ? [Strike.Kinds.Napalm, Strike.Kinds.Phosphorus, Strike.Kinds.Artillery, Strike.Kinds.Barrage] : [Strike.Kinds.Napalm, Strike.Kinds.Phosphorus]
		: AllStrikes ? [Strike.Kinds.Artillery, Strike.Kinds.Barrage, Strike.Kinds.Napalm, Strike.Kinds.Phosphorus] : [Strike.Kinds.Artillery, Strike.Kinds.Barrage];
	internal Strike.Kinds Chosen => !ChangesStrike ? Support : Strikes[StrikeChoice % Strikes.Length];

	// The game's own time between a radio operator's strikes (vietnam_airstrike_cooldown).
	const float Cooldown = 45;
	TimeUntil _nextStrike;

	protected override bool HasChoices => ChangesStrike;
	protected override string OwnChoice => ChangesStrike ? "strike type" : null;

	protected override void Choose()
	{
		StrikeChoice = (StrikeChoice + 1) % Strikes.Length;
		Act( Clip( "ACT_VM_FIREMODE" ), 0.5f );
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		// Held to the eyes, they'd fill the view with their own eyepieces.
		if ( ViewModel.IsValid() ) ViewModel.Tags.Set( "sniper_scoped", Aim > 0.9f );
		// They never reload, so reload alone changes the strike too, as the game's own hint has it.
		if ( LocalPlayer && ChangesStrike && Input.Pressed( "reload" ) && !Input.Down( "use" ) && !Occupied && NextPrimaryFire <= 0 ) Choose();
		ShowStrike();
	}

	protected override void OnHolstered()
	{
		HideStrike();
		base.OnHolstered();
	}

	protected override void OnDisabled()
	{
		HideStrike();
		base.OnDisabled();
	}

	protected override void OnDestroy()
	{
		HideStrike();
		base.OnDestroy();
	}

	public override bool CanPrimaryAttack() => Chosen != Strike.Kinds.None && Aim > 0.9f && base.CanPrimaryAttack();

	/// <summary>Why no strike can be called on what they look at now, in the game's own words, or null if one can.</summary>
	string Refusal( out Vector3 target )
	{
		var spot = Scene.Trace.Ray( AimRay, 30000 ).IgnoreGameObjectHierarchy( AimIgnoreRoot ).WithoutTags( "trigger", "projectile", "playerclip" ).Run();
		target = spot.EndPosition;
		if ( ChangesStrike && _nextStrike > 0 ) return $"Next strike available in {MathF.Ceiling( _nextStrike.Relative )} seconds.";
		// The game takes anything but sky, roofs and walls too: the shells then fall on the roof over the mark.
		if ( !spot.Hit || spot.HasTag( "source1_sky" ) ) return "Invalid Position";
		if ( StrikeBlocker.Covers( Scene, spot.EndPosition ) ) return "Airstrike is blocked here.";
		return null;
	}

	public override void PrimaryAttack()
	{
		SetNextFire( 1 );
		// A side's own binoculars are limited by the wait, and the others by how many calls they carry.
		var refusal = Refusal( out var target );
		if ( refusal is null && !ChangesStrike && !TakePrimaryAmmo( 1 ) ) refusal = "No strikes left";
		if ( refusal is not null )
		{
			Hint.Show( Scene, refusal );
			DryFire();
			return;
		}
		Call( target, Chosen );
		Hint.Show( Scene, $"{Strike.Title( Chosen )} called in" );
		if ( ChangesStrike ) _nextStrike = Cooldown;
	}

	GameObject _readout;
	Label _strikeName, _strikeState, _strikeChange;

	static string Key( string action ) => Input.GetButtonOrigin( action )?.ToUpperInvariant();

	/// <summary>The strike they call, and what to press, under the middle of the screen while they're held, as the game shows it.</summary>
	void ShowStrike()
	{
		if ( !LocalPlayer || Chosen == Strike.Kinds.None || Inventory.IsValid() && Inventory.ActiveItem != this )
		{
			HideStrike();
			return;
		}
		if ( !_readout.IsValid() )
		{
			_readout = new GameObject( Scene, true, "MCV strike readout" ) { NetworkMode = NetworkMode.Never };
			_readout.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
			var column = _readout.AddComponent<ScreenPanel>().AddOverlay();
			column.Style.Top = Length.Percent( 80 );
			column.Style.Height = Length.Auto;
			column.Style.FlexDirection = FlexDirection.Column;
			column.Style.AlignItems = Align.Center;
			_strikeName = Line( column, 22 );
			_strikeState = Line( column, 16 );
			_strikeChange = Line( column, 16 );
		}
		var raised = Aim > 0.9f;
		// The keys can wait while the window under their card tells them.
		var told = WeaponCards.TellsKeys( this );
		var state = !raised ? $"Press [{Key( "attack2" )}] to zoom." : Refusal( out _ ) ?? $"Press [{Key( "attack1" )}] to call it in.";
		_strikeName.Text = Strike.Title( Chosen );
		_strikeState.Text = state;
		_strikeState.Style.Display = raised || !told ? DisplayMode.Flex : DisplayMode.None;
		_strikeChange.Text = $"Press [{Key( "reload" )}] to change strike type.";
		_strikeChange.Style.Display = ChangesStrike && !told ? DisplayMode.Flex : DisplayMode.None;
	}

	static Label Line( Panel parent, int size )
	{
		var line = new Label { Parent = parent };
		line.Style.FontSize = size;
		line.Style.FontWeight = 800;
		line.Style.FontColor = Color.White;
		line.Style.TextAlign = TextAlign.Center;
		line.Style.BackgroundColor = Color.Black.WithAlpha( 0.55f );
		line.Style.PaddingLeft = line.Style.PaddingRight = 12;
		line.Style.PaddingTop = line.Style.PaddingBottom = 4;
		return line;
	}

	void HideStrike()
	{
		if ( _readout.IsValid() ) _readout.Destroy();
		_readout = null;
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	void Call( Vector3 target, Strike.Kinds kind ) => Strike.Call( kind, target, AttackInstigator, MountContent.OfWeapon( this ) );
}

/// <summary>
/// Shells or bombs falling around a point for some seconds, as the game's own strike table (server.dll) has them: how many, how far apart
/// in time and space, how hard they hit and what they're heard and seen as.
/// </summary>
[Hide]
public sealed class Strike : Component
{
	public enum Kinds { None, Artillery, Barrage, Napalm, Phosphorus }
	Kinds _kind;
	GameObject _attacker;
	string _mount;
	int _left, _fired;
	Vector3 _forward;
	TimeUntil _next, _announce, _whistle;
	bool _announced, _whistling;
	(float After, Vector3 At, Vector3 Normal)? _pieces;
	TimeSince _sincePieces;

	const ConVarFlags Setting = ConVarFlags.Saved | ConVarFlags.Replicated | ConVarFlags.Server | ConVarFlags.GameSetting;

	// The creeping barrage. Every default is the game's own mortar strike: its first shell lands 6 s after the call, the radio call is heard
	// after 1 s, and shell n lands n steps further along the caller's line of sight, scattered by up to 0.7 of a step either way.
	[Group( "Military Conflict: Vietnam" ), Range( 1, 30 ), Step( 1 )]
	[ConVar( "mcv_barrage_shells", Setting, Help = "Shells in a creeping barrage." )]
	public static int BarrageShells { get; set; } = 7;
	[Group( "Military Conflict: Vietnam" ), Range( 0, 2000 ), Step( 1 )]
	[ConVar( "mcv_barrage_step", Setting, Help = "Units each creeping barrage shell lands beyond the one before, along the caller's line of sight." )]
	public static float BarrageStep { get; set; } = 384;
	[Group( "Military Conflict: Vietnam" ), Range( 0, 1000 ), Step( 0.1f )]
	[ConVar( "mcv_barrage_spread", Setting, Help = "Units a creeping barrage shell may land to either side of, and before or past, its step." )]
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

	/// <summary>The name a strike is shown by.</summary>
	internal static string Title( Kinds kind ) => kind switch
	{
		Kinds.Barrage => "Creeping Barrage Strike",
		Kinds.Phosphorus => "Phosphorus Strike",
		_ => $"{kind} Strike"
	};

	/// <summary>
	/// One kind of strike, from the game's table: rounds, the random wait r that spaces them (the next lands r after r - 0.99 s, or at once,
	/// so a wait under a second is just r), how far either way each may land from the mark, its blast, and the radio call heard 1 s after
	/// calling it. Every first round lands 6 s after the call.
	/// </summary>
	readonly record struct Plan( int Count, float WaitMin, float WaitMax, float Scatter, float Damage, float Radius, string Family, string Blast, bool Burns, string Incoming );

	static Plan PlanOf( Kinds kind ) => kind switch
	{
		// One bomb on the mark, and the fire it starts does the rest.
		Kinds.Napalm => new( 1, 0, 0, 0, 175, 384, "napamstrike_main", null, true, "NapalmStrike.Incoming" ),
		Kinds.Phosphorus => new( 1, 0, 0, 0, 175, 384, "phosphorus", "PhosphorusStrike.PhosphorusBombExplode", true, "PhosphorusStrike.Incoming" ),
		Kinds.Barrage => new( Math.Max( BarrageShells, 1 ), Math.Max( Math.Min( BarrageGapMin, BarrageGapMax ), 0 ), Math.Max( Math.Max( BarrageGapMin, BarrageGapMax ), 0 ),
			BarrageSpread, BarrageDamage, BarrageRadius, "mortarshell", "BarrageStrike.MortarStrikeExplode", false, "BarrageStrike.Incoming" ),
		_ => new( 5, 1.48f, 2.02f, 544, 150, 544, "artillery", null, false, "Airstrike.IncomingIntro" )
	};

	const float FirstRound = 6, CallHeard = 1;

	static SceneTrace Sky( Scene scene, Vector3 from, float height ) =>
		scene.Trace.Ray( from, from + Vector3.Up * height ).WithoutTags( "trigger", "projectile", "player", "npc", "playerclip" );

	/// <summary>Up to <paramref name="height"/> over a point, or just under the sky, through any roofs and floors between.</summary>
	static Vector3 OpenSky( Scene scene, Vector3 from, float height )
	{
		var top = from.z + height;
		var at = from;
		for ( var i = 0; i < 64 && at.z < top; i++ )
		{
			var up = Sky( scene, at, top - at.z ).Run();
			if ( !up.Hit ) return at.WithZ( top );
			if ( up.HasTag( "source1_sky" ) ) return up.EndPosition + Vector3.Down * 8;
			// Through the roof: on past what it met, a little at a time while inside it.
			at = up.EndPosition + Vector3.Up * (up.StartedSolid ? 16 : 1);
		}
		return at.WithZ( Math.Min( at.z, top ) );
	}

	internal static void Call( Kinds kind, Vector3 target, GameObject attacker, string mount )
	{
		var go = new GameObject( true, "Strike" );
		go.NetworkMode = NetworkMode.Never;
		go.WorldPosition = target;
		var strike = go.AddComponent<Strike>();
		(strike._kind, strike._attacker, strike._mount, strike._left) = (kind, attacker, mount, PlanOf( kind ).Count);
		strike._next = kind == Kinds.Barrage ? Math.Max( BarrageDelay, 0 ) : FirstRound;
		strike._announce = CallHeard;
		// The barrage creeps away from whoever called it, level with the ground. Called from right on top, it goes any way.
		var away = attacker.IsValid() ? (target - attacker.WorldPosition).WithZ( 0 ) : Vector3.Zero;
		strike._forward = away.Length >= 1 ? away.Normal : Rotation.FromYaw( Game.Random.Float( 360 ) ).Forward;
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	static void Announce( Vector3 target, string sound, string mount )
	{
		KillIcon.Ready( KillIcon.Artillery, KillIcon.Barrage, KillIcon.Napalm, KillIcon.Phosphorus );
		if ( !Application.IsDedicatedServer && Sounds.Sound( sound, mount ) is { } incoming ) Sound.Play( incoming, target + Vector3.Up * 200 );
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost ) return;
		var plan = PlanOf( _kind );
		if ( !_announced && _announce <= 0 )
		{
			_announced = true;
			Announce( WorldPosition, plan.Incoming, _mount );
		}
		// The air strike's planes are heard coming in r seconds before each bomb after the first.
		if ( _whistling && _whistle <= 0 )
		{
			_whistling = false;
			Announce( WorldPosition, "Airstrike.Incoming", _mount );
		}
		if ( _pieces is { } pieces && _sincePieces >= pieces.After )
		{
			_pieces = null;
			PhosphorusBit.Throw( _attacker, _mount, pieces.At, pieces.Normal, plan.Radius );
		}
		if ( _next > 0 ) return;
		if ( _pieces is not null ) return;
		if ( _left-- <= 0 )
		{
			GameObject.Destroy();
			return;
		}
		var wait = Game.Random.Float( plan.WaitMin, plan.WaitMax );
		var heard = Math.Max( wait - 0.99f, 0 );
		_next = heard + wait;
		if ( _kind == Kinds.Artillery && _left > 0 ) (_whistle, _whistling) = (heard, true);
		var scatter = new Vector3( Game.Random.Float( -1, 1 ), Game.Random.Float( -1, 1 ) ) * plan.Scatter;
		var offset = _kind == Kinds.Barrage ? _forward * (_fired * BarrageStep) + scatter : scatter;
		_fired++;
		var above = WorldPosition + new Vector3( offset.x, offset.y, 64 );
		// Under a roof it still falls from the open sky, and lands on the roof as in the game, not in the room.
		var start = OpenSky( Scene, above, 3000 );
		var round = Projectile.Spawn<ExplosiveRound>( _attacker, _mount, start, Vector3.Down * 3000, plan.Damage, plan.Radius, "models/weapons/shells/gren.mdl" );
		round.Family = plan.Family;
		var picture = _kind switch { Kinds.Napalm => KillIcon.Napalm, Kinds.Phosphorus => KillIcon.Phosphorus, Kinds.Barrage => KillIcon.Barrage, _ => KillIcon.Artillery };
		KillIcon.Give( round.GameObject, picture );
		round.BlastSound = plan.Blast;
		round.IgniteRadius = plan.Burns ? plan.Radius : 0;
		round.Tremor = (_kind switch { Kinds.Napalm => 4, Kinds.Phosphorus => 3, Kinds.Barrage => 1.7f, _ => 2 }, 32, 0.7f);
		if ( _kind is not (Kinds.Napalm or Kinds.Phosphorus) ) return;
		var ground = Scene.Trace.Ray( start, above + Vector3.Down * 2000 ).WithoutTags( "trigger", "projectile", "player", "npc", "playerclip" ).Run();
		if ( !ground.Hit ) return;
		if ( _kind == Kinds.Napalm ) KillIcon.Give( GroundFire.Ignite<NapalmFire>( ground.EndPosition + Vector3.Up, _attacker, _mount ).GameObject, picture );
		// The pieces go when the shell lands: it falls the rest of the way at its own speed.
		else (_pieces, _sincePieces) = ((ground.Distance / 3000, ground.EndPosition, ground.Normal), 0);
	}
}

/// <summary>
/// The fire a napalm strike leaves: the game's own inferno, spread over the strike's 384 units with 48 to 64 flames. How long each burns and
/// how hard are still CS:GO's inferno's.
/// </summary>
[Hide]
public sealed class NapalmFire : GroundFire
{
	readonly int _flames = Game.Random.Int( 48, 64 );
	protected override int MaxFlames => _flames;
	protected override float Spacing => 42;
	protected override float Lifetime => 7;
	protected override float MaxRange => 384;
	protected override float SpreadDuration => 5;
	protected override float BurnDamage( GameObject target ) => 10;
}

/// <summary>A map's func_airstrike_blocker: a box in which no strike can be called.</summary>
[Hide]
public sealed class StrikeBlocker : Component
{
	[Property] public Vector3 Size { get; set; }

	internal static bool Covers( Scene scene, Vector3 point ) =>
		scene.GetAllComponents<StrikeBlocker>().Any( blocker => BBox.FromPositionAndSize( blocker.WorldPosition, blocker.Size ).Contains( point ) );
}
