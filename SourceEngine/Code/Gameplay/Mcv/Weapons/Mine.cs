using System;
using FlagSide = Source1.Mcv.Teams.FlagSide;

namespace Source1.Mcv;

/// <summary>
/// A mine with a tripwire. Three seconds after it is set, it explodes when anyone crosses its wire, even its owner, and when anyone shoots
/// it. It spares the others on the side it was set for, who can do both safely, and rats, which run under the wire. Anyone who gets to the
/// mine can take it away with the use key.
/// </summary>
[Hide]
public sealed class Mine : Projectile, Component.IDamageable, Component.IPressable
{
	/// <summary>Seconds until a new mine is armed, and seconds between two looks for someone in its wire.</summary>
	const float ArmTime = 3, Interval = 0.05f;
	/// <summary>The limits for the width of the wire, in units.</summary>
	const float Thinnest = 0.02f, Thickest = 2;
	const string PlainWire = "#59574d";
	static Color Plain => Color.Parse( PlainWire ).Value;
	const ConVarFlags Setting = ConVarFlags.Saved | ConVarFlags.Replicated | ConVarFlags.Server | ConVarFlags.GameSetting;

	[Title( "Tripwire Width" ), Range( Thinnest, Thickest ), Step( 0.02f )]
	[Group( "Military Conflict: Vietnam" )]
	[ConVar( "mcv_tripwire_width", Setting, Min = Thinnest, Max = Thickest,
		Help = "Thickness in units of the wire of newly placed Military Conflict: Vietnam mines. It only changes how the wire looks." )]
	public static float WireWidth { get; set; } = 0.08f;
	[Title( "Tripwire Color" )]
	[Group( "Military Conflict: Vietnam" )]
	[ConVar( "mcv_tripwire_color", Setting,
		Help = "Color of the wire of newly placed Military Conflict: Vietnam mines, as a name like red or a code like #59574d. "
			+ "Anything else gives the plain wire." )]
	public static string WireColor { get; set; } = PlainWire;

	/// <summary>How thick the wire of this mine is drawn. What sets the mine off stays the same.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Range( Thinnest, Thickest ), Step( 0.02f )]
	public float WireThickness { get; set; } = 0.08f;
	/// <summary>The color of the wire of this mine.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost )] public Color WireTint { get; set; } = Plain;
	/// <summary>The side whose people don't set the mine off. It is its owner's side until you change it. Neutral spares no one.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost )] public FlagSide Side { get; set; }

	/// <summary>How far the mine's origin is below the ground, in units.</summary>
	internal const float Depth = 5;
	/// <summary>Which of the two mines in the model this is.</summary>
	[Sync( SyncFlags.FromHost )] public int Choice { get; set; }
	/// <summary>The stake at the other end of the wire.</summary>
	[Property, Sync( SyncFlags.FromHost )] public MineStake Stake { get; set; }
	/// <summary>The model that has been set to show this mine.</summary>
	Model _dressed;
	LineRenderer _wire;
	/// <summary>When to look for someone in the wire again.</summary>
	TimeUntil _next;
	/// <summary>Whether the mine has gone off or been taken away.</summary>
	bool _spent;
	/// <summary>On the host: the player who set the mine.</summary>
	Guid? _owner;

	/// <summary>Where the wire is tied to the mine: at the attachment that the model has for it.</summary>
	Vector3 Knot => (Renderer.IsValid() ? Renderer.GetAttachment( "wire_end" )?.Position : null) ?? WorldPosition + Vector3.Up * 8;

	/// <summary>A trace along the wire that hits neither the mine nor its stake.</summary>
	SceneTrace Between( Vector3 from, Vector3 to ) => Scene.Trace.Ray( from, to )
		.IgnoreGameObjectHierarchy( GameObject ).IgnoreGameObjectHierarchy( Stake.GameObject )
		.WithoutTags( "trigger", "projectile", "playerclip" );

	/// <summary>
	/// Ties a new mine to its stake, and gives it its owner's side and the wire of the settings. False when a part of the world is in the
	/// wire's way.
	/// </summary>
	internal bool Wire( MineStake stake )
	{
		Stake = stake;
		Side = Teams.TeamOf( Attacker ) ?? FlagSide.Neutral;
		_owner = PlayerOf( Attacker );
		WireThickness = WireWidth.Clamp( Thinnest, Thickest );
		WireTint = Color.Parse( WireColor ?? "" ) ?? Plain;
		return !Between( Knot, stake.Knot ).WithoutTags( "trigger", "projectile", "player", "npc", "playerclip" ).Run().Hit;
	}

	protected override void OnEnabled()
	{
		base.OnEnabled();
		KillIcon.Give( GameObject, Weapon );
	}

	protected override void OnStart()
	{
		base.OnStart();
		if ( !Application.IsDedicatedServer && Sounds.Sound( "Mine.PutMine", MountName ) is { } sound )
			Sound.Play( sound, WorldPosition );
		if ( !Networking.IsHost ) return;
		var box = GameObject.AddComponent<BoxCollider>();
		box.Scale = new( 6, 6, 10 );
		box.Center = Vector3.Up * 6;
		box.Static = true;
		GameObject.Network.Refresh( box );
	}

	protected override Vector3 VisualLaunchOrigin() => WorldPosition;

	protected override void OnUpdate()
	{
		base.OnUpdate();
		Teams.TellHost();
		if ( !Renderer.IsValid() || Renderer.Model is not { IsError: false } model ) return;
		if ( model != _dressed )
		{
			_dressed = model;
			Renderer.SetBodyGroup( "mine", Choice );
			Renderer.SetBodyGroup( "stick", 1 );
		}
		if ( !Stake.IsValid() ) return;
		if ( !_wire.IsValid() )
		{
			_wire = Visual.AddComponent<LineRenderer>();
			_wire.UseVectorPoints = true;
			_wire.Opaque = true;
			_wire.CastShadows = false;
			_wire.Face = SceneLineObject.FaceMode.Camera;
		}
		_wire.Width = WireThickness.Clamp( Thinnest, Thickest );
		_wire.Color = WireTint.WithAlpha( 1 );
		_wire.VectorPoints = [Knot, Stake.Knot];
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || _spent || Age < ArmTime || _next > 0 || !Stake.IsValid() ) return;
		_next = Interval;
		// Someone whom the mine spares may stand in the wire with others behind them. So this looks past them, at up to 16 people.
		var wire = Between( Knot, Stake.Knot );
		for ( var i = 0; i < 16; i++ )
		{
			var crossed = wire.Run();
			if ( !crossed.Hit || !Npcs.IsCharacter( crossed.GameObject ) ) return;
			var person = (crossed.GameObject.GetComponentInParent<IDamageable>() as Component)?.GameObject;
			if ( !Spares( person ) && !PassesUnder( person ) )
			{
				Detonate();
				return;
			}
			wire = wire.IgnoreGameObjectHierarchy( person );
		}
	}

	/// <summary>Whether someone is small enough to run under the wire, as rats are.</summary>
	static bool PassesUnder( GameObject person ) => person.IsValid() && person.GetComponent<IPassesWires>() is { PassesWires: true };

	/// <summary>The connection of a player, which stays the same when they die and come back. Null for anyone but a player.</summary>
	static Guid? PlayerOf( GameObject person ) => person.IsValid() ? person.GetComponent<PlayerController>()?.Network.Owner?.Id : null;

	/// <summary>
	/// Whether someone is on the mine's side and isn't its owner. The owner may have died since and have another body now, so this also
	/// asks for the player.
	/// </summary>
	bool Spares( GameObject person ) => person.IsValid() && person != Attacker && (_owner is null || PlayerOf( person ) != _owner)
		&& Side != FlagSide.Neutral && Teams.TeamOf( person ) == Side;

	void Detonate()
	{
		if ( _spent ) return;
		_spent = true;
		if ( Stake.IsValid() ) Stake.GameObject.Destroy();
		WorldPosition = Knot;
		ExplosiveRound.Shake( WorldPosition, 750, 150, 1 );
		ExplosiveRound.Shake( WorldPosition, Radius * 2, 128, 0.6f );
		Explode( particle: Blasts.Particle( Scene, MountName, "handgrenade", WorldPosition ), sound: "BaseGrenade.Explode" );
	}

	void IDamageable.OnDamage( in DamageInfo damage )
	{
		if ( Networking.IsHost && damage.Damage > 0 && !Spares( damage.Attacker ) ) Detonate();
	}

	bool IPressable.CanPress( IPressable.Event e ) => e.Source?.GetComponentInParent<PlayerController>().IsValid() == true;
	IPressable.Tooltip? IPressable.GetTooltip( IPressable.Event e ) => new IPressable.Tooltip( "Mine", "build", "Disarm" );

	bool IPressable.Press( IPressable.Event e )
	{
		Disarm( e.Source.GameObject );
		return true;
	}

	[Rpc.Host]
	void Disarm( GameObject source )
	{
		var player = source?.Root.GetComponent<PlayerController>();
		if ( _spent || !player.IsValid() ) return;
		if ( Rpc.Caller is not null && player.Network.Owner != Rpc.Caller ) return;
		if ( player.EyeTransform.Position.Distance( WorldPosition ) > player.ReachLength + 16 ) return;
		_spent = true;
		Disarmed( WorldPosition, MountName );
		if ( Stake.IsValid() ) Stake.GameObject.Destroy();
		GameObject.Destroy();
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	static void Disarmed( Vector3 position, string mount )
	{
		if ( Application.IsDedicatedServer ) return;
		if ( Sounds.Sound( "Weapon_Dynamite_Demolition.Defuse", mount ) is { } sound ) Sound.Play( sound, position );
	}
}
