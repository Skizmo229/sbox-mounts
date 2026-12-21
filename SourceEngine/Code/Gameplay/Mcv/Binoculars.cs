using System;

namespace Source1.Mcv;

/// <summary>Binoculars, raised with attack2. A radio operator's call a strike on what they look at with attack1.</summary>
public sealed class Binoculars : Firearm
{
	[Property] public Strike.Kinds Support { get; set; }
	/// <summary>A side's own binoculars, which change between strikes, <see cref="Support"/> first.</summary>
	[Property] public bool ChangesStrike { get; set; }
	[Sync] public int StrikeChoice { get; set; }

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
		Hint.Show( Scene, $"{Chosen} strike" );
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		// Held to the eyes, they'd fill the view with their own eyepieces.
		if ( ViewModel.IsValid() ) ViewModel.Tags.Set( "sniper_scoped", Aim > 0.9f );
	}

	public override bool CanPrimaryAttack() => Chosen != Strike.Kinds.None && Aim > 0.9f && base.CanPrimaryAttack();

	public override void PrimaryAttack()
	{
		var spot = Scene.Trace.Ray( AimRay, 30000 ).IgnoreGameObjectHierarchy( AimIgnoreRoot ).WithoutTags( "trigger", "projectile" ).Run();
		SetNextFire( 1 );
		if ( ChangesStrike && _nextStrike > 0 )
		{
			Hint.Show( Scene, $"Next strike available in {MathF.Ceiling( _nextStrike.Relative )} seconds" );
			DryFire();
			return;
		}
		// A side's own binoculars are limited by the wait, and the others by how many calls they carry.
		if ( !spot.Hit || spot.HasTag( "source1_sky" ) || !Strike.Open( Scene, spot.EndPosition ) || !ChangesStrike && !TakePrimaryAmmo( 1 ) )
		{
			DryFire();
			return;
		}
		Call( spot.EndPosition, Chosen );
		if ( ChangesStrike ) _nextStrike = Cooldown;
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	void Call( Vector3 target, Strike.Kinds kind ) => Strike.Call( kind, target, AttackInstigator, MountContent.OfWeapon( this ) );
}

/// <summary>Shells or bombs falling around a point for some seconds. The game keeps its numbers in code, so these are estimates.</summary>
[Hide]
public sealed class Strike : Component
{
	public enum Kinds { None, Artillery, Barrage, Napalm, Phosphorus }
	Kinds _kind;
	GameObject _attacker;
	string _mount;
	int _left;
	TimeUntil _next;

	static (int Count, float Interval, float Radius, string Incoming) Plan( Kinds kind ) => kind switch
	{
		Kinds.Barrage => (14, 0.8f, 550, "BarrageStrike.IncomingMortar"),
		Kinds.Napalm => (8, 0.2f, 450, "NapalmStrike.Incoming"),
		Kinds.Phosphorus => (6, 0.7f, 450, "AirStrike.Incoming"),
		_ => (8, 1.1f, 500, "AirStrike.Incoming")
	};

	static SceneTrace Sky( Scene scene, Vector3 from, float height ) =>
		scene.Trace.Ray( from, from + Vector3.Up * height ).WithoutTags( "trigger", "projectile", "player", "npc" );

	/// <summary>Nothing falls on a target with a roof over it.</summary>
	internal static bool Open( Scene scene, Vector3 target )
	{
		var up = Sky( scene, target + Vector3.Up * 8, 20000 ).Run();
		return !up.Hit || up.HasTag( "source1_sky" );
	}

	internal static void Call( Kinds kind, Vector3 target, GameObject attacker, string mount )
	{
		var go = new GameObject( true, "Strike" );
		go.NetworkMode = NetworkMode.Never;
		go.WorldPosition = target;
		var strike = go.AddComponent<Strike>();
		var plan = Plan( kind );
		(strike._kind, strike._attacker, strike._mount, strike._left, strike._next) = (kind, attacker, mount, plan.Count, 4);
		Announce( target, plan.Incoming, mount );
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	static void Announce( Vector3 target, string sound, string mount )
	{
		if ( !Application.IsDedicatedServer && Sounds.Sound( sound, mount ) is { } incoming ) Sound.Play( incoming, target + Vector3.Up * 200 );
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || _next > 0 ) return;
		if ( _left-- <= 0 )
		{
			GameObject.Destroy();
			return;
		}
		var plan = Plan( _kind );
		_next = plan.Interval * Game.Random.Float( 0.6f, 1.4f );
		var offset = Game.Random.VectorInCircle( plan.Radius );
		var above = WorldPosition + new Vector3( offset.x, offset.y, 64 );
		var start = Sky( Scene, above, 3000 ).Run().EndPosition + Vector3.Down * 8;
		var (damage, radius) = _kind == Kinds.Artillery ? (250, 450) : (150, 350);
		var round = Projectile.Spawn<ExplosiveRound>( _attacker, _mount, start, Vector3.Down * 3000, damage, radius, "models/weapons/shells/gren.mdl" );
		round.Family = _kind switch { Kinds.Artillery => "artillery", Kinds.Barrage => "mortarshell", _ => "phosphorus" };
		round.BlastSound = _kind == Kinds.Barrage ? "BarrageStrike.MortarStrikeExplode" : null;
		round.IgniteRadius = _kind switch { Kinds.Napalm => 400, Kinds.Phosphorus => 300, _ => 0 };
		if ( _kind != Kinds.Napalm ) return;
		var ground = Scene.Trace.Ray( start, above + Vector3.Down * 2000 ).WithoutTags( "trigger", "projectile", "player", "npc" ).Run();
		if ( ground.Hit ) GroundFire.Ignite<Csgo.Inferno>( ground.EndPosition + Vector3.Up, _attacker, _mount );
	}
}
