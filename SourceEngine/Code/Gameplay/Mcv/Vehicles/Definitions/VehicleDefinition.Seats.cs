using System;

namespace Source1.Mcv;

/// <summary>Where people are in a vehicle.</summary>
internal sealed partial record VehicleDefinition
{
	/// <summary>Where somebody sits or stands.</summary>
	/// <param name="Hips">Where the middle of their hips goes.</param>
	/// <param name="Feet">The point between their ankles.</param>
	/// <param name="Yaw">Degrees to the left of ahead that they face.</param>
	/// <param name="IsOutside">Whether they are out in the open, on top of the vehicle or in a hatch.</param>
	/// <param name="Periscope">Where they look out, for somebody behind armor. The game's armored vehicles have no inside to see.</param>
	public readonly record struct Seat(
		Vector3 Hips,
		Vector3 Feet,
		float Yaw = 0,
		bool IsOnFloor = false,
		bool IsStanding = false,
		bool IsOutside = false,
		Vector3? Periscope = null )
	{
		/// <summary>Height of the middle of the hips above a seat.</summary>
		const float HipHeight = 4.7f;
		/// <summary>Height of the ankles above the floor.</summary>
		internal const float AnkleHeight = 4.5f;

		/// <summary>Where they stand after they get up, on a boat or if that isn't beside the vehicle.</summary>
		public Vector3? Exit { get; init; }

		/// <summary>On a seat, by the point that they sit on. Their feet are on the floor, as far ahead as their legs allow.</summary>
		/// <param name="seatHeight">Height of the seat's surface.</param>
		/// <param name="floorHeight">Height of the floor under their feet.</param>
		/// <param name="legLength">Distance from the hips to the ankles.</param>
		public static Seat On( float x, float y, float seatHeight, float floorHeight, float legLength = 29, float yaw = 0 )
		{
			var hips = new Vector3( x, y, seatHeight + HipHeight );
			var drop = hips.z - floorHeight - AnkleHeight;
			var ahead = MathF.Sqrt( MathF.Max( legLength * legLength - drop * drop, 0 ) );
			return new( hips, hips.WithZ( floorHeight + AnkleHeight ) + Rotation.FromYaw( yaw ).Forward * ahead, yaw );
		}

		/// <summary>On the floor.</summary>
		public static Seat OnFloor( float x, float y, float floorHeight, float yaw ) =>
			On( x, y, floorHeight, floorHeight, 22, yaw ) with { IsOnFloor = true };

		/// <summary>On the edge of a roof, with the legs over the side that is nearer.</summary>
		public static Seat OnRoof( float x, float y, float roofHeight ) =>
			On( x, y, roofHeight, roofHeight - 18.5f, 26, MathF.Sign( y ) * 90 ) with { IsOutside = true };

		/// <summary>Standing in an open hatch.</summary>
		/// <param name="floorHeight">Height of the floor under their feet.</param>
		public static Seat InHatch( float x, float y, float floorHeight ) => new(
			new( x, y, floorHeight + 37 ), new( x, y, floorHeight + AnkleHeight ), IsStanding: true, IsOutside: true );

		/// <summary>Rows of the same seat behind each other, each with its mirror image on the right.</summary>
		/// <param name="left">The left seat of the first row.</param>
		public static IEnumerable<Seat> Rows( int count, float spacing, Seat left ) => Enumerable.Range( 0, count ).SelectMany( row =>
		{
			var back = Vector3.Backward * spacing * row;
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
}
