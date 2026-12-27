using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The UAZ-469, in the version with portal axles, which make it stand so high.</summary>
	/// <remarks>Sources: reprints of handbooks, and road tests. Estimates: brakes, drag, center of mass.</remarks>
	static VehicleDefinition Uaz469 => new()
	{
		Name = "jeep_uaz469",
		Title = "UAZ-469",

		Shape = new()
		{
			Path = $"{DrivableModels}/military_uaz469.mdl",
			// Only the rear window isn't put in its place by its own pose, so it is turned here.
			Pieces =
			[
				.. ModelPieces( "military_uaz469", ["_base", "_rubber", "_roof"], windowCount: 8 )
					.Select( piece => piece.Path.EndsWith( "_glass_2.mdl" ) ? piece with { Yaw = 90 } : piece )
			],

			Mass = 1650,
			Health = 1300,
			Wreck = CharredWreck( "military_uaz469_base" ),

			GroundClearance = 12,
			FrontWheel = new( 52.5f, 30.2f, 15.2f ),
			RearWheel = new( -40, 30.2f, 15.2f ),
			WheelRadius = 15.2f,
			WheelWidth = 9.2f,

			SteeringWheel = new( 12.7f, 13.66f, 53.59f ),
			SteeringColumn = new( 0.817f, 0, -0.576f ),
			SteeringWheelRadius = 6.94f
		},

		MassCenter = new( 10, 0, 28 ),
		Horsepower = 75,
		DrivetrainEfficiency = 0.7f,
		MaxRpm = 4000,
		ShiftRpm = 3600,
		Gears = [4.12f, 2.64f, 1.58f, 1],
		LowRange = 1.94f,
		AxleRatio = 5.38f,
		DriveWheelRadius = 14.4f,

		TopSpeedMph = 62,
		ReverseSpeedMph = 12,
		TurningCircleFeet = 43,
		Braking = 0.6f,
		DragArea = 2,
		WheelMass = 35,

		// Players sit as high as real people do who have a smaller head and no helmet. So under a low roof they have to sink into the
		// seats, here and in the other vehicles that have one.
		Driver = Seat.On( 4.5f, 13.7f, 36.5f, 23.7f ),
		Passengers = [Seat.On( 4.5f, -14.5f, 36.5f, 23.7f ), .. SeatPair( Seat.On( -28.5f, 14, 36.5f, 23.7f, 24 ) )],

		Headlight = new( 76, 21, 39.5f ),
		Exhaust = new( new( -66.3f, -16.9f, 18.1f ), Vector3.Backward )
	};
}
