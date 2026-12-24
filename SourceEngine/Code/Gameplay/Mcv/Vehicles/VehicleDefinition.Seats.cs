using System;

namespace Source1.Mcv;

/// <summary>Where people are in a vehicle, and what the driver holds and stands on.</summary>
internal sealed partial record VehicleDefinition
{
	/// <summary>Where somebody is in the vehicle.</summary>
	/// <param name="Hips">Where the middle of their hips goes.</param>
	/// <param name="Feet">Where the middle between their ankles goes.</param>
	/// <param name="Yaw">Degrees to the left of ahead that they face.</param>
	/// <param name="IsFloor">Whether they sit on the floor instead of on a seat.</param>
	/// <param name="IsStanding">Whether they stand.</param>
	/// <param name="IsOutside">Whether they are out in the open, on top of the vehicle or in a hatch.</param>
	/// <param name="Periscope">
	/// Where they look out, for somebody behind armor. There is nothing to see inside of the game's armored vehicles.
	/// </param>
	public readonly record struct Seat(
		Vector3 Hips,
		Vector3 Feet,
		float Yaw = 0,
		bool IsFloor = false,
		bool IsStanding = false,
		bool IsOutside = false,
		Vector3? Periscope = null )
	{
		/// <summary>Where they go when they get up from a seat on a boat, if that isn't where they are.</summary>
		public Vector3? Exit { get; init; }

		/// <summary>
		/// How far above a seat the middle of somebody's hips is, and how far above the floor their ankles are, in inches.
		/// </summary>
		const float HipHeight = 4.7f, AnkleHeight = 4.5f;

		/// <summary>
		/// On a seat, by the point that they sit on. Their feet are on the floor, and as far ahead as the distance to their hips allows.
		/// </summary>
		/// <param name="x">How far ahead that point is.</param>
		/// <param name="y">How far to the left that point is.</param>
		/// <param name="height">Height of that point.</param>
		/// <param name="floor">Height of the floor under their feet.</param>
		/// <param name="reach">Distance from their hips to their ankles.</param>
		/// <param name="yaw">Degrees to the left of ahead that they face.</param>
		public static Seat On( float x, float y, float height, float floor, float reach = 29, float yaw = 0 )
		{
			var hips = new Vector3( x, y, height + HipHeight );
			var drop = hips.z - floor - AnkleHeight;
			var ahead = MathF.Sqrt( MathF.Max( reach * reach - drop * drop, 0 ) );
			return new( hips, hips.WithZ( floor + AnkleHeight ) + Rotation.FromYaw( yaw ).Forward * ahead, yaw );
		}

		/// <summary>On the floor, by the point that they sit on.</summary>
		public static Seat OnFloor( float x, float y, float floor, float yaw ) =>
			On( x, y, floor, floor, 22, yaw ) with { IsFloor = true };

		/// <summary>On the edge of a roof, with their legs over the side that is nearer.</summary>
		public static Seat OnRoof( float x, float y, float height ) =>
			On( x, y, height, height - 18.5f, 26, MathF.Sign( y ) * 90 ) with { IsOutside = true };

		/// <summary>Standing in an open hatch, by the point on the floor under them.</summary>
		public static Seat InHatch( float x, float y, float floor ) => new(
			new( x, y, floor + 37 ), new( x, y, floor + AnkleHeight ), IsStanding: true, IsOutside: true );

		/// <summary>Rows of the same seat behind each other, each with its mirror image on the right.</summary>
		/// <param name="count">How many rows there are.</param>
		/// <param name="distance">How far each row is behind the last one, in inches.</param>
		/// <param name="left">The left seat of the first row.</param>
		public static IEnumerable<Seat> Rows( int count, float distance, Seat left ) => Enumerable.Range( 0, count ).SelectMany( row =>
		{
			var back = Vector3.Backward * distance * row;
			var seat = left with { Hips = left.Hips + back, Feet = left.Feet + back };
			var mirrored = seat with
			{
				Hips = seat.Hips.WithY( -seat.Hips.y ),
				Feet = seat.Feet.WithY( -seat.Feet.y ),
				Yaw = -seat.Yaw
			};
			return new[] { seat, mirrored };
		} );
	}

	/// <summary>Adds a seat.</summary>
	/// <param name="root">The vehicle.</param>
	/// <param name="name">Name of the seat's object.</param>
	/// <param name="title">What the button that gets somebody in says.</param>
	/// <param name="place">Where they are.</param>
	/// <param name="vehicle">Box around the vehicle.</param>
	/// <param name="isInside">Whether the seat is in a closed hold.</param>
	/// <param name="on">
	/// The object that the seat goes on, if it goes along with a part that moves. Whoever gets out still does so beside the vehicle.
	/// </param>
	VehicleSeat AddSeat(
		GameObject root, string name, string title, Seat place, BBox vehicle, bool isInside = false, GameObject on = null )
	{
		var holder = on ?? AddPoint( root, name, Transform.Zero );
		var ways = on is null ? holder : AddPoint( root, $"{name}_ways_out", Transform.Zero );
		var seat = holder.AddComponent<VehicleSeat>();
		seat.Hips = place.Hips;
		seat.Feet = place.Feet;
		seat.Facing = place.Yaw;
		var facing = Rotation.FromYaw( place.Yaw );
		seat.SeatPosition = AddPoint( holder, "sit", BodyPlace( place, facing ) );
		var eyes = place.Periscope ?? place.Hips + facing * new Vector3( -2, 0, place.IsStanding ? 27 : 23 );
		seat.EyePosition = AddPoint( holder, "eye", new( eyes, facing ) );
		seat.ExitPoints = AddExits( ways, place, vehicle, isInside );
		seat.IsStanding = place.IsStanding;
		AddOutlook( holder, seat, place, facing );
		if ( place.IsStanding ) seat.SitPose = BaseChair.AnimatorSitPose.Standing;
		else seat.SitPose = place.IsFloor ? BaseChair.AnimatorSitPose.Ground : BaseChair.AnimatorSitPose.Chair;
		seat.SitHeight = place.IsFloor ? 0 : 0.115f;
		if ( isInside ) seat.AllowWeapons = false;
		seat.PitchRange = new( -90, 70 );
		seat.YawRange = new( -120, 120 );
		seat.TooltipTitle = title;
		seat.TooltipIcon = "directions_car";
		return seat;
	}

	/// <summary>
	/// Where the body of a player goes, so that their hips are where the seat has them. They sit as on a chair of one height, so on a lower
	/// one they lean back until their feet are on the floor.
	/// </summary>
	static Transform BodyPlace( Seat place, Rotation facing )
	{
		if ( place.IsStanding ) return new( place.Hips.WithZ( place.Feet.z - 4.5f ), facing );
		var above = place.Hips.z - place.Feet.z + 4.5f;
		var lean = place.IsFloor ? 0 : (MathF.Acos( (above / 28.7f).Clamp( -1, 1 ) ).RadianToDegree() - 35.7f).Clamp( 0, 30 );
		var sitting = facing * Rotation.FromPitch( -lean );
		// How far their hips are from where the body is put.
		var hips = place.IsFloor ? new Vector3( 0, 0, 4.8f ) : new Vector3( -4.15f, 0, 23.3f );
		return new( place.Hips - sitting * hips, sitting );
	}

	/// <summary>
	/// Adds the points where somebody gets out of a seat. They take whichever is the most in front of their eyes. If they look ahead, that
	/// is the one on their own side.
	/// </summary>
	/// <param name="holder">The object that the points go on, which stays with the vehicle.</param>
	/// <param name="place">Where they are in the vehicle.</param>
	/// <param name="vehicle">Box around the vehicle.</param>
	/// <param name="isInside">Whether they are in a closed hold, which they leave at the back.</param>
	GameObject[] AddExits( GameObject holder, Seat place, BBox vehicle, bool isInside )
	{
		// On a boat they just get up. The solid part of a deck is some inches above what can be seen of it, and whoever starts in there
		// falls through.
		if ( IsBoat || place.Exit is not null )
			return [AddPoint( holder, "exit_up", new( place.Exit ?? place.Feet.WithZ( place.Feet.z + 1 ) ) )];
		var behind = vehicle.Mins.x - 32;
		if ( isInside )
			return [.. new[] { 0, 30, -30 }.Select( y => AddPoint( holder, "exit_back", new( new Vector3( behind, y, 10 ) ) ) )];
		var side = SideOf( place );
		var beside = MathF.Max( 64, vehicle.Size.y / 2 + 26 );
		return
		[
			AddPoint( holder, "exit_side", new( new( place.Hips.x + 26.6f, beside * side, 10 ) ) ),
			AddPoint( holder, "exit_back", new( new( behind, 14 * side, 10 ) ) ),
			AddPoint( holder, "exit_across", new( new( place.Hips.x - 3.4f, -beside * side, 10 ) ) )
		];
	}

	/// <summary>-1 for a seat on the right of the vehicle, and 1 for any other.</summary>
	static int SideOf( Seat place ) => place.Hips.y < 0 ? -1 : 1;

	/// <summary>
	/// Adds the point that a soldier in a seat aims at. Between people who face each other, guns point at the floor. Behind a windshield
	/// they point further down, and whoever holds one leans back, or their head would be in the glass.
	/// </summary>
	void AddOutlook( GameObject holder, VehicleSeat seat, Seat place, Rotation facing )
	{
		var eyes = seat.SeatPosition.LocalTransform.PointToWorld( Vector3.Up * 64 );
		if ( place.Yaw == 0 && !IsOpen && !place.IsOutside ) seat.Recline = 24;
		Vector3 target;
		if ( place.IsOutside ) target = eyes + facing.Forward * 400;
		else if ( IsOpen && place.Yaw == 0 ) target = place.Hips + new Vector3( 300, 360 * SideOf( place ), 20 );
		else target = eyes + facing * Rotation.FromPitch( place.Yaw == 0 ? 45 : 20 ).Forward * 100;
		seat.Outlook = AddPoint( holder, "outlook", new( target ) );
	}

	/// <summary>Adds the seat of whoever points a gun.</summary>
	/// <param name="root">The vehicle.</param>
	/// <param name="name">Name of the seat's object.</param>
	/// <param name="place">Where the gunner is.</param>
	/// <param name="vehicle">Box around the vehicle.</param>
	/// <param name="turret">What the gunner points.</param>
	/// <param name="on">The object that the seat goes on, if the gunner turns with the gun.</param>
	VehicleSeat AddGunner( GameObject root, string name, Seat place, BBox vehicle, VehicleTurret turret, GameObject on )
	{
		var seat = AddSeat( root, name, "Ride as gunner", place, vehicle, on: on );
		seat.Aims = turret;
		// The gunner can't hold a gun of their own there, and can look all the way around.
		seat.AllowWeapons = false;
		seat.YawRange = new( -100000, 100000 );
		seat.PitchRange = new( -85, 70 );
		return seat;
	}

	/// <summary>How a hand on a steering wheel that stands upright is turned.</summary>
	static Rotation WheelGrip => Rotation.LookAt( new( 0.985f, -0.174f, 0.171f ), new( -0.174f, -0.985f, 0 ) );

	/// <summary>How a hand is turned that holds something level from above, such as a handlebar, a tiller or an oar.</summary>
	static Rotation GripFromAbove => Rotation.FromRoll( 90 ) * WheelGrip;

	/// <summary>Adds what the driver holds and stands on. The points are where their wrists and ankles are then.</summary>
	/// <param name="vehicle">What drives the vehicle.</param>
	/// <param name="root">The vehicle's object.</param>
	/// <param name="steering">The object of the steering wheel.</param>
	/// <param name="hands">Where the hands are on oars or a tiller, or nothing for a driver at a steering wheel.</param>
	void AddGrips( Part vehicle, GameObject root, GameObject steering, (GameObject Left, GameObject Right) hands )
	{
		if ( hands.Left is not null )
		{
			vehicle.Set( "DriverTilt", 0f ).Set( "ClutchFootThreshold", 0f ).Set( "LeftHand", hands.Left ).Set( "RightHand", hands.Right );
			return;
		}
		var rest = Shape.SteeringRest;
		var tilt = MathF.Atan2( -rest.Forward.z, rest.Forward.x ).RadianToDegree();
		var grip = rest.Rotation.Inverse * Rotation.FromPitch( tilt ) * WheelGrip;
		var reach = Shape.SteeringWheelRadius * 0.9f;
		vehicle.Set( "SteeringWheelAxis", rest.Backward )
			.Set( "DriverTilt", Driver.Periscope is null && !Driver.IsStanding ? 12f : 0f )
			.Set( "ClutchFootThreshold", 0f )
			.Set( "LeftHand", AddPoint( steering, "hand_left", new( new( -2.7f, reach, -1.5f ), grip ) ) )
			.Set( "RightHand", AddPoint( steering, "hand_right", new( new( -2.7f, -reach, -1.5f ), grip ) ) );
		// A driver who stands needs no pedals.
		if ( Driver.IsStanding ) return;

		var sole = Rotation.LookAt( new( 0.866f, 0, 0.5f ), Vector3.Right );
		var pedals = new[]
		{
			("RightFoot", "foot_gas", new Vector3( 0, -7.65f, 0.5f )),
			("BrakeFoot", "foot_brake", new( 0, -2.15f, 1.7f )),
			("LeftFoot", "foot_clutch", new( 0, 3.85f, 1.7f ))
		};
		foreach ( var (property, name, place) in pedals )
			vehicle.Set( property, AddPoint( root, name, new( Driver.Feet + place, sole ) ) );
	}
}
