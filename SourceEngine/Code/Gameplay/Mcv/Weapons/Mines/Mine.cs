using System;
using FlagSide = Source1.Mcv.Teams.FlagSide;

namespace Source1.Mcv;

/// <summary>
/// A mine with a tripwire. It explodes when someone crosses the wire or damages the mine. Its owner sets it off too, but not the rest of
/// <see cref="Side"/>, nor NPCs small enough to pass under the wire. Pressing use on it disarms it.
/// </summary>
[Hide]
public sealed class Mine : Projectile, Component.IDamageable, Component.IPressable
{
	/// <summary>Seconds from placing the mine until it can go off by its wire.</summary>
	const float ArmingTime = 3;
	const float WireCheckInterval = 0.05f;
	/// <summary>Depth of the mine's origin below the ground.</summary>
	internal const float BuriedDepth = 5;
	const float MinWireWidth = 0.02f;
	const float MaxWireWidth = 2;
	const string PlainWireCode = "#59574d";
	static Color PlainWireColor => Color.Parse( PlainWireCode ).Value;
	const ConVarFlags SettingFlags = ConVarFlags.Saved | ConVarFlags.Replicated | ConVarFlags.Server | ConVarFlags.GameSetting;

	[Title( "Tripwire Width" ), Range( MinWireWidth, MaxWireWidth ), Step( 0.02f )]
	[Group( "Military Conflict: Vietnam" )]
	[ConVar( "mcv_tripwire_width", SettingFlags, Min = MinWireWidth, Max = MaxWireWidth,
		Help = "Thickness in units of the wire of newly placed Military Conflict: Vietnam mines. It only changes how the wire looks." )]
	public static float DefaultWireWidth { get; set; } = 0.08f;

	[Title( "Tripwire Color" )]
	[Group( "Military Conflict: Vietnam" )]
	[ConVar( "mcv_tripwire_color", SettingFlags,
		Help = "Color of the wire of newly placed Military Conflict: Vietnam mines, as a name like red or a code like #59574d. "
			+ "Anything else gives the plain wire." )]
	public static string DefaultWireColor { get; set; } = PlainWireCode;

	/// <summary>How thick this mine's wire is drawn. It doesn't change what sets the mine off.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Range( MinWireWidth, MaxWireWidth ), Step( 0.02f )]
	public float WireThickness { get; set; } = 0.08f;
	/// <summary>The color of this mine's wire.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost )] public Color WireTint { get; set; } = PlainWireColor;
	/// <summary>Players and NPCs of this side don't set the mine off, except for its owner. Neutral spares nobody.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost )] public FlagSide Side { get; set; }
	/// <summary>Which of the two mines in the model to show.</summary>
	[Sync( SyncFlags.FromHost )] public int ModelVariant { get; set; }
	[Property, Sync( SyncFlags.FromHost )] public MineStake Stake { get; set; }

	/// <summary>The model whose parts have been set.</summary>
	Model _dressedModel;
	LineRenderer _wire;
	TimeUntil _nextWireCheck;
	bool _isSpent;
	/// <summary>Host only. The connection of the player who set the mine.</summary>
	Guid? _ownerId;

	Vector3 WireAnchor => (Renderer.IsValid() ? Renderer.GetAttachment( "wire_end" )?.Position : null) ?? WorldPosition + Vector3.Up * 8;

	protected override void OnEnabled()
	{
		base.OnEnabled();
		KillIcon.Attach( GameObject, Weapon );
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

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( !Renderer.IsValid() || Renderer.Model is not { IsError: false } model ) return;
		if ( model != _dressedModel )
		{
			_dressedModel = model;
			Renderer.SetBodyGroup( "mine", ModelVariant );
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
		_wire.Width = WireThickness.Clamp( MinWireWidth, MaxWireWidth );
		_wire.Color = WireTint.WithAlpha( 1 );
		_wire.VectorPoints = [WireAnchor, Stake.WireAnchor];
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || _isSpent || Age < ArmingTime || _nextWireCheck > 0 || !Stake.IsValid() ) return;
		_nextWireCheck = WireCheckInterval;
		// Someone the mine spares may stand in the wire in front of someone else. So this looks past them, at up to 16 characters.
		var wire = TraceWire( WireAnchor, Stake.WireAnchor );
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

	protected override Vector3 VisualLaunchOrigin() => WorldPosition;

	/// <summary>
	/// Ties a new mine to its stake, and takes over its owner's side and the wire's look from the settings. False if the wire doesn't have
	/// a clear way.
	/// </summary>
	internal bool TryConnect( MineStake stake )
	{
		Stake = stake;
		Side = Teams.GetTeam( Attacker ) ?? FlagSide.Neutral;
		_ownerId = ConnectionIdOf( Attacker );
		WireThickness = DefaultWireWidth.Clamp( MinWireWidth, MaxWireWidth );
		WireTint = Color.Parse( DefaultWireColor ?? "" ) ?? PlainWireColor;
		return !TraceWire( WireAnchor, stake.WireAnchor ).WithoutTags( TraceTags.NonGround ).Run().Hit;
	}

	SceneTrace TraceWire( Vector3 from, Vector3 to ) => Scene.Trace.Ray( from, to )
		.IgnoreGameObjectHierarchy( GameObject ).IgnoreGameObjectHierarchy( Stake.GameObject )
		.WithoutTags( TraceTags.NonTarget );

	static bool PassesUnder( GameObject person ) =>
		person.IsValid() && person.GetComponent<ITripwireEvader>() is { FitsUnderTripwires: true };

	/// <summary>Whether someone is on the mine's side but not its owner, who may have respawned with a new body since.</summary>
	bool Spares( GameObject person ) => person.IsValid() && person != Attacker && (_ownerId is null || ConnectionIdOf( person ) != _ownerId)
		&& Side != FlagSide.Neutral && Teams.GetTeam( person ) == Side;

	/// <summary>Unlike the player's object, the connection stays the same when they respawn. Null for an NPC.</summary>
	static Guid? ConnectionIdOf( GameObject person ) =>
		person.IsValid() ? person.GetComponent<PlayerController>()?.Network.Owner?.Id : null;

	void Detonate()
	{
		if ( _isSpent ) return;
		_isSpent = true;
		if ( Stake.IsValid() ) Stake.GameObject.Destroy();
		WorldPosition = WireAnchor;
		ExplosiveRound.ShakeScreens( WorldPosition, 750, 150, 1 );
		ExplosiveRound.ShakeScreens( WorldPosition, Radius * 2, 128, 0.6f );
		Explode( particle: BlastEffects.FindParticle( Scene, MountName, "handgrenade", WorldPosition ), sound: "BaseGrenade.Explode" );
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
		if ( _isSpent || PlayerRequest.FindSender( source ) is not { } player ) return;
		if ( player.EyeTransform.Position.Distance( WorldPosition ) > player.ReachLength + 16 ) return;
		_isSpent = true;
		PlayDisarmSound( WorldPosition, MountName );
		if ( Stake.IsValid() ) Stake.GameObject.Destroy();
		GameObject.Destroy();
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	static void PlayDisarmSound( Vector3 position, string mount )
	{
		if ( Application.IsDedicatedServer ) return;
		if ( Sounds.Sound( "Weapon_Dynamite_Demolition.Defuse", mount ) is { } sound ) Sound.Play( sound, position );
	}
}
