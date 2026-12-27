using System;

namespace Source1.Mcv;

/// <summary>Adds the seats, and what the driver holds and stands on.</summary>
internal sealed partial class VehicleBuilder
{
	/// <summary>How a hand is turned on an upright steering wheel.</summary>
	static Rotation SteeringWheelGrip => Rotation.LookAt( new( 0.985f, -0.174f, 0.171f ), new( -0.174f, -0.985f, 0 ) );
	/// <summary>How a hand is turned that holds something level from above, such as a handlebar, a tiller or an oar.</summary>
	static Rotation OverhandGrip => Rotation.FromRoll( 90 ) * SteeringWheelGrip;

	/// <summary>Adds the seats and guns, and says where the vehicle can tow something.</summary>
	/// <param name="swinging">
	/// The part that the driver's seat swings around with, such as a motor whose tiller they walk around. Null for none.
	/// </param>
	void AddSeats( GameObject swinging )
	{
		var driverHolder = swinging is null ? null
			: AddPoint( swinging, "driver_seat", new( -(_shape.Cyclo?.Pivot ?? _shape.LongTailMotor.Pivot) ) );
		_crew.Driver = AddSeat( "driver_seat", "Drive", _definition.Driver, parent: driverHolder );
		_crew.Passengers =
		[
			.. _definition.Turret is null ? [] : AddTurret(),
			.. _definition.Mounts.Select( ( _, i ) => AddMount( i ) ),
			.. _definition.Passengers.Select( ( seat, i ) => AddSeat( $"passenger_seat_{i + 1}", "Ride", seat ) )
		];
		VehicleGunSettings.AddTo( _root );
		_crew.Inside =
		[
			.. _definition.HoldSeats.Select( ( seat, i ) => AddSeat( $"inside_seat_{i + 1}", "Ride inside", seat, isInside: true ) )
		];
		_crew.Hatch = _definition.HoldHatch;
		// Anything with four wheels or tracks can tow. Its frame ends where the vehicle does.
		_crew.CanTow = !_definition.IsBoat && _definition.Bike is null && _shape.Cyclo is null;
		_crew.FifthWheel = _definition.FifthWheel;
		_crew.Hitch = new( _bounds.Mins.x - 1, 0, 0 );
	}

	/// <summary>Adds a seat.</summary>
	/// <param name="title">Text of the button that gets somebody in.</param>
	/// <param name="isInside">Whether the seat is in a closed hold.</param>
	/// <param name="parent">The object that the seat goes on, if it moves with a part. The exits stay with the vehicle.</param>
	VehicleSeat AddSeat( string name, string title, VehicleDefinition.Seat place, bool isInside = false, GameObject parent = null )
	{
		var holder = parent ?? AddPoint( _root, name, Transform.Zero );
		var exitParent = parent is null ? holder : AddPoint( _root, $"{name}_ways_out", Transform.Zero );
		var seat = holder.AddComponent<VehicleSeat>();
		seat.Hips = place.Hips;
		seat.Feet = place.Feet;
		seat.Facing = place.Yaw;
		var facing = Rotation.FromYaw( place.Yaw );
		seat.SeatPosition = AddPoint( holder, "sit", GetBodyTransform( place, facing ) );
		var eyes = place.Periscope ?? place.Hips + facing * new Vector3( -2, 0, place.IsStanding ? 27 : 23 );
		seat.EyePosition = AddPoint( holder, "eye", new( eyes, facing ) );
		seat.ExitPoints = AddExits( exitParent, place, isInside );
		seat.IsStanding = place.IsStanding;
		AddLookTarget( holder, seat, place, facing );
		if ( place.IsStanding ) seat.SitPose = BaseChair.AnimatorSitPose.Standing;
		else seat.SitPose = place.IsOnFloor ? BaseChair.AnimatorSitPose.Ground : BaseChair.AnimatorSitPose.Chair;
		seat.SitHeight = place.IsOnFloor ? 0 : 0.115f;
		if ( isInside ) seat.AllowWeapons = false;
		seat.PitchRange = new( -90, 70 );
		seat.YawRange = new( -120, 120 );
		seat.TooltipTitle = title;
		seat.TooltipIcon = "directions_car";
		return seat;
	}

	/// <summary>Adds the seat of whoever aims a gun.</summary>
	/// <param name="parent">The object that the seat goes on, if the gunner turns with the gun.</param>
	VehicleSeat AddGunnerSeat( string name, VehicleDefinition.Seat place, VehicleTurret turret, GameObject parent )
	{
		var seat = AddSeat( name, "Ride as gunner", place, parent: parent );
		seat.Turret = turret;
		// The gunner can't hold a gun of their own there, and can look all the way around.
		seat.AllowWeapons = false;
		seat.YawRange = new( -100000, 100000 );
		seat.PitchRange = new( -85, 70 );
		return seat;
	}

	/// <summary>
	/// Where a player's body goes for their hips to be where the seat has them. The sitting pose is for a chair of one height, so on a
	/// lower one they lean back until their feet are on the floor.
	/// </summary>
	static Transform GetBodyTransform( VehicleDefinition.Seat place, Rotation facing )
	{
		const float ankle = VehicleDefinition.Seat.AnkleHeight;
		if ( place.IsStanding ) return new( place.Hips.WithZ( place.Feet.z - ankle ), facing );
		var hipHeight = place.Hips.z - place.Feet.z + ankle;
		var lean = place.IsOnFloor ? 0 : (MathF.Acos( (hipHeight / 28.7f).Clamp( -1, 1 ) ).RadianToDegree() - 35.7f).Clamp( 0, 30 );
		var sitting = facing * Rotation.FromPitch( -lean );
		// The hips relative to the body's origin, in the poses for the ground and for a chair.
		var hips = place.IsOnFloor ? new Vector3( 0, 0, 4.8f ) : new Vector3( -4.15f, 0, 23.3f );
		return new( place.Hips - sitting * hips, sitting );
	}

	/// <summary>
	/// Adds the points where somebody gets out. The chair takes the one that is the most in front of their eyes: the one on their own side
	/// if they look ahead.
	/// </summary>
	/// <param name="holder">An object that stays with the vehicle.</param>
	/// <param name="isInside">Whether they are in a closed hold, which they leave at the back.</param>
	GameObject[] AddExits( GameObject holder, VehicleDefinition.Seat place, bool isInside )
	{
		// On a boat they just get up. The solid part of a deck is some inches above the visible one, and whoever starts inside of it falls
		// through.
		if ( _definition.IsBoat || place.Exit is not null )
			return [AddPoint( holder, "exit_up", new( place.Exit ?? place.Feet.WithZ( place.Feet.z + 1 ) ) )];
		var behind = _bounds.Mins.x - 32;
		if ( isInside )
			return [.. new[] { 0, 30, -30 }.Select( y => AddPoint( holder, "exit_back", new( new Vector3( behind, y, 10 ) ) ) )];
		var side = GetSide( place );
		var beside = MathF.Max( 64, _bounds.Size.y / 2 + 26 );
		return
		[
			AddPoint( holder, "exit_side", new( new( place.Hips.x + 26.6f, beside * side, 10 ) ) ),
			AddPoint( holder, "exit_back", new( new( behind, 14 * side, 10 ) ) ),
			AddPoint( holder, "exit_across", new( new( place.Hips.x - 3.4f, -beside * side, 10 ) ) )
		];
	}

	/// <summary>-1 for a seat on the right of the vehicle, 1 for any other.</summary>
	static int GetSide( VehicleDefinition.Seat place ) => place.Hips.y < 0 ? -1 : 1;

	/// <summary>
	/// Adds the point that a soldier in a seat aims at. Between people who face each other, guns point at the floor. Behind a windshield
	/// they point farther down, and whoever holds one leans back, or their head would be in the glass.
	/// </summary>
	void AddLookTarget( GameObject holder, VehicleSeat seat, VehicleDefinition.Seat place, Rotation facing )
	{
		var eyes = seat.SeatPosition.LocalTransform.PointToWorld( Vector3.Up * 64 );
		if ( place.Yaw == 0 && !_definition.IsOpenTopped && !place.IsOutside ) seat.Recline = 24;
		Vector3 target;
		if ( place.IsOutside ) target = eyes + facing.Forward * 400;
		else if ( _definition.IsOpenTopped && place.Yaw == 0 ) target = place.Hips + new Vector3( 300, 360 * GetSide( place ), 20 );
		else target = eyes + facing * Rotation.FromPitch( place.Yaw == 0 ? 45 : 20 ).Forward * 100;
		seat.LookTarget = AddPoint( holder, "outlook", new( target ) );
	}

	/// <summary>Adds the points for the driver's wrists and ankles.</summary>
	/// <param name="hands">Where the hands are on oars or a tiller, or nothing for a driver at a steering wheel.</param>
	void AddDriverGrips( (GameObject Left, GameObject Right) hands )
	{
		var driver = _definition.Driver;
		if ( hands.Left is not null )
		{
			_vehicle.Set( "DriverTilt", 0f )
				.Set( "ClutchFootThreshold", 0f )
				.Set( "LeftHand", hands.Left )
				.Set( "RightHand", hands.Right );
			return;
		}
		var rest = _shape.SteeringWheelTransform;
		var tilt = MathF.Atan2( -rest.Forward.z, rest.Forward.x ).RadianToDegree();
		var grip = rest.Rotation.Inverse * Rotation.FromPitch( tilt ) * SteeringWheelGrip;
		var reach = _shape.SteeringWheelRadius * 0.9f;
		_vehicle.Set( "SteeringWheelAxis", rest.Backward )
			.Set( "DriverTilt", driver.Periscope is null && !driver.IsStanding ? 12f : 0f )
			.Set( "ClutchFootThreshold", 0f )
			.Set( "LeftHand", AddPoint( _steeringBone, "hand_left", new( new( -2.7f, reach, -1.5f ), grip ) ) )
			.Set( "RightHand", AddPoint( _steeringBone, "hand_right", new( new( -2.7f, -reach, -1.5f ), grip ) ) );
		// A driver who stands needs no pedals.
		if ( driver.IsStanding ) return;

		var sole = Rotation.LookAt( new( 0.866f, 0, 0.5f ), Vector3.Right );
		var pedals = new[]
		{
			("RightFoot", "foot_gas", new Vector3( 0, -7.65f, 0.5f )),
			("BrakeFoot", "foot_brake", new( 0, -2.15f, 1.7f )),
			("LeftFoot", "foot_clutch", new( 0, 3.85f, 1.7f ))
		};
		foreach ( var (property, name, place) in pedals )
			_vehicle.Set( property, AddPoint( _root, name, new( driver.Feet + place, sole ) ) );
	}
}
