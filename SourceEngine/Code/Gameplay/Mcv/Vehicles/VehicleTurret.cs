using System;

namespace Source1.Mcv;

/// <summary>
/// Points the guns of a vehicle at what its gunner looks at, no faster than the real ones turn. They keep to that spot while the vehicle turns and
/// rocks under them. With no player in the gunner's seat the driver points them, so that somebody who plays alone can fight too.
/// The host turns them and fires, and everybody sees where they are. The same goes for a gun out in the open, which its gunner has in their hands.
/// </summary>
[Title( "Vehicle Turret" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleTurret : Component, ICameraModifier, ITakesAmmunition
{
	[Property] public VehicleSeat Gunner { get; set; }
	/// <summary>Whoever points it while no player is the gunner, if anybody does.</summary>
	[Property] public VehicleSeat StandIn { get; set; }
	[Property] public List<VehicleGun> Guns { get; set; } = [];

	// The bones of the turret's model.
	/// <summary>Turns left and right.</summary>
	[Property] public GameObject Turn { get; set; }
	/// <summary>Goes up and down in it.</summary>
	[Property] public GameObject Tilt { get; set; }
	/// <summary>Slides back when it fires, by this much, and takes these seconds to come forward again.</summary>
	[Property] public GameObject Barrel { get; set; }
	[Property] public float Recoil { get; set; }
	[Property] public float ReturnTime { get; set; } = 0.9f;
	/// <summary>The second of two that fire in turn.</summary>
	[Property] public GameObject OtherBarrel { get; set; }
	/// <summary>A rod that slides so far that it keeps to a point of what goes up and down, seen from what that goes about. The model has it so many degrees up.</summary>
	[Property] public GameObject Rod { get; set; }
	[Property] public Vector3 RodEnd { get; set; }
	[Property] public float RodRaised { get; set; }
	/// <summary>A lid that is open while somebody is in the hatch.</summary>
	[Property] public GameObject Lid { get; set; }

	/// <summary>
	/// What brings the shells for the first gun in line with its breech, once that is level, and how far to the left it is out of the way otherwise. It
	/// doesn't go up and down with the gun.
	/// </summary>
	[Property] public GameObject Tray { get; set; }
	[Property] public float TrayAside { get; set; }
	/// <summary>What it holds on to the ground with.</summary>
	[Property] public VehicleSpade Spade { get; set; }

	/// <summary>Where the hands of whoever stands at it go.</summary>
	[Property] public GameObject LeftHand { get; set; }
	[Property] public GameObject RightHand { get; set; }
	/// <summary>
	/// How far behind those they stand, if they don't just turn with it, and where there is floor for that. At its edge they turn to grips that are
	/// further away, and lean over to them.
	/// </summary>
	[Property] public float ArmLength { get; set; }
	[Property] public BBox Floor { get; set; }

	/// <summary>How far down and up it goes, in degrees above level.</summary>
	[Property] public Vector2 PitchRange { get; set; } = new( -5, 18 );
	/// <summary>How far it turns to the right and to the left of ahead.</summary>
	[Property] public Vector2 YawRange { get; set; } = new( -180, 180 );
	/// <summary>Where it points until somebody takes it, to the left of ahead.</summary>
	[Property] public float RestYaw { get; set; }
	/// <summary>How far above the point that it goes up and down about its barrel is.</summary>
	[Property] public float Above { get; set; }
	/// <summary>Nearer than this to straight ahead it has to stay above something in front of it, at this angle at least.</summary>
	[Property] public float FrontYaw { get; set; }
	[Property] public float FrontPitch { get; set; } = -90;
	/// <summary>Further than this from straight ahead it has to stay above something behind it, at this angle at least.</summary>
	[Property] public float RearYaw { get; set; } = 180;
	[Property] public float RearPitch { get; set; } = -90;
	/// <summary>In degrees a second.</summary>
	[Property] public float TurnSpeed { get; set; }
	[Property] public float TiltSpeed { get; set; }

	/// <summary>The gunsight, and how many times nearer things look through it. Without one, the gunner only has their eyes.</summary>
	[Property] public GameObject Sight { get; set; }
	[Property] public float Zoom { get; set; } = 1;
	/// <summary>The sight sits between parts that the gunner would see from the inside, so they don't see these through it.</summary>
	[Property] public ModelRenderer Hull { get; set; }
	/// <summary>For a gunner who sits in it: how far away they are when they look at it from outside, in inches.</summary>
	[Property] public float OutsideDistance { get; set; }

	[Sync( SyncFlags.FromHost )] public float Yaw { get; private set; }
	[Sync( SyncFlags.FromHost )] public float Pitch { get; private set; }
	[Sync( SyncFlags.FromHost )] bool IsTrayIn { get; set; }

	const string ZoomAction = "Run";
	internal const float Range = 20000;
	/// <summary>What is nearer than this, in inches, is beside it rather than in front of it.</summary>
	const float Nearest = 200;
	/// <summary>How fast what is seen of it follows where it is, and the seconds between two messages about what it should point at.</summary>
	const float Rate = 30, Interval = 0.04f;
	/// <summary>How long the barrel takes to slide back, in seconds.</summary>
	const float RecoilTime = 0.06f;
	/// <summary>How far a shot throws up a machine gun whose own clip doesn't say, in degrees, and how fast that goes, in seconds.</summary>
	const float JoltAngle = 0.9f, JoltTime = 0.05f;
	/// <summary>In inches, for somebody who looks at it from outside.</summary>
	const float OutsideHeight = 70;
	/// <summary>The steepest that they look up at it. For anything higher the view only tilts, or it would be down on the ground beside it.</summary>
	const float OutsideSteepest = 18;
	const float LidAngle = 105;
	/// <summary>The seconds that a loading tray takes to swing, and that it is behind the breech for. And how near to level the gun is for that, in degrees.</summary>
	const float TraySwing = 1.5f, Ramming = 3, Level = 0.3f;
	const string TraySound = "DoorHandles.Metal_Old_Open";

	PlayerController _aimer;
	Vector3? _target;
	bool[] _triggers = [], _sent = [];
	TimeUntil _nextMessage;
	readonly TimeSince[] _sinceRecoil = [10, 10];
	readonly Vector3[] _barrelRest = new Vector3[2];
	TimeSince _sinceJolt = 10;
	VehicleGunBelt _jolting;
	float _yaw, _pitch, _lid;
	float? _tray;
	Vector3? _rodRest;

	/// <summary>How far the crew is with a shell that goes in over the tray.</summary>
	enum Drill { None, Leveling, Ramming, Clearing }
	Drill _drill;
	TimeSince _sinceDrill;
	bool _isDrilled;
	/// <summary>Where it goes back to if nobody points it.</summary>
	float? _before;
	PlayerController _zoomed;
	float _sensitivity;

	/// <summary>The player who points it.</summary>
	internal PlayerController Aimer => Gunner?.GetOccupant() is { IsValid: true } gunner ? gunner : StandIn?.GetOccupant();

	/// <summary>On the host: from the eyes of whoever points it to what they look at.</summary>
	internal (Vector3 From, Vector3 To)? Line => _target is { } target && Aimer is { IsValid: true } aimer ? (aimer.EyeTransform.Position, target) : null;

	/// <summary>Which way it faces, seen from above.</summary>
	internal float Heading => Turn.WorldRotation.Forward.EulerAngles.yaw;

	GameObject[] Bones => [.. new[] { Turn, Tilt, Barrel, OtherBarrel, Lid, Tray, Rod }.Where( bone => bone.IsValid() )];
	GameObject[] Barrels => [Barrel, OtherBarrel];

	protected override void OnEnabled()
	{
		foreach ( var bone in Bones ) bone.Flags |= GameObjectFlags.ProceduralBone;
		if ( Networking.IsHost && RestYaw != 0 ) Yaw = _yaw = RestYaw;
		for ( var i = 0; i < Barrels.Length; i++ ) if ( Barrels[i].IsValid() ) _barrelRest[i] = Barrels[i].LocalPosition;
	}

	protected override void OnDisabled() => ZoomIn( null );

	protected override void OnUpdate()
	{
		Pose();
		if ( Application.IsDedicatedServer ) return;
		var aimer = Aimer;
		var isMine = aimer.IsValid() && !aimer.IsProxy;
		ZoomIn( isMine && IsThroughSight( aimer ) ? aimer : null );
		if ( Hull.IsValid() ) Hull.RenderType = _zoomed.IsValid() ? ModelRenderer.ShadowRenderType.ShadowsOnly : ModelRenderer.ShadowRenderType.On;
		if ( !isMine )
		{
			_sent = [];
			return;
		}

		if ( _sent.Length != Guns.Count ) _sent = new bool[Guns.Count];
		// The same buttons do something else in a menu.
		var triggers = Guns.Select( gun => !Input.MouseCursorVisible && Input.Down( gun.Action ) ).ToArray();
		if ( !triggers.SequenceEqual( _sent ) ) SetTriggers( aimer, _sent = triggers );
		if ( _nextMessage )
		{
			_nextMessage = Interval;
			SetTarget( aimer, FindTarget() );
		}
		DrawReadout();
	}

	void Pose()
	{
		var share = 1 - MathF.Exp( -Rate * Time.Delta );
		_yaw += MathX.DeltaDegrees( _yaw, Yaw ) * share;
		_pitch += (Pitch - _pitch) * share;
		Turn.LocalRotation = Rotation.FromYaw( _yaw );
		Tilt.LocalRotation = Rotation.FromPitch( -_pitch - (_jolting.IsValid() ? _jolting.Jolt : _sinceJolt < 1 ? JoltAngle * MathF.Exp( -_sinceJolt / JoltTime ) : 0) );
		for ( var i = 0; i < Barrels.Length; i++ )
		{
			if ( !Barrels[i].IsValid() ) continue;
			float since = _sinceRecoil[i];
			var back = since < RecoilTime ? since / RecoilTime : MathF.Pow( 1 - ((since - RecoilTime) / ReturnTime).Clamp( 0, 1 ), 2 );
			Barrels[i].LocalPosition = _barrelRest[i] + Vector3.Backward * Recoil * back;
		}
		if ( ArmLength > 0 ) PlaceGunner();
		if ( Rod.IsValid() )
		{
			_rodRest ??= Rod.LocalPosition;
			Rod.LocalPosition = _rodRest.Value + Vector3.Forward * ((Rotation.FromPitch( -_pitch ) * RodEnd).x - (Rotation.FromPitch( -RodRaised ) * RodEnd).x);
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

	/// <summary>Their seat turns with the gun. This moves it to where they can stand.</summary>
	void PlaceGunner()
	{
		// How much further than that their arms are long enough for, how high their shoulders are, and how far they turn and lean.
		const float Stretch = 4, Shoulders = 57, MostTurn = 65, MostLean = 11;

		var grips = Turn.Parent.WorldTransform.PointToLocal( (LeftHand.WorldPosition + RightHand.WorldPosition) / 2 ).WithZ( Floor.Center.z );
		var place = Floor.ClosestPoint( grips + Turn.LocalRotation.Backward * ArmLength );
		// Along the edge until they are near enough, or as near as they get.
		for ( var i = 0; i < 4 && place.Distance( grips ) > ArmLength + Stretch; i++ )
			place = Floor.ClosestPoint( grips + (place - grips).Normal * (ArmLength + Stretch) );

		var reach = grips - place;
		var missing = MathF.Max( 0, reach.Length - ArmLength );
		var aside = MathX.DeltaDegrees( Turn.LocalRotation.Yaw(), MathF.Atan2( reach.y, reach.x ).RadianToDegree() );
		var turn = (aside * MathF.Min( missing / (Stretch * 1.5f), 1 )).Clamp( -MostTurn, MostTurn );
		var lean = MathF.Min( MathF.Asin( MathF.Min( missing / Shoulders, 1 ) ).RadianToDegree(), MostLean );

		// About their feet.
		var seat = Gunner.GameObject;
		seat.LocalRotation = Rotation.FromYaw( turn ) * Rotation.FromPitch( lean );
		seat.LocalPosition = Turn.LocalRotation.Inverse * (place - Turn.LocalPosition) - seat.LocalRotation * Gunner.SeatPosition.LocalPosition;
	}

	internal void Kick( bool isOther ) => _sinceRecoil[isOther ? 1 : 0] = 0;

	/// <summary>A machine gun shakes with every shot, as its belt's clip has it if there is one.</summary>
	internal void Jolt( VehicleGunBelt belt ) => (_sinceJolt, _jolting) = (0, belt);

	/// <summary>What is in the middle of the screen.</summary>
	Vector3 FindTarget()
	{
		// The camera itself stays where the player's own view is.
		var look = Scene.Camera.View.ForwardRay;
		// From outside, only what is beyond the vehicle counts.
		var start = look.Project( MathF.Max( 0, (Turn.WorldPosition - look.Position).Dot( look.Forward ) ) );
		var far = start + look.Forward * Range;
		var hit = Scene.Trace.Ray( start, far ).IgnoreGameObjectHierarchy( GameObject.Root ).WithoutTags( "trigger", "projectile", "playerclip" ).UseHitboxes().Run();
		return hit.Hit && !hit.StartedSolid && hit.EndPosition.Distance( Turn.WorldPosition ) > Nearest ? hit.EndPosition : far;
	}

	bool IsAimer( PlayerController player ) => player.IsValid() && player == Aimer && (Rpc.Caller == Connection.Local || player.Network.Owner == Rpc.Caller);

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
		for ( var i = 0; i < Guns.Count; i++ ) Guns[i].Simulate( _aimer, i < _triggers.Length && _triggers[i] && (i > 0 || _drill == Drill.None) );
	}

	/// <summary>
	/// After a shot the gun comes down level, the tray swings in behind it with the next shell, and once that is in and the tray out of the way, the gun
	/// goes back to where its gunner wants it. Somebody who has turned the time that loading takes down so far that there is none for this doesn't see it.
	/// Returns whether the gun has to be level.
	/// </summary>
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
				if ( gun.TimeLeft < ReturnTime + 2 * MathF.Abs( Pitch ) / TiltSpeed + 2 * TraySwing + Ramming ) return false;
				_before = Pitch;
				Next( Drill.Leveling );
				return false;
			case Drill.Leveling:
				// Not before the barrel is back where it was.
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

	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Unreliable )]
	void ShowTray()
	{
		if ( !Application.IsDedicatedServer && Tray.IsValid() && Guns.Count > 0 && Sounds.Sound( TraySound, Guns[0].MountName ) is { } sound ) Tray.PlaySound( sound );
	}

	/// <summary>Gets the line of the barrel, which can be next to the middle of the turret, nearer to that point.</summary>
	void TurnTo( Vector3 target, bool isLevel )
	{
		var ahead = Turn.Parent.WorldTransform.PointToLocal( target ) - Turn.LocalPosition;
		var gun = Tilt.LocalPosition;
		var away = MathF.Max( ahead.WithZ( 0 ).Length, MathF.Abs( gun.y ) + 1 );
		var yaw = (MathF.Atan2( ahead.y, ahead.x ) - MathF.Asin( gun.y / away )).RadianToDegree();
		var level = new Vector2( MathF.Max( MathF.Sqrt( away * away - gun.y * gun.y ) - gun.x, 1 ), ahead.z - gun.z );
		var pitch = (MathF.Atan2( level.y, level.x ) - MathF.Asin( (Above / level.Length).Clamp( -1, 1 ) )).RadianToDegree();

		var turn = TurnSpeed * Time.Delta;
		// One that can go all the way round takes the short way there.
		var middle = (YawRange.x + YawRange.y) / 2;
		var left = YawRange.y - YawRange.x >= 360 ? MathX.DeltaDegrees( Yaw, yaw )
			: (middle + MathX.DeltaDegrees( middle, yaw )).Clamp( YawRange.x, YawRange.y ) - (middle + MathX.DeltaDegrees( middle, Yaw ));
		Yaw = MathX.DeltaDegrees( 0, Yaw + left.Clamp( -turn, turn ) );
		Pitch = Pitch.Approach( (isLevel ? 0 : pitch).Clamp( Lowest( MathF.Abs( MathX.DeltaDegrees( 0, yaw ) ) ), PitchRange.y ), TiltSpeed * Time.Delta );
	}

	/// <summary>How low it may point on its way to that far from straight ahead. It has to be up by the time that it gets to what is in its way.</summary>
	float Lowest( float wanted )
	{
		float Early( float pitch ) => TiltSpeed > 0 ? MathF.Max( 0, pitch - Pitch ) / TiltSpeed * TurnSpeed : 0;
		var now = MathF.Abs( Yaw );
		var (rear, front) = (RearYaw - Early( RearPitch ), FrontYaw > 0 ? FrontYaw + Early( FrontPitch ) : 0);
		var lowest = PitchRange.x;
		if ( now > rear && wanted > rear || now > RearYaw ) lowest = MathF.Max( lowest, RearPitch );
		if ( now < front && wanted < front || now < FrontYaw ) lowest = MathF.Max( lowest, FrontPitch );
		return lowest;
	}

	/// <summary>Puts a part of what they hold back in its guns, as an ammunition box does.</summary>
	bool ITakesAmmunition.Resupply() => Guns.Count( gun => gun.Resupply() ) > 0;

	// What the gunner sees.

	bool IsThroughSight( PlayerController player ) => Sight.IsValid() && player == Gunner?.GetOccupant() && !player.ThirdPerson && !Input.MouseCursorVisible && Input.Down( ZoomAction );

	/// <summary>The mouse moves the view as much slower as it is nearer.</summary>
	void ZoomIn( PlayerController player )
	{
		if ( player == _zoomed ) return;
		if ( _zoomed.IsValid() ) _zoomed.LookSensitivity = _sensitivity;
		_zoomed = player;
		if ( !player.IsValid() ) return;
		_sensitivity = player.LookSensitivity;
		player.LookSensitivity = _sensitivity / Zoom;
	}

	/// <summary>After the player's own.</summary>
	int ICameraModifier.CameraOrder => 110;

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
			var wanted = middle + Rotation.From( MathF.Max( angles.pitch, -OutsideSteepest ), angles.yaw, 0 ).Backward * OutsideDistance + Vector3.Up * OutsideHeight;
			view.Position = Scene.Trace.Sphere( 8, middle, wanted ).WithTag( "world" ).IgnoreGameObjectHierarchy( GameObject.Root ).Run().EndPosition;
		}
	}

	/// <summary>A cross in the middle, a ring where the barrel points, which comes after it, and what each gun has left.</summary>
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
		var hit = Scene.Trace.Ray( muzzle.Position, muzzle.Position + muzzle.Forward * Range ).IgnoreGameObjectHierarchy( GameObject.Root ).WithoutTags( "trigger", "projectile", "playerclip" ).UseHitboxes().Run();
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
			painter.TextStyle = new TextStyle { Color = gun.IsReady ? Color.White : new Color( 1, 0.55f, 0.2f ), FontSize = 22 * scale, Alignment = TextFlag.Center };
			painter.Text( $"{key}{gun.Title}   {gun.Note}", new Rect( middle.x - 400 * scale, screen.y * 0.8f + i * 30 * scale, 800 * scale, 30 * scale ) );
		}
		painter.TextStyle = new TextStyle { Color = white, FontSize = 18 * scale, Alignment = TextFlag.Center };
		var hints = new List<(string Button, string Text)>();
		if ( Spade.IsValid() ) hints.Add( (VehicleSpade.Action, Spade.Note) );
		if ( Sight.IsValid() && _zoomed is null && Gunner?.GetOccupant() is { IsValid: true, IsProxy: false, ThirdPerson: false } ) hints.Add( (ZoomAction, "gunsight") );
		for ( var i = 0; i < hints.Count; i++ )
			painter.Text( $"{Input.GetButtonOrigin( hints[i].Button ) ?? hints[i].Button}   {hints[i].Text}",
				new Rect( middle.x - 400 * scale, screen.y * 0.8f + (Guns.Count * 30 + i * 26) * scale, 800 * scale, 26 * scale ) );
	}
}
