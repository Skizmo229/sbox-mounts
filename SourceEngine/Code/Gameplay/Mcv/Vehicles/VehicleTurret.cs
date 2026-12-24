using System;

namespace Source1.Mcv;

/// <summary>
/// Points the guns of a vehicle at what its gunner looks at, no faster than the real ones turn. They keep to that spot while the vehicle
/// turns and rocks under them. With no player in the gunner's seat the driver points them, so that somebody who plays alone can fight too.
/// The host turns them and fires, and everybody sees where they are. The same goes for a gun out in the open, which its gunner holds. Both
/// are called a turret here.
/// </summary>
[Title( "Vehicle Turret" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleTurret : Component, ICameraModifier, ITakesAmmunition
{
	/// <summary>The seat of the gunner, who points the turret.</summary>
	[Property] public VehicleSeat Gunner { get; set; }
	/// <summary>The seat of whoever points the turret while no player is the gunner, if there is one.</summary>
	[Property] public VehicleSeat StandIn { get; set; }
	/// <summary>The guns of the turret. The first one is the one that is aimed.</summary>
	[Property] public List<VehicleGun> Guns { get; set; } = [];

	// The bones of the turret's model.

	/// <summary>The bone that turns left and right.</summary>
	[Property] public GameObject Turn { get; set; }
	/// <summary>The bone on it that goes up and down with the gun.</summary>
	[Property] public GameObject Tilt { get; set; }
	/// <summary>The bone of the barrel, which slides back when the gun fires.</summary>
	[Property] public GameObject Barrel { get; set; }
	/// <summary>How far the barrel slides back, in inches.</summary>
	[Property] public float Recoil { get; set; }
	/// <summary>How long the barrel takes to come forward again, in seconds.</summary>
	[Property] public float ReturnTime { get; set; } = 0.9f;
	/// <summary>The bone of the second of two barrels that fire in turn.</summary>
	[Property] public GameObject OtherBarrel { get; set; }
	/// <summary>
	/// The bone of a rod that slides ahead and back so that its end keeps to a point of the gun as that goes up and down.
	/// </summary>
	[Property] public GameObject Rod { get; set; }
	/// <summary>The point that the rod keeps to, seen from the point that the level gun goes up and down about.</summary>
	[Property] public Vector3 RodEnd { get; set; }
	/// <summary>Degrees above level that the gun points while the rod is where the game's model has it.</summary>
	[Property] public float RodRaised { get; set; }
	/// <summary>The bone of the hatch's lid, which is open while somebody is in the gunner's seat.</summary>
	[Property] public GameObject Lid { get; set; }

	/// <summary>
	/// The bone of the tray that brings the shells for the first gun in line with its breech once the gun is level. The tray doesn't go up
	/// and down with the gun.
	/// </summary>
	[Property] public GameObject Tray { get; set; }
	/// <summary>Degrees to the left that the tray is swung out of the way while nobody loads.</summary>
	[Property] public float TrayAside { get; set; }
	/// <summary>The spade that the vehicle holds on to the ground with.</summary>
	[Property] public VehicleSpade Spade { get; set; }

	/// <summary>Where the left hand of whoever stands at the gun goes.</summary>
	[Property] public GameObject LeftHand { get; set; }
	/// <summary>Where the right hand of whoever stands at the gun goes.</summary>
	[Property] public GameObject RightHand { get; set; }
	/// <summary>
	/// How far behind the grips the gunner stands, in inches. At the edge of the floor, they turn to grips that are further away, and lean
	/// over to them. 0 for a gunner who just turns with the gun.
	/// </summary>
	[Property] public float ArmLength { get; set; }
	/// <summary>Where there is floor for that gunner to stand on.</summary>
	[Property] public BBox Floor { get; set; }

	/// <summary>The lowest and the highest that the gun points, in degrees above level.</summary>
	[Property] public Vector2 PitchRange { get; set; } = new( -5, 18 );
	/// <summary>The furthest that the turret turns to the right and to the left, in degrees to the left of ahead.</summary>
	[Property] public Vector2 YawRange { get; set; } = new( -180, 180 );
	/// <summary>Where the turret points until somebody takes it, in degrees to the left of ahead.</summary>
	[Property] public float RestYaw { get; set; }
	/// <summary>How far the barrel is above the point that the gun goes up and down about, in inches.</summary>
	[Property] public float Above { get; set; }
	/// <summary>Nearer to straight ahead than this, in degrees, the gun has to stay above something in front of it.</summary>
	[Property] public float FrontYaw { get; set; }
	/// <summary>The lowest that the gun points over what is in front of it, in degrees above level.</summary>
	[Property] public float FrontPitch { get; set; } = -90;
	/// <summary>Further from straight ahead than this, in degrees, the gun has to stay above something behind it.</summary>
	[Property] public float RearYaw { get; set; } = 180;
	/// <summary>The lowest that the gun points over what is behind it, in degrees above level.</summary>
	[Property] public float RearPitch { get; set; } = -90;
	/// <summary>How fast the turret turns, in degrees per second.</summary>
	[Property] public float TurnSpeed { get; set; }
	/// <summary>How fast the gun goes up and down, in degrees per second.</summary>
	[Property] public float TiltSpeed { get; set; }

	/// <summary>The gunsight. Without one, the gunner only has their eyes.</summary>
	[Property] public GameObject Sight { get; set; }
	/// <summary>How many times nearer things look through the gunsight.</summary>
	[Property] public float Zoom { get; set; } = 1;
	/// <summary>
	/// What is hidden while the gunner looks through the gunsight, which sits between parts that they would see from the inside.
	/// </summary>
	[Property] public ModelRenderer Hull { get; set; }
	/// <summary>
	/// How far away the view is for a gunner who looks at the turret from outside, in inches. 0 for a gunner who isn't inside.
	/// </summary>
	[Property] public float OutsideDistance { get; set; }

	/// <summary>Degrees to the left of ahead that the turret points.</summary>
	[Sync( SyncFlags.FromHost )] public float Yaw { get; private set; }
	/// <summary>Degrees above level that the gun points.</summary>
	[Sync( SyncFlags.FromHost )] public float Pitch { get; private set; }
	/// <summary>Whether the loading tray is swung in behind the breech, or on its way there.</summary>
	[Sync( SyncFlags.FromHost )] bool IsTrayIn { get; set; }

	/// <summary>The button that looks through the gunsight.</summary>
	const string ZoomAction = "Run";
	/// <summary>How far the gunner can aim, in inches.</summary>
	internal const float Range = 20000;
	/// <summary>What is nearer than this is beside the turret rather than in front of it, in inches.</summary>
	const float Nearest = 200;
	/// <summary>
	/// How fast the drawn turret follows where it points, and the seconds between two messages about what it should point at.
	/// </summary>
	const float Rate = 30, Interval = 0.04f;
	/// <summary>How long the barrel takes to slide back, in seconds.</summary>
	const float RecoilTime = 0.06f;
	/// <summary>
	/// How far a shot throws up a machine gun without a firing clip that says so, in degrees, and how long that takes to fade, in seconds.
	/// </summary>
	const float JoltAngle = 0.9f, JoltTime = 0.05f;
	/// <summary>How far the view is above the turret for somebody who looks at it from outside, in inches.</summary>
	const float OutsideHeight = 70;
	/// <summary>
	/// The steepest that the view from outside looks up at the turret, in degrees. For anything higher the view only tilts, or it would be
	/// down on the ground beside the vehicle.
	/// </summary>
	const float OutsideSteepest = 18;
	/// <summary>Degrees that the lid of a hatch opens.</summary>
	const float LidAngle = 105;
	/// <summary>
	/// How long the loading tray takes to swing and how long it stays behind the breech, in seconds, and how near to level the gun is for
	/// that, in degrees.
	/// </summary>
	const float TraySwing = 1.5f, Ramming = 3, Level = 0.3f;
	/// <summary>Sound of the game for the loading tray.</summary>
	const string TraySound = "DoorHandles.Metal_Old_Open";

	/// <summary>On the host, the player who sent the target and the triggers.</summary>
	PlayerController _aimer;
	/// <summary>On the host, the point in the world that this player looks at.</summary>
	Vector3? _target;
	/// <summary>
	/// Which guns' triggers are held: on the host as it was told, and on the machine of whoever points the turret as it last told the host.
	/// </summary>
	bool[] _triggers = [], _sent = [];
	/// <summary>When the host is told of the target again.</summary>
	TimeUntil _nextMessage;
	/// <summary>How long ago each of the two barrels fired.</summary>
	readonly TimeSince[] _sinceRecoil = [10, 10];
	/// <summary>Where each of the two barrels is while it doesn't slide.</summary>
	readonly Vector3[] _barrelRest = new Vector3[2];
	/// <summary>How long ago a machine gun fired, and the belt whose clip shakes it, if it has one.</summary>
	TimeSince _sinceJolt = 10;
	VehicleGunBelt _jolting;
	/// <summary>Where the turret, the gun and the lid are drawn, in degrees.</summary>
	float _yaw, _pitch, _lid;
	/// <summary>Where the loading tray is drawn, in degrees.</summary>
	float? _tray;
	/// <summary>Where the rod is in the game's model.</summary>
	Vector3? _rodRest;

	/// <summary>
	/// How far the crew is with a shell that goes in over the tray: the gun comes down level, the tray is behind the breech, and it swings
	/// out of the way again.
	/// </summary>
	enum Drill { None, Leveling, Ramming, Clearing }
	Drill _drill;
	TimeSince _sinceDrill;
	/// <summary>Whether the crew has started with the shell that is on its way in, or found no time for it.</summary>
	bool _isDrilled;
	/// <summary>Where the gun goes back to after loading if nobody points it, in degrees above level.</summary>
	float? _before;
	/// <summary>The player who looks through the gunsight on this machine, and how fast their view moved before that.</summary>
	PlayerController _zoomed;
	float _sensitivity;

	/// <summary>The player who points the turret.</summary>
	internal PlayerController Aimer =>
		Gunner?.GetOccupant() is { IsValid: true } gunner ? gunner : StandIn?.GetOccupant();

	/// <summary>On the host, the line from the eyes of whoever points the turret to what they look at.</summary>
	internal (Vector3 From, Vector3 To)? Line =>
		_target is { } target && Aimer is { IsValid: true } aimer ? (aimer.EyeTransform.Position, target) : null;

	/// <summary>Direction that the turret faces seen from above, in degrees.</summary>
	internal float Heading => Turn.WorldRotation.Forward.EulerAngles.yaw;

	GameObject[] Bones => [.. new[] { Turn, Tilt, Barrel, OtherBarrel, Lid, Tray, Rod }.Where( bone => bone.IsValid() )];
	GameObject[] Barrels => [Barrel, OtherBarrel];

	protected override void OnEnabled()
	{
		foreach ( var bone in Bones ) bone.Flags |= GameObjectFlags.ProceduralBone;
		if ( Networking.IsHost && RestYaw != 0 ) Yaw = _yaw = RestYaw;
		for ( var i = 0; i < Barrels.Length; i++ )
			if ( Barrels[i].IsValid() ) _barrelRest[i] = Barrels[i].LocalPosition;
	}

	protected override void OnDisabled() => ZoomIn( null );

	protected override void OnUpdate()
	{
		Pose();
		if ( Application.IsDedicatedServer ) return;
		var aimer = Aimer;
		var isMine = aimer.IsValid() && !aimer.IsProxy;
		ZoomIn( isMine && IsThroughSight( aimer ) ? aimer : null );
		if ( Hull.IsValid() )
			Hull.RenderType = _zoomed.IsValid() ? ModelRenderer.ShadowRenderType.ShadowsOnly : ModelRenderer.ShadowRenderType.On;
		if ( !isMine )
		{
			_sent = [];
			return;
		}

		if ( _sent.Length != Guns.Count ) _sent = new bool[Guns.Count];
		// In a menu, the same buttons do something else.
		var triggers = Guns.Select( gun => !Input.MouseCursorVisible && Input.Down( gun.Action ) ).ToArray();
		if ( !triggers.SequenceEqual( _sent ) ) SetTriggers( aimer, _sent = triggers );
		if ( _nextMessage )
		{
			_nextMessage = Interval;
			SetTarget( aimer, FindTarget() );
		}
		DrawReadout();
	}

	/// <summary>Moves the bones to where the host says that they are, a little smoother.</summary>
	void Pose()
	{
		var share = 1 - MathF.Exp( -Rate * Time.Delta );
		_yaw += MathX.DeltaDegrees( _yaw, Yaw ) * share;
		_pitch += (Pitch - _pitch) * share;
		Turn.LocalRotation = Rotation.FromYaw( _yaw );
		Tilt.LocalRotation = Rotation.FromPitch( -_pitch - Shake );
		for ( var i = 0; i < Barrels.Length; i++ )
		{
			if ( !Barrels[i].IsValid() ) continue;
			float since = _sinceRecoil[i];
			// The barrel slides back quickly, and comes forward again slower and slower.
			var back = since < RecoilTime ? since / RecoilTime
				: MathF.Pow( 1 - ((since - RecoilTime) / ReturnTime).Clamp( 0, 1 ), 2 );
			Barrels[i].LocalPosition = _barrelRest[i] + Vector3.Backward * Recoil * back;
		}
		if ( ArmLength > 0 ) PlaceGunner();
		if ( Rod.IsValid() )
		{
			_rodRest ??= Rod.LocalPosition;
			var (now, inModel) = (Rotation.FromPitch( -_pitch ) * RodEnd, Rotation.FromPitch( -RodRaised ) * RodEnd);
			Rod.LocalPosition = _rodRest.Value + Vector3.Forward * (now.x - inModel.x);
		}
		if ( Tray.IsValid() )
		{
			var aside = IsTrayIn ? 0 : TrayAside;
			_tray = (_tray ?? aside).Approach( aside, MathF.Abs( TrayAside ) / TraySwing * Time.Delta );
			Tray.LocalRotation = Rotation.FromYaw( _tray.Value );
		}
		if ( !Lid.IsValid() ) return;
		_lid = _lid.Approach( Gunner.IsValid() && Gunner.IsOccupied ? LidAngle : 0, Time.Delta * 400 );
		Lid.LocalRotation = Rotation.FromPitch( -_lid );
	}

	/// <summary>How far the last shot of a machine gun throws the gun up now, in degrees.</summary>
	float Shake
	{
		get
		{
			if ( _jolting.IsValid() ) return _jolting.Jolt;
			return _sinceJolt < 1 ? JoltAngle * MathF.Exp( -_sinceJolt / JoltTime ) : 0;
		}
	}

	/// <summary>
	/// Moves the gunner to where there is floor, and turns and leans them toward the grips. Their seat turns with the gun by itself.
	/// </summary>
	void PlaceGunner()
	{
		// How much further their arms reach than they are usually held, and how high their shoulders are, in inches.
		const float Stretch = 4, Shoulders = 57;
		// The furthest that they turn and lean, in degrees.
		const float MostTurn = 65, MostLean = 11;

		// All of this is on the floor, seen from what the gun turns on.
		var hands = (LeftHand.WorldPosition + RightHand.WorldPosition) / 2;
		var grips = Turn.Parent.WorldTransform.PointToLocal( hands ).WithZ( Floor.Center.z );
		var place = Floor.ClosestPoint( grips + Turn.LocalRotation.Backward * ArmLength );
		// The gunner moves along the edge of the floor until the grips are near enough, or as near as they get.
		for ( var i = 0; i < 4 && place.Distance( grips ) > ArmLength + Stretch; i++ )
			place = Floor.ClosestPoint( grips + (place - grips).Normal * (ArmLength + Stretch) );

		var reach = grips - place;
		var missing = MathF.Max( 0, reach.Length - ArmLength );
		var aside = MathX.DeltaDegrees( Turn.LocalRotation.Yaw(), MathF.Atan2( reach.y, reach.x ).RadianToDegree() );
		var turn = (aside * MathF.Min( missing / (Stretch * 1.5f), 1 )).Clamp( -MostTurn, MostTurn );
		var lean = MathF.Min( MathF.Asin( MathF.Min( missing / Shoulders, 1 ) ).RadianToDegree(), MostLean );

		// The gunner turns and leans about their feet.
		var seat = Gunner.GameObject;
		seat.LocalRotation = Rotation.FromYaw( turn ) * Rotation.FromPitch( lean );
		seat.LocalPosition = Turn.LocalRotation.Inverse * (place - Turn.LocalPosition)
			- seat.LocalRotation * Gunner.SeatPosition.LocalPosition;
	}

	/// <summary>Has one of the barrels slide back.</summary>
	internal void Kick( bool isOther ) => _sinceRecoil[isOther ? 1 : 0] = 0;

	/// <summary>Has a machine gun shake with a shot. If its belt has a clip, that says how.</summary>
	internal void Jolt( VehicleGunBelt belt ) => (_sinceJolt, _jolting) = (0, belt);

	/// <summary>What is hit by a line through the world that starts at the vehicle.</summary>
	SceneTraceResult TraceLine( Vector3 from, Vector3 to ) => Scene.Trace.Ray( from, to )
		.IgnoreGameObjectHierarchy( GameObject.Root )
		.WithoutTags( SandboxVehicle.NoTarget )
		.UseHitboxes()
		.Run();

	/// <summary>The point in the world that is in the middle of the screen.</summary>
	Vector3 FindTarget()
	{
		// This is the player's own view. The camera itself can be somewhere else.
		var look = Scene.Camera.View.ForwardRay;
		// Seen from outside, only what is beyond the vehicle counts.
		var start = look.Project( MathF.Max( 0, (Turn.WorldPosition - look.Position).Dot( look.Forward ) ) );
		var far = start + look.Forward * Range;
		var hit = TraceLine( start, far );
		var isInFront = hit.Hit && !hit.StartedSolid && hit.EndPosition.Distance( Turn.WorldPosition ) > Nearest;
		return isInFront ? hit.EndPosition : far;
	}

	/// <summary>On the host, whether a player who sends something is the one who points the turret.</summary>
	bool IsAimer( PlayerController player ) => player.IsValid() && player == Aimer
		&& (Rpc.Caller == Connection.Local || player.Network.Owner == Rpc.Caller);

	/// <summary>Tells the host what the player looks at.</summary>
	[Rpc.Host( NetFlags.Unreliable )]
	void SetTarget( PlayerController player, Vector3 target )
	{
		if ( !IsAimer( player ) ) return;
		_aimer = player;
		_target = target;
	}

	/// <summary>Tells the host which triggers the player holds.</summary>
	[Rpc.Host]
	void SetTriggers( PlayerController player, bool[] down )
	{
		if ( !IsAimer( player ) ) return;
		_aimer = player;
		_triggers = down;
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
		var isLevel = Tray.IsValid() && Guns.Count > 0 && LoadOverTray( Guns[0] );
		if ( _target is { } target ) TurnTo( target, isLevel );
		else if ( (isLevel ? 0 : _before) is { } rest ) Pitch = Pitch.Approach( rest, TiltSpeed * Time.Delta );
		for ( var i = 0; i < Guns.Count; i++ )
		{
			// The first gun doesn't fire while the crew loads it over the tray.
			var isHeld = i < _triggers.Length && _triggers[i] && (i > 0 || _drill == Drill.None);
			Guns[i].Simulate( _aimer, isHeld );
		}
	}

	/// <summary>
	/// Shows how the first gun is loaded over the tray. After a shot the gun comes down level, and the tray swings in behind it with the
	/// next shell. Once the shell is in and the tray out of the way, the gun goes back to where its gunner wants it. None of this is seen
	/// if the time that loading takes is set so low that there is no time for it.
	/// </summary>
	/// <returns>Whether the gun has to be level.</returns>
	bool LoadOverTray( VehicleGun gun )
	{
		void Next( Drill drill )
		{
			(_drill, _sinceDrill) = (drill, 0);
			IsTrayIn = drill == Drill.Ramming;
			if ( drill is Drill.Ramming or Drill.Clearing ) ShowTray();
		}

		if ( gun.IsReady ) _isDrilled = false;
		switch ( _drill )
		{
			case Drill.None:
				if ( _isDrilled || !gun.IsLoading ) return false;
				_isDrilled = true;
				var needed = ReturnTime + 2 * MathF.Abs( Pitch ) / TiltSpeed + 2 * TraySwing + Ramming;
				if ( gun.TimeLeft < needed ) return false;
				_before = Pitch;
				Next( Drill.Leveling );
				return false;
			case Drill.Leveling:
				// The gun stays up until the barrel is back where it was.
				if ( _sinceDrill < ReturnTime ) return false;
				if ( MathF.Abs( Pitch ) < Level ) Next( Drill.Ramming );
				return true;
			case Drill.Ramming:
				if ( _sinceDrill > TraySwing + Ramming ) Next( Drill.Clearing );
				return true;
			default:
				if ( _sinceDrill < TraySwing ) return true;
				Next( Drill.None );
				return false;
		}
	}

	/// <summary>Plays the sound of the loading tray for everybody.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Unreliable )]
	void ShowTray()
	{
		if ( Application.IsDedicatedServer || !Tray.IsValid() || Guns.Count == 0 ) return;
		if ( Sounds.Sound( TraySound, Guns[0].MountName ) is { } sound ) Tray.PlaySound( sound );
	}

	/// <summary>
	/// Turns the turret and tilts the gun for one tick, so that the line of the barrel gets nearer to a point. The barrel can be to the
	/// side of the middle of the turret, and above the point that the gun goes up and down about.
	/// </summary>
	/// <param name="target">The point in the world.</param>
	/// <param name="isLevel">Whether the gun has to be level, and only the turret follows.</param>
	void TurnTo( Vector3 target, bool isLevel )
	{
		// Where to point to hit the target.
		var ahead = Turn.Parent.WorldTransform.PointToLocal( target ) - Turn.LocalPosition;
		var gun = Tilt.LocalPosition;
		var away = MathF.Max( ahead.WithZ( 0 ).Length, MathF.Abs( gun.y ) + 1 );
		var yaw = (MathF.Atan2( ahead.y, ahead.x ) - MathF.Asin( gun.y / away )).RadianToDegree();
		var level = new Vector2( MathF.Max( MathF.Sqrt( away * away - gun.y * gun.y ) - gun.x, 1 ), ahead.z - gun.z );
		var pitch = (MathF.Atan2( level.y, level.x ) - MathF.Asin( (Above / level.Length).Clamp( -1, 1 ) )).RadianToDegree();

		// A turret that can go all the way around takes the short way there.
		var turn = TurnSpeed * Time.Delta;
		var middle = (YawRange.x + YawRange.y) / 2;
		float left;
		if ( YawRange.y - YawRange.x >= 360 ) left = MathX.DeltaDegrees( Yaw, yaw );
		else
		{
			var wanted = (middle + MathX.DeltaDegrees( middle, yaw )).Clamp( YawRange.x, YawRange.y );
			left = wanted - (middle + MathX.DeltaDegrees( middle, Yaw ));
		}
		Yaw = MathX.DeltaDegrees( 0, Yaw + left.Clamp( -turn, turn ) );

		var lowest = Lowest( MathF.Abs( MathX.DeltaDegrees( 0, yaw ) ) );
		Pitch = Pitch.Approach( (isLevel ? 0 : pitch).Clamp( lowest, PitchRange.y ), TiltSpeed * Time.Delta );
	}

	/// <summary>
	/// The lowest that the gun may point on its way around, in degrees above level. It has to be up by the time that it gets to what is in
	/// its way.
	/// </summary>
	/// <param name="wanted">How far from straight ahead the turret is going to point, in degrees.</param>
	float Lowest( float wanted )
	{
		// How far the turret turns while the gun goes up to a pitch, in degrees.
		float Early( float pitch ) => TiltSpeed > 0 ? MathF.Max( 0, pitch - Pitch ) / TiltSpeed * TurnSpeed : 0;
		var now = MathF.Abs( Yaw );
		var rear = RearYaw - Early( RearPitch );
		var front = FrontYaw > 0 ? FrontYaw + Early( FrontPitch ) : 0;
		var lowest = PitchRange.x;
		if ( now > rear && wanted > rear || now > RearYaw ) lowest = MathF.Max( lowest, RearPitch );
		if ( now < front && wanted < front || now < FrontYaw ) lowest = MathF.Max( lowest, FrontPitch );
		return lowest;
	}

	/// <summary>Puts a part of what the guns hold back in them, as an ammunition box does.</summary>
	bool ITakesAmmunition.Resupply() => Guns.Count( gun => gun.Resupply() ) > 0;

	// What the gunner sees.

	/// <summary>Whether a player looks through the gunsight.</summary>
	bool IsThroughSight( PlayerController player ) => Sight.IsValid() && player == Gunner?.GetOccupant()
		&& !player.ThirdPerson && !Input.MouseCursorVisible && Input.Down( ZoomAction );

	/// <summary>
	/// Starts to look through the gunsight, or stops if there is no player. The mouse moves the view as many times slower as things look
	/// nearer.
	/// </summary>
	void ZoomIn( PlayerController player )
	{
		if ( player == _zoomed ) return;
		if ( _zoomed.IsValid() ) _zoomed.LookSensitivity = _sensitivity;
		_zoomed = player;
		if ( !player.IsValid() ) return;
		_sensitivity = player.LookSensitivity;
		player.LookSensitivity = _sensitivity / Zoom;
	}

	/// <summary>The camera is moved after the player's own code has done so.</summary>
	int ICameraModifier.CameraOrder => 110;

	/// <summary>Puts the camera at the gunsight, or outside of the vehicle.</summary>
	void ICameraModifier.ModifyCamera( CameraComponent camera, ref CameraView view )
	{
		if ( Scene.Camera != camera || Gunner?.GetOccupant() is not { IsValid: true, IsProxy: false } gunner ) return;
		if ( _zoomed == gunner )
		{
			view.Position = Sight.WorldPosition;
			view.FieldOfView = (MathF.Atan( MathF.Tan( view.FieldOfView.DegreeToRadian() / 2 ) / Zoom ) * 2).RadianToDegree();
		}
		else if ( gunner.ThirdPerson && OutsideDistance > 0 )
		{
			var middle = Turn.WorldPosition + Vector3.Up * OutsideHeight;
			var angles = view.Rotation.Angles();
			var back = Rotation.From( MathF.Max( angles.pitch, -OutsideSteepest ), angles.yaw, 0 ).Backward;
			var wanted = middle + back * OutsideDistance + Vector3.Up * OutsideHeight;
			view.Position = Scene.Trace.Sphere( 8, middle, wanted ).WithTag( "world" )
				.IgnoreGameObjectHierarchy( GameObject.Root ).Run().EndPosition;
		}
	}

	/// <summary>
	/// Draws a cross in the middle of the screen, a ring where the barrel points, which comes after it, what each gun has left, and what
	/// other buttons do. Sizes are for a screen that is 1080 pixels high.
	/// </summary>
	void DrawReadout()
	{
		if ( !Scene.Camera.IsValid() || VehicleDisplay.IsHudHidden || Guns.Count == 0 ) return;
		using var painter = Scene.Camera.BeginHud();
		var screen = Scene.Camera.ScreenRect.Size;
		var scale = screen.y / 1080;
		var white = Color.White.WithAlpha( 0.8f );
		var middle = screen * 0.5f;
		painter.Fill = white;
		painter.Rect( new Rect( middle.x - 7 * scale, middle.y - scale, 14 * scale, 2 * scale ) );
		painter.Rect( new Rect( middle.x - scale, middle.y - 7 * scale, 2 * scale, 14 * scale ) );

		var muzzle = Guns[0].Line;
		var hit = TraceLine( muzzle.Position, muzzle.Position + muzzle.Forward * Range );
		var point = Scene.Camera.PointToScreenPixels( hit.EndPosition, out var isBehind );
		if ( !isBehind )
		{
			painter.Fill = Guns[0].IsReady ? white : new Color( 1, 0.55f, 0.1f );
			painter.Ring( point, 10 * scale, 12 * scale );
		}

		for ( var i = 0; i < Guns.Count; i++ )
		{
			var gun = Guns[i];
			var key = Guns.Count > 1 ? $"{Input.GetButtonOrigin( gun.Action ) ?? gun.Action}   " : "";
			painter.TextStyle = new TextStyle
			{
				Color = gun.IsReady ? Color.White : new Color( 1, 0.55f, 0.2f ),
				FontSize = 22 * scale,
				Alignment = TextFlag.Center
			};
			painter.Text( $"{key}{gun.Title}   {gun.Note}",
				new Rect( middle.x - 400 * scale, screen.y * 0.8f + i * 30 * scale, 800 * scale, 30 * scale ) );
		}

		painter.TextStyle = new TextStyle { Color = white, FontSize = 18 * scale, Alignment = TextFlag.Center };
		var hints = new List<(string Button, string Text)>();
		if ( Spade.IsValid() ) hints.Add( (VehicleSpade.Action, Spade.Note) );
		if ( Sight.IsValid() && _zoomed is null && Gunner?.GetOccupant() is { IsValid: true, IsProxy: false, ThirdPerson: false } )
			hints.Add( (ZoomAction, "gunsight") );
		for ( var i = 0; i < hints.Count; i++ )
			painter.Text( $"{Input.GetButtonOrigin( hints[i].Button ) ?? hints[i].Button}   {hints[i].Text}",
				new Rect( middle.x - 400 * scale, screen.y * 0.8f + (Guns.Count * 30 + i * 26) * scale, 800 * scale, 26 * scale ) );
	}
}
