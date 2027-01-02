using System;

namespace Source1.Mcv;

/// <summary>
/// Points the guns of a turret, or of a single gun on a mount, at what the gunner looks at, no faster than the traverse and elevation
/// speeds allow. The aim is a point in the world, so it holds while the vehicle moves. The gunner's machine sends that point and the
/// triggers. The host turns the turret and fires, and every machine draws the synced angles.
/// </summary>
[Title( "Vehicle Turret" )]
[Category( "Military Conflict: Vietnam" )]
public sealed partial class VehicleTurret : Component, ICameraModifier, ITakesAmmunition
{
	/// <summary>Seconds between two messages about the target.</summary>
	const float TargetSendInterval = 0.04f;

	/// <summary>The seat of the gunner.</summary>
	[Property] public VehicleSeat Gunner { get; set; }
	/// <summary>
	/// A seat whose player aims and fires while no player is the gunner. The driver's, so that a player who is alone can fight too.
	/// </summary>
	[Property] public VehicleSeat FallbackGunner { get; set; }
	/// <summary>The guns of the turret. The first one is the one that is aimed.</summary>
	[Property] public List<VehicleGun> Guns { get; set; } = [];

	// Bones of the turret's model. On a gun's mount, "turret" is all that turns with the gun.

	/// <summary>Turns left and right.</summary>
	[Property] public GameObject TraverseBone { get; set; }
	/// <summary>Goes up and down with the gun. A child of the traverse bone.</summary>
	[Property] public GameObject ElevationBone { get; set; }
	/// <summary>Slides back when the gun fires.</summary>
	[Property] public GameObject BarrelBone { get; set; }
	/// <summary>The second of two barrels that fire in turn.</summary>
	[Property] public GameObject SecondBarrelBone { get; set; }
	/// <summary>How far a barrel slides back, in inches.</summary>
	[Property] public float RecoilLength { get; set; }
	/// <summary>Seconds until a barrel is all the way forward again.</summary>
	[Property] public float RecoilReturnTime { get; set; } = 0.9f;
	/// <summary>A rod that only slides ahead and back, so that its end stays at a point of the gun as that goes up and down.</summary>
	[Property] public GameObject RodBone { get; set; }
	/// <summary>The point of the level gun that the rod keeps to, relative to the trunnion.</summary>
	[Property] public Vector3 RodAttachment { get; set; }
	/// <summary>The gun's pitch that the rod's place in the game's model is for.</summary>
	[Property] public float RodModelPitch { get; set; }
	/// <summary>The lid of the hatch, which is open while somebody is in the gunner's seat.</summary>
	[Property] public GameObject LidBone { get; set; }
	/// <summary>The tray that brings shells for the first gun in line with its breech. It doesn't go up and down with the gun.</summary>
	[Property] public GameObject TrayBone { get; set; }
	/// <summary>Yaw of the tray while nobody loads, in degrees to the left.</summary>
	[Property] public float TrayStowedYaw { get; set; }
	/// <summary>The spade that holds the vehicle while the gun fires.</summary>
	[Property] public VehicleSpade Spade { get; set; }

	/// <summary>Grip for the gunner's left hand, for a gun that is held.</summary>
	[Property] public GameObject LeftHand { get; set; }
	/// <summary>Grip for the gunner's right hand.</summary>
	[Property] public GameObject RightHand { get; set; }
	/// <summary>How far behind the grips the gunner stands, in inches. 0 for a gunner who only turns with the gun.</summary>
	[Property] public float ArmLength { get; set; }
	/// <summary>The floor that such a gunner can stand on. At its edge, they turn and lean toward the grips.</summary>
	[Property] public BBox GunnerFloor { get; set; }

	/// <summary>Lowest and highest pitch of the gun, in degrees above level.</summary>
	[Property] public Vector2 PitchRange { get; set; } = new( -5, 18 );
	/// <summary>
	/// Furthest that the turret turns to the right and to the left, in degrees to the left of ahead. 360 degrees apart: all the way around.
	/// </summary>
	[Property] public Vector2 YawRange { get; set; } = new( -180, 180 );
	/// <summary>Yaw until somebody aims the turret.</summary>
	[Property] public float RestYaw { get; set; }
	/// <summary>Height of the barrel's axis above the trunnion, in inches.</summary>
	[Property] public float BoreHeight { get; set; }
	/// <summary>Within this many degrees of straight ahead, the gun has to stay above <see cref="FrontMinPitch"/>.</summary>
	[Property] public float FrontSectorYaw { get; set; }
	/// <summary>Lowest pitch over what is in front of the gun.</summary>
	[Property] public float FrontMinPitch { get; set; } = -90;
	/// <summary>Beyond this many degrees from straight ahead, the gun has to stay above <see cref="RearMinPitch"/>.</summary>
	[Property] public float RearSectorYaw { get; set; } = 180;
	/// <summary>Lowest pitch over what is behind the gun.</summary>
	[Property] public float RearMinPitch { get; set; } = -90;
	/// <summary>Degrees per second to the left and right.</summary>
	[Property] public float TraverseSpeed { get; set; }
	/// <summary>Degrees per second up and down.</summary>
	[Property] public float ElevationSpeed { get; set; }

	/// <summary>The gunsight, if the gun has one.</summary>
	[Property] public GameObject Sight { get; set; }
	/// <summary>Magnification of the gunsight.</summary>
	[Property] public float Zoom { get; set; } = 1;
	/// <summary>What isn't drawn while the gunner looks through the gunsight, because the sight sits inside of it.</summary>
	[Property] public ModelRenderer HiddenWhileSighting { get; set; }
	/// <summary>
	/// Distance of the third-person view from the turret in inches, for a gunner who sits inside. 0 leaves that view as it is.
	/// </summary>
	[Property] public float ThirdPersonDistance { get; set; }

	/// <summary>Where the turret points, in degrees to the left of ahead.</summary>
	[Sync( SyncFlags.FromHost )] public float Yaw { get; private set; }
	/// <summary>Where the gun points, in degrees above level.</summary>
	[Sync( SyncFlags.FromHost )] public float Pitch { get; private set; }

	// State of the host.

	/// <summary>The player who sent the target and the triggers.</summary>
	PlayerController _aimer;
	/// <summary>The point in the world that they look at.</summary>
	Vector3? _target;
	/// <summary>Which guns' triggers they hold.</summary>
	bool[] _triggers = [];

	// State of the machine whose player aims.

	bool[] _sentTriggers = [];
	TimeUntil _nextTargetSend;

	/// <summary>The player who aims and fires.</summary>
	internal PlayerController Aimer =>
		Gunner?.GetOccupant() is { IsValid: true } gunner ? gunner : FallbackGunner?.GetOccupant();
	/// <summary>World yaw of the turret, in degrees.</summary>
	internal float Heading => TraverseBone.WorldRotation.Forward.EulerAngles.yaw;

	protected override void OnEnabled()
	{
		foreach ( var bone in Bones ) bone.Flags |= GameObjectFlags.ProceduralBone;
		if ( Networking.IsHost && RestYaw != 0 ) Yaw = _drawnYaw = RestYaw;
		for ( var i = 0; i < Barrels.Length; i++ )
			if ( Barrels[i].IsValid() ) _barrelRestPositions[i] = Barrels[i].LocalPosition;
	}

	protected override void OnDisabled() => SetSightUser( null );

	protected override void OnUpdate()
	{
		UpdateBones();
		if ( Application.IsDedicatedServer ) return;
		var aimer = Aimer;
		var isMine = aimer.IsValid() && !aimer.IsProxy;
		SetSightUser( isMine && IsUsingSight( aimer ) ? aimer : null );
		if ( HiddenWhileSighting.IsValid() )
			HiddenWhileSighting.RenderType = _sightUser.IsValid()
				? ModelRenderer.ShadowRenderType.ShadowsOnly
				: ModelRenderer.ShadowRenderType.On;
		if ( !isMine )
		{
			_sentTriggers = [];
			return;
		}

		if ( _sentTriggers.Length != Guns.Count ) _sentTriggers = new bool[Guns.Count];
		// The same buttons are used in menus.
		var triggers = Guns.Select( gun => !Input.MouseCursorVisible && Input.Down( gun.Action ) ).ToArray();
		if ( !triggers.SequenceEqual( _sentTriggers ) ) SetTriggers( aimer, _sentTriggers = triggers );
		// While the player only looks around, the guns keep their target.
		if ( _nextTargetSend && Scene.GetSystem<LookAroundSystem>()?.IsTurned != true )
		{
			_nextTargetSend = TargetSendInterval;
			SetTarget( aimer, FindTarget() );
		}
		DrawHud();
	}

	/// <summary>Whether an RPC comes from the player who may aim.</summary>
	bool IsAimer( PlayerController player ) => player.IsValid() && player == Aimer && GunFire.IsCalledBy( player );

	[Rpc.Host( NetFlags.Unreliable )]
	void SetTarget( PlayerController player, Vector3 target )
	{
		if ( !IsAimer( player ) ) return;
		_aimer = player;
		_target = target;
	}

	[Rpc.Host]
	void SetTriggers( PlayerController player, bool[] down )
	{
		if ( !IsAimer( player ) ) return;
		_aimer = player;
		// A broken client could send no list at all.
		_triggers = down ?? [];
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost ) return;
		if ( !_aimer.IsValid() || _aimer != Aimer )
		{
			_aimer = null;
			_target = null;
			_triggers = [];
		}
		var mustBeLevel = TrayBone.IsValid() && Guns.Count > 0 && UpdateTrayLoading( Guns[0] );
		if ( _target is { } target ) AimAt( target, mustBeLevel );
		else if ( (mustBeLevel ? 0 : _pitchBeforeLoading) is { } restPitch )
			Pitch = Pitch.Approach( restPitch, ElevationSpeed * Time.Delta );
		for ( var i = 0; i < Guns.Count; i++ )
		{
			// The first gun can't fire while it is loaded over the tray.
			var isHeld = i < _triggers.Length && _triggers[i] && (i > 0 || _loadingStage == LoadingStage.None);
			Guns[i].Simulate( _aimer, isHeld );
		}
	}

	bool ITakesAmmunition.Resupply() => Guns.Count( gun => gun.Resupply() ) > 0;
}
