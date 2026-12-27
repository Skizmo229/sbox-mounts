using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>
	/// A cyclo for cargo: a platform with a roof on two wheels, and half a bicycle behind it. Two can sit on the platform, or what is put
	/// there rides along.
	/// </summary>
	/// <remarks>
	/// <para>Its rider steers by pushing the platform round, so the whole bicycle half swings on the platform's axle. For the Sandbox game
	/// it is a car whose steering wheels are at the back, both in the same place.</para>
	/// <para>Estimates: its weight, with its rider, and its speed.</para>
	/// </remarks>
	static VehicleDefinition Cyclo => new()
	{
		Name = "cyclo",
		Title = "Cyclo",

		Shape = new()
		{
			Path = $"{DrivableModels}/bicycle2a.mdl",
			Pieces = [new( $"{VehicleModels}/bicycle2a.mdl" )],
			Offset = new( 0, 0, 21.39f ),

			Mass = 130,
			Health = 300,

			GroundClearance = 8,
			FrontWheel = new( -26.53f, 0.5f, 14.86f ),
			RearWheel = new( 30.21f, 16.58f, 14.86f ),
			WheelRadius = 14.86f,
			WheelWidth = 1.7f,

			Cyclo = new()
			{
				Path = $"{DrivableModels}/bicycle2a_rear.mdl",
				// The bicycle half, and its tube under the platform to the axle.
				Parts =
				[
					Box( new( -41.5f, -9.2f, -0.1f ), new( 1.2f, 9.2f, 39.6f ) ),
					Box( new( -3.9f, -0.7f, 14 ), new( 30.6f, 0.7f, 15.7f ) )
				],
				Pivot = new( 30.21f, 0, 14.86f ),
				WheelCenter = new( -26.53f, 0, 14.86f ),
				WheelRadius = 15.1f,
				WheelHalfWidth = 3.3f,
				CrankCenter = new( -4.07f, 0, 14.8f ),
				Cranks =
				[
					Box( new( -8.9f, 2.3f, 10 ), new( 0.9f, 2.8f, 19.7f ) ),
					Box( new( -5.5f, 3.1f, 13.4f ), new( -2.7f, 4, 16.2f ) ),
					Box( new( -5.5f, -3.4f, 13.4f ), new( -2.7f, -2.5f, 16.2f ) ),
					Box( new( -7.3f, 3.2f, 6.8f ), new( -3.1f, 3.9f, 15.2f ) ),
					Box( new( -5.1f, -3.3f, 14.4f ), new( -0.8f, -2.6f, 22.8f ) ),
					Box( new( -5, -2.8f, 13.8f ), new( -3.2f, 3.6f, 15.7f ) )
				],
				Pedals =
				[
					Box( new( -8.6f, 3.7f, 6.2f ), new( -5, 9.1f, 8.3f ) ),
					Box( new( -3.1f, -8.5f, 21.3f ), new( 0.5f, -3, 23.4f ) )
				],
				CrankRatio = RoadsterGearRatio,
				LeftGrip = new( 7.4f, 9, 42 )
			},

			// The middle of the bar that the rider pushes. There is no steering wheel.
			SteeringWheel = new( 7.9f, 0, 40.4f ),
			SteeringColumn = new( 0, 0, -1 ),
			SteeringWheelRadius = 9
		},

		MassCenter = new( 4, 0, 22 ),
		// What the rider's legs can do. The rpm are those of the cranks.
		Horsepower = 1,
		MaxRpm = 90,
		ShiftRpm = 90,
		AxleRatio = RoadsterGearRatio,
		HasFrontDrive = false,
		DriveWheelRadius = 14,

		TopSpeedMph = 12,
		ReverseSpeedMph = 2,
		TurningCircleFeet = 22,
		Braking = 0.3f,
		DragArea = 1.3f,
		WheelMass = 2,
		// It has no springs, only its tires.
		SpringStiffnessScale = 6,

		IsOpenTopped = true,
		Driver = new( new( -10, 0, 44 ), new( -4, 0, 17 ) ),
		Passengers = [Seat.OnFloor( 24, 7.3f, 16.4f, 0 ), Seat.OnFloor( 24, -7.3f, 16.4f, 0 )],

		Headlight = new( 52, 0, 34 ),
		HasNoLights = true
	};
}
