using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The GAZ-69, a jeep with two benches along the sides under its canvas.</summary>
	/// <remarks>Sources: reprints of handbooks, and road tests. Estimates: brakes, drag, center of mass.</remarks>
	static VehicleDefinition Gaz69 => new()
	{
		Name = "jeep_gaz69",
		Title = "GAZ-69",

		Shape = new()
		{
			Path = $"{DrivableModels}/vc_soviet_military_jeep_a.mdl",
			Pieces =
			[
				.. ModelPieces( "vc_soviet_military_jeep_a", ["_base", "_rubber"], canvasSuffix: "_awning" ),
				new( $"{VehicleModels}/vc_soviet_military_jeep_a_glass_2.mdl", IsSolid: false )
			],

			Mass = 1525,
			Health = 1300,
			Wreck = CharredWreck( "vc_soviet_military_jeep_a_base" ),

			GroundClearance = 12,
			FrontWheel = new( 36.5f, 31.6f, 13.9f ),
			RearWheel = new( -51.7f, 31.6f, 13.9f ),
			WheelRadius = 13.95f,
			WheelWidth = 8.4f,

			SteeringWheel = new( 3.25f, 16.11f, 47.09f ),
			SteeringColumn = new( 0.819f, 0, -0.574f ),
			SteeringWheelRadius = 6.87f
		},

		MassCenter = new( -3, 0, 26 ),
		Horsepower = 55,
		DrivetrainEfficiency = 0.7f,
		// The highest power is at 3600 rpm, but 56 mph takes this much.
		MaxRpm = 3900,
		ShiftRpm = 3400,
		Gears = [3.115f, 1.772f, 1],
		LowRange = 2.42f,
		AxleRatio = 5.125f * 1.15f,
		DriveWheelRadius = 14.2f,

		TopSpeedMph = 56,
		ReverseSpeedMph = 14,
		TurningCircleFeet = 39,
		Braking = 0.6f,
		DragArea = 2,
		WheelMass = 30,

		Driver = Seat.On( -10, 16.1f, 29.5f, 22.5f, 27 ),
		Passengers =
		[
			Seat.On( -10, -16.3f, 29.5f, 22.5f, 27 ),
			Seat.On( -34, 15.5f, 31, 24.2f, 18, -90 ),
			Seat.On( -46, -15.5f, 31, 24.2f, 18, 90 ),
			Seat.On( -59, 15.5f, 31, 24.2f, 18, -90 ),
			Seat.On( -70, -15.5f, 31, 24.2f, 18, 90 )
		],

		Headlight = new( 57, 20, 33 ),
		Exhaust = new( new( -33.2f, -29.8f, 14.5f ), new( -0.62f, -0.78f, 0 ) )
	};

	/// <summary>The GAZ-69A: the GAZ-69 with its other body, which is open and has a seat across the back.</summary>
	static VehicleDefinition Gaz69A => Gaz69 with
	{
		Name = "jeep_gaz69a",
		Title = "GAZ-69A",

		Shape = Gaz69.Shape with
		{
			Path = $"{DrivableModels}/vc_soviet_military_jeep_b.mdl",
			Pieces = ModelPieces( "vc_soviet_military_jeep_b", ["_base", "_rubber"], windowCount: 1 ),
			Mass = 1535,
			Wreck = CharredWreck( "vc_soviet_military_jeep_b_base" )
		},

		IsOpenTopped = true,
		Driver = Seat.On( -10, 16.1f, 33.7f, 22.5f, 27 ),
		Passengers = [Seat.On( -10, -16.3f, 33.7f, 22.5f, 27 ), .. SeatPair( Seat.On( -39, 12.5f, 33.7f, 22.5f, 21 ) )]
	};

	/// <summary>
	/// The GAZ-69A with its canvas top up. Those in front sit lower under it. The real one was made with that top, so this weighs no more
	/// than the open one.
	/// </summary>
	static VehicleDefinition Gaz69ATop => Gaz69A with
	{
		Name = "jeep_gaz69a_top",
		Title = "GAZ-69A with Top",

		Shape = Gaz69A.Shape with
		{
			Path = $"{DrivableModels}/vc_soviet_military_jeep_b_top.mdl",
			Pieces = ModelPieces( "vc_soviet_military_jeep_b", ["_base", "_rubber"], windowCount: 2, canvasSuffix: "_awning" )
		},

		IsOpenTopped = false,
		Driver = Seat.On( -10, 16.1f, 32.5f, 22.5f, 27 ),
		Passengers = [Seat.On( -10, -16.3f, 32.5f, 22.5f, 27 ), .. SeatPair( Seat.On( -39, 12.5f, 33.7f, 22.5f, 21 ) )]
	};
}
