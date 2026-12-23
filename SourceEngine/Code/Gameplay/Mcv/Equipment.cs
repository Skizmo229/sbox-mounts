using System;
using FlagSide = Source1.Mcv.CaptureFlag.FlagSide;

namespace Source1.Mcv;

/// <summary>Something used rather than fired: the host acts when the viewmodel's clip reaches the moment that matters.</summary>
public abstract class Tool : Weapon
{
	readonly WorldDress _dress = new();
	TimeUntil? _actAt;
	bool _alternate;
	protected ScriptWeapon Script => Setup.Data as ScriptWeapon;

	protected override void OnEquipped()
	{
		base.OnEquipped();
		_ = WeaponSetup.ConfigureWeapon( this );
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		_dress.Update( this );
	}

	public override bool HasSecondaryAmmo() => HasPrimaryAmmo();
	public override void PrimaryAttack() => Begin( false );
	public override void SecondaryAttack() => Begin( true );

	protected abstract string Activity( bool alternate );
	/// <summary>The clip's event that marks the moment. Most have none, and act part way through.</summary>
	protected virtual string MomentEvent => null;
	protected virtual float Moment => 0.6f;
	/// <summary>The least time from one use to the next.</summary>
	protected virtual float Cycle => 0;
	protected virtual bool CanUse( bool alternate ) => true;
	/// <summary>Runs on the host when it can't be used, to say why.</summary>
	protected virtual void Refuse( bool alternate ) { }
	/// <summary>Runs on the host. False keeps the item's ammunition.</summary>
	protected abstract bool Use( bool alternate );

	[Rpc.Host( NetFlags.OwnerOnly )]
	void Begin( bool alternate )
	{
		if ( _actAt.HasValue || IsDeploying || !HasOwner || !Inventory.IsValid() || Inventory.ActiveItem != this ) return;
		if ( !HasPrimaryAmmo() || Setup.ViewModel is not { } model ) return;
		if ( !CanUse( alternate ) )
		{
			Refuse( alternate );
			return;
		}
		var sequences = ModelSequences.Of( model );
		var clip = sequences.Get( WeaponViewModel.Clip( sequences, Activity( alternate ) ) );
		var duration = clip is null ? 1 : WeaponClips.Duration( model, clip.Name );
		var moment = MomentEvent is null ? null : clip?.Events.FirstOrDefault( e => e.Name == MomentEvent );
		_alternate = alternate;
		_actAt = duration * (moment?.Cycle ?? Moment);
		Present( clip?.Name, Math.Max( duration, Cycle ) );
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	void Present( string clip, float duration )
	{
		SetNextFire( duration );
		if ( clip is not null && WeaponModel is ViewModel view ) view.OnThrow( clip );
		PostWeaponEvent( WeaponEvents.Attack );
	}

	protected override void OnFixedUpdate()
	{
		base.OnFixedUpdate();
		if ( !Networking.IsHost || _actAt is not { } moment || moment > 0 ) return;
		_actAt = null;
		if ( !HasOwner || !Inventory.IsValid() || Inventory.ActiveItem != this || !Use( _alternate ) ) return;
		TakePrimaryAmmo( 1 );
		if ( !HasPrimaryAmmo() ) OnSpent();
	}

	/// <summary>Runs on the host when the last one is used.</summary>
	protected virtual void OnSpent()
	{
		var inventory = Inventory;
		inventory.Remove( this );
		inventory.SwitchToBest();
	}

	/// <summary>The motion of using it, for a soldier who does.</summary>
	internal void Show() => Present( null, 0 );

	protected override void OnHolstered()
	{
		_actAt = null;
		base.OnHolstered();
	}
}

/// <summary>Sets up a tripwire in two goes: a stake, then the mine, with a wire from one to the other however far apart they are.</summary>
public sealed class MineLayer : Tool
{
	// Placing needs near level ground, a standing or slow owner, and room for the wire.
	const float Level = 0.8660254f, Fastest = 140, Closest = 26, Step = 24;
	[Property, Sync( SyncFlags.FromHost )] MineStake Stake { get; set; }
	Vector3 _from;

	protected override string Activity( bool alternate ) => Stake.IsValid() ? "ACT_VM_PLACEMINE" : "ACT_VM_PLACESTICK";
	protected override string MomentEvent => "AE_WPN_PLACEMINE";

	protected override bool CanUse( bool alternate )
	{
		_from = Owner.WorldPosition;
		CaptureFlag.TellHost();
		return !alternate && Problem() is null;
	}

	protected override void Refuse( bool alternate )
	{
		if ( !alternate ) Hint.Tell( Owner, Problem() );
	}

	string Problem()
	{
		if ( !Owner.IsOnGround || Owner.Velocity.Length > Fastest ) return "Stand still to set up a mine";
		if ( Spot() is not { Hit: true } spot ) return "A mine can't go there";
		return Stake.IsValid() && spot.EndPosition.Distance( Stake.WorldPosition + Vector3.Down * MineStake.Height ) < Closest ? "That's too close to the stake: the wire runs from it to the mine" : null;
	}

	SceneTraceResult Spot()
	{
		var aim = Owner.EyeTransform.ForwardRay;
		var ground = Scene.Trace.Ray( aim, 128 ).IgnoreGameObjectHierarchy( Owner.GameObject ).WithoutTags( "trigger", "projectile", "playerclip" ).Run();
		return ground.Hit && ground.Normal.z >= Level && !Npcs.IsCharacter( ground.GameObject ) ? ground : default;
	}

	protected override bool Use( bool alternate )
	{
		if ( Script is not { } script ) return false;
		if ( Owner.WorldPosition.Distance( _from ) > Step || Problem() is not null )
		{
			Hint.Tell( Owner, Problem() ?? "Stand still to set up a mine" );
			return false;
		}
		var spot = Spot();
		var mount = MountContent.OfWeapon( this );
		var facing = Rotation.FromYaw( Owner.EyeAngles.yaw );
		if ( !Stake.IsValid() )
		{
			Stake = Projectile.Spawn<MineStake>( Owner.GameObject, mount, spot.EndPosition + Vector3.Up * MineStake.Height, Vector3.Zero, 0, 0, script.WorldModel, null, this, Rotation.FromPitch( 180 ) );
			Hint.Tell( Owner, "Now place the mine at the other end of the wire" );
			return false;
		}
		var mine = Projectile.Spawn<Mine>( Owner.GameObject, mount, spot.EndPosition + Vector3.Down * Mine.Depth, Vector3.Zero, script.ExplosionDamage, script.ExplosionRadius, script.WorldModel, null, this, facing );
		if ( !mine.Wire( Stake ) )
		{
			mine.GameObject.Destroy();
			Stake.GameObject.Destroy();
			Stake = null;
			Hint.Tell( Owner, "Something is in the wire's way. Start again with the stake" );
			return false;
		}
		mine.Choice = script.Parts.GetValueOrDefault( "mine" );
		Stake = null;
		return true;
	}

	protected override void OnDestroy()
	{
		if ( Networking.IsHost && Stake.IsValid() ) Stake.GameObject.Destroy();
		base.OnDestroy();
	}
}

/// <summary>The stake that the far end of a mine's wire is tied to.</summary>
[Hide]
public sealed class MineStake : Projectile
{
	/// <summary>The model has it point up, so it's planted upside down with its origin this far out of the ground.</summary>
	internal const float Height = 6;
	/// <summary>Where the wire is tied, as the model has it.</summary>
	internal Vector3 Knot => (Renderer.IsValid() ? Renderer.GetAttachment( "wire_start" )?.Position : null) ?? WorldPosition + Vector3.Down * 1.25f;
	Model _dressed;

	protected override void OnStart()
	{
		base.OnStart();
		if ( !Application.IsDedicatedServer && Sounds.Sound( "Mine.PutStick", MountName ) is { } sound ) Sound.Play( sound, WorldPosition );
	}

	protected override Vector3 VisualLaunchOrigin() => WorldPosition;
	protected override void OnFixedUpdate() { }

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( !Renderer.IsValid() || Renderer.Model is not { IsError: false } model || model == _dressed ) return;
		_dressed = model;
		Renderer.SetBodyGroup( "mine", 2 );
		Renderer.SetBodyGroup( "stick", 0 );
	}
}

/// <summary>
/// A mine with a tripwire. Three seconds after it is set, anyone who crosses the wire sets it off, its owner too. So does shooting it.
/// Only others on the side it was set for do neither, and rats run under the wire.
/// Anyone who gets to it can take it away with the use key.
/// </summary>
[Hide]
public sealed class Mine : Projectile, Component.IDamageable, Component.IPressable
{
	const float ArmTime = 3, Interval = 0.05f, Thinnest = 0.02f, Thickest = 2;
	const string PlainWire = "#59574d";
	static Color Plain => Color.Parse( PlainWire ).Value;
	const ConVarFlags Setting = ConVarFlags.Saved | ConVarFlags.Replicated | ConVarFlags.Server | ConVarFlags.GameSetting;

	[Title( "Tripwire Width" ), Range( Thinnest, Thickest ), Step( 0.02f )]
	[Group( "Military Conflict: Vietnam" )]
	[ConVar( "mcv_tripwire_width", Setting, Min = Thinnest, Max = Thickest, Help = "Thickness in units of the wire of newly placed Military Conflict: Vietnam mines. It only changes how the wire looks." )]
	public static float WireWidth { get; set; } = 0.08f;
	[Title( "Tripwire Color" )]
	[Group( "Military Conflict: Vietnam" )]
	[ConVar( "mcv_tripwire_color", Setting, Help = "Color of the wire of newly placed Military Conflict: Vietnam mines, as a name like red or a code like #59574d. Anything else gives the plain wire." )]
	public static string WireColor { get; set; } = PlainWire;

	/// <summary>How thick this mine's wire is drawn. What trips it stays the same.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost ), Range( Thinnest, Thickest ), Step( 0.02f )] public float WireThickness { get; set; } = 0.08f;
	[Property, ClientEditable, Sync( SyncFlags.FromHost )] public Color WireTint { get; set; } = Plain;
	/// <summary>The side whose people don't set it off: its owner's, unless changed. Neutral spares no one.</summary>
	[Property, ClientEditable, Sync( SyncFlags.FromHost )] public FlagSide Side { get; set; }

	/// <summary>How far it is sunk into the ground.</summary>
	internal const float Depth = 5;
	/// <summary>Which of the two mines on the model it is.</summary>
	[Sync( SyncFlags.FromHost )] public int Choice { get; set; }
	[Property, Sync( SyncFlags.FromHost )] public MineStake Stake { get; set; }
	Model _dressed;
	LineRenderer _wire;
	TimeUntil _next;
	bool _spent;
	Guid? _owner;

	Vector3 Knot => (Renderer.IsValid() ? Renderer.GetAttachment( "wire_end" )?.Position : null) ?? WorldPosition + Vector3.Up * 8;

	SceneTrace Between( Vector3 from, Vector3 to ) => Scene.Trace.Ray( from, to ).IgnoreGameObjectHierarchy( GameObject ).IgnoreGameObjectHierarchy( Stake.GameObject ).WithoutTags( "trigger", "projectile", "playerclip" );

	/// <summary>Ties the wire to a stake. False when the world is in its way.</summary>
	internal bool Wire( MineStake stake )
	{
		Stake = stake;
		Side = CaptureFlag.TeamOf( Attacker ) ?? FlagSide.Neutral;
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
		if ( !Application.IsDedicatedServer && Sounds.Sound( "Mine.PutMine", MountName ) is { } sound ) Sound.Play( sound, WorldPosition );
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
		CaptureFlag.TellHost();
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
		// Someone it lets by may stand in the wire with others behind them.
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

	/// <summary>Rats run under the wire.</summary>
	static bool PassesUnder( GameObject person ) => person.IsValid() && (person.GetComponent<Animal>() is { PassesWires: true } || person.GetComponent<Zombie>() is { PassesWires: true });

	static Guid? PlayerOf( GameObject person ) => person.IsValid() ? person.GetComponent<PlayerController>()?.Network.Owner?.Id : null;

	/// <summary>Whether someone is on its side, without being its owner, who may have died and come back since.</summary>
	bool Spares( GameObject person ) => person.IsValid() && person != Attacker && (_owner is null || PlayerOf( person ) != _owner)
		&& Side != FlagSide.Neutral && CaptureFlag.TeamOf( person ) == Side;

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
		if ( _spent || !player.IsValid() || (Rpc.Caller is not null && player.Network.Owner != Rpc.Caller) ) return;
		if ( player.EyeTransform.Position.Distance( WorldPosition ) > player.ReachLength + 16 ) return;
		_spent = true;
		Disarmed( WorldPosition, MountName );
		if ( Stake.IsValid() ) Stake.GameObject.Destroy();
		GameObject.Destroy();
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	static void Disarmed( Vector3 position, string mount )
	{
		if ( !Application.IsDedicatedServer && Sounds.Sound( "Weapon_Dynamite_Demolition.Defuse", mount ) is { } sound ) Sound.Play( sound, position );
	}
}

/// <summary>
/// Drawing it puts it on, and attack takes it off or puts it on again. It stays on when it is put away, and comes off when it is dropped.
/// Its viewmodel has a clip for each, and no others.
/// </summary>
public sealed class GasMask : Weapon
{
	// How far into its clip the mask closes over the eyes, and leaves them.
	const float Closes = 0.7f, Opens = 0.2f;
	// The model stands where a soldier's head would, far from the hand. This is its middle, and how it's held by the hand instead.
	static readonly Vector3 Middle = new( 1.4f, 0, 66.4f ), InHand = new( 3, 0, 0 );
	[Property, Sync( SyncFlags.FromHost )] public bool Worn { get; set; }
	(bool On, TimeUntil At)? _turning;
	// Drawn while it was on already, so there is nothing in the hands.
	bool _drawnOn;
	internal string WornModel => Setup.Data?.WorldModel;

	internal static bool Wears( GameObject player ) => WornBy( player ) is not null;

	internal static GasMask WornBy( GameObject player ) =>
		player.GetComponent<BaseInventoryComponent>()?.Items.OfType<GasMask>().FirstOrDefault( mask => mask.Worn );

	protected override void OnEquipped()
	{
		base.OnEquipped();
		_drawnOn = Worn;
		Ready();
	}

	async void Ready()
	{
		await WeaponSetup.ConfigureWeapon( this );
		if ( !this.IsValid() || !HasOwner || Holder is Soldier || !Inventory.IsValid() || Inventory.ActiveItem != this ) return;
		if ( !Owner.IsProxy ) Explain( true );
		if ( Networking.IsHost && !Worn ) _turning = (true, ClipLength( true ) * Closes);
	}

	protected override void OnHolstered()
	{
		// Put away half way, it still ends up where it was going.
		if ( _turning is { } turn ) Wear( turn.On );
		base.OnHolstered();
	}

	void Wear( bool on )
	{
		_turning = null;
		// There is room for one on a head.
		if ( on && Inventory.IsValid() )
			foreach ( var other in Inventory.Items.OfType<GasMask>() ) other.Worn = false;
		Worn = on;
	}

	protected override bool OnDrop()
	{
		if ( !base.OnDrop() ) return false;
		// It leaves from where any other weapon would, not from a head's height above that.
		WorldPosition -= WorldRotation * Middle;
		return true;
	}

	internal override IEnumerable<(string Name, bool Loop)> AdditionalViewSequences =>
		Setup.ViewModel is { } model && WeaponViewModel.Clip( ModelSequences.Of( model ), Clip( false ) ) is { } clip ? [(clip, false)] : [];

	static string Clip( bool on ) => on ? "ACT_VM_DRAW" : "ACT_VM_HOLSTER";

	float ClipLength( bool on ) => Setup.ViewModel is { } model && WeaponViewModel.Clip( ModelSequences.Of( model ), Clip( on ) ) is { } clip
		? WeaponClips.Duration( model, clip ) : 1;

	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( Networking.IsHost && _turning is { } turn && turn.At <= 0 ) Wear( turn.On );
		if ( Networking.IsHost && Worn && !IsHeld && !GetComponentInParent<BaseInventoryComponent>( true ).IsValid() ) Worn = false;
		if ( _drawnOn && WeaponModel is ViewModel { Renderer.SceneModel: { RenderingEnabled: true } hands } ) hands.RenderingEnabled = false;
		// Once it is on the head it is no longer in the hand.
		if ( !WorldModel.IsValid() ) return;
		if ( WorldModel.Enabled == Worn ) WorldModel.Enabled = !Worn;
		if ( WorldModel.GetComponentInChildren<SkinnedModelRenderer>( true ) is { } renderer ) renderer.LocalPosition = InHand - Middle;
	}

	public override bool CanPrimaryAttack() => HasOwner && !IsDeploying && NextPrimaryFire <= 0;
	public override bool CanSecondaryAttack() => false;

	public override void PrimaryAttack() => Turn();

	[Rpc.Host( NetFlags.OwnerOnly )]
	void Turn()
	{
		if ( _turning.HasValue || IsDeploying || !HasOwner || !Inventory.IsValid() || Inventory.ActiveItem != this ) return;
		var length = ClipLength( !Worn );
		_turning = (!Worn, length * (Worn ? Opens : Closes));
		Present( !Worn, length );
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	void Present( bool on, float length )
	{
		SetNextFire( length );
		if ( _drawnOn && WeaponModel is ViewModel { Renderer.SceneModel: { } hands } ) hands.RenderingEnabled = true;
		_drawnOn = false;
		if ( WeaponModel is ViewModel view && Setup.ViewModel is { } model && WeaponViewModel.Clip( ModelSequences.Of( model ), Clip( on ) ) is { } clip ) view.OnThrow( clip );
		if ( HasOwner && !Owner.IsProxy ) Explain( on );
	}

	void Explain( bool worn ) => Hint.Explain( this, $"Press {Input.GetButtonOrigin( "attack1" )?.ToUpperInvariant()} to {(worn ? "take the gas mask off" : "put the gas mask on")}" );
}
