using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>A tanker truck with the cab of the British AEC Mercury. Its tank is empty.</summary>
	/// <remarks>
	/// <para>Sources: reprints of handbooks, and road tests.</para>
	/// <para>Estimates: the weight with a tank, turning circle, brakes, drag, center of mass.</para>
	/// </remarks>
	static VehicleDefinition Tanker => new()
	{
		Name = "truck_tanker",
		Title = "Tanker Truck",

		Shape = new()
		{
			Path = $"{DrivableModels}/civil_truck_tanker.mdl",
			Pieces = [.. ModelPieces( "civil_truck_base", [""], windowCount: 6 ), new( $"{VehicleModels}/civil_truck_back_b.mdl" )],
			Yaw = 90,
			Offset = new( 0, 0, 1.3f ),
			// Only the cab takes a color. The game leaves what is behind it as it is.
			Paint = new( "civil_truck_cabine" ),

			Mass = 6600,
			Health = 1800,
			Wreck = [.. GibWreck( "civil_truck_base_gib_", 3 ), .. CharredWreck( "civil_truck_back_b" )],

			GroundClearance = 15,
			FrontWheel = new( 21.7f, 40.2f, 20.2f ),
			RearWheel = new( -108.5f, 38.5f, 20.2f ),
			WheelRadius = 20.2f,
			WheelWidth = 10.2f,
			RearWheelWidth = 17.4f,

			SteeringWheel = new( 55.6f, 27.64f, 75.71f ),
			SteeringColumn = new( 0.432f, 0, -0.902f ),
			SteeringWheelRadius = 9
		},

		MassCenter = new( -43, 0, 38 ),
		Horsepower = 150,
		DrivetrainEfficiency = 0.9f,
		MaxRpm = 2400,
		ShiftRpm = 2200,
		Cylinders = 6,
		IsDiesel = true,
		Gears = [6.63f, 4.44f, 2.54f, 1.53f, 1, 0.75f],
		AxleRatio = 5.87f,
		HasFrontDrive = false,
		DriveWheelRadius = 19.9f,

		TopSpeedMph = 57,
		ReverseSpeedMph = 7,
		TurningCircleFeet = 52,
		Braking = 0.6f,
		DragArea = 4.5f,
		WheelMass = 95,

		Driver = Seat.On( 39, 27.5f, 61.3f, 45.4f ),
		Passengers = [Seat.On( 39, -27.3f, 61.3f, 45.4f )],

		Headlight = new( 76, 33, 34.3f )
	};

	/// <summary>The tanker's truck with an empty box on it instead of the tank.</summary>
	/// <remarks>Estimates: the weight of the box, and its drag, because it is taller than the cab.</remarks>
	static VehicleDefinition BoxTruck => Tanker with
	{
		Name = "truck_box",
		Title = "Box Truck",

		Shape = Tanker.Shape with
		{
			Path = $"{DrivableModels}/civil_truck_box.mdl",
			Pieces = [.. ModelPieces( "civil_truck_base", [""], windowCount: 6 ), new( $"{VehicleModels}/civil_truck_back_a.mdl" )],
			Mass = 6100,
			Wreck = [.. GibWreck( "civil_truck_base_gib_", 3 ), .. CharredWreck( "civil_truck_back_a" )]
		},

		MassCenter = new( -40, 0, 42 ),
		DragArea = 5.5f
	};

	/// <summary>The tanker's cab with nothing on its frame but the fifth wheel for a semi-trailer.</summary>
	static VehicleDefinition Tractor => Tanker with
	{
		Name = "truck_tractor",
		Title = "Tractor Truck",

		Shape = Tanker.Shape with
		{
			Path = $"{DrivableModels}/civil_truck_tractor.mdl",
			Pieces = ModelPieces( "civil_truck_base", [""], windowCount: 6 ),
			Mass = 5000,
			Wreck = GibWreck( "civil_truck_base_gib_", 3 )
		},

		MassCenter = new( -25, 0, 34 ),
		FifthWheel = new( -98, 0, 48 )
	};

	/// <summary>A forklift that runs on gas, for one. The driver raises and lowers the forks, and what stands on them goes along.</summary>
	/// <remarks>
	/// <para>Estimates: all of its figures, from what a forklift of its size had (about 4 t with the counterweight, some 50 hp, 11 mph,
	/// forks that go up 82 in). The game doesn't say whose make it is, and it isn't quite like any.</para>
	/// <para>Model: the small wheels at the back steer, and those at the front pull.</para>
	/// </remarks>
	static VehicleDefinition Forklift => new()
	{
		Name = "forklift",
		Title = "Forklift",
		PictureZoom = 1.4f,

		Shape = new()
		{
			Path = $"{DrivableModels}/forklift.mdl",
			Pieces = ModelPieces( "forklift", ["_base"] ),
			Offset = new( 0, 0, 0.07f ),

			Mass = 4000,
			Health = 1500,
			Wreck = GibWreck( "forklift_gib", 10 ),

			GroundClearance = 6,
			FrontWheel = new( -39.45f, 18.55f, 9.64f ),
			RearWheel = new( 27.72f, 21.7f, 13.5f ),
			WheelRadius = 13.42f,
			FrontWheelRadius = 9.64f,
			WheelWidth = 8.6f,
			RearWheelWidth = 14,

			Lift = new()
			{
				Path = $"{DrivableModels}/forklift_mast.mdl",
				Forks = [Box( new( 46.6f, -25, 5.4f ), new( 101.1f, 25, 54.1f ) )],
				// The inner rails, what joins them at the top, and the rod that pushes them up, with the chain's wheels on it.
				Mast =
				[
					Box( new( 38.7f, 8.4f, 19.8f ), new( 46.4f, 12.5f, 95.4f ) ),
					Box( new( 38.7f, -12.5f, 19.8f ), new( 46.4f, -8.4f, 95.4f ) ),
					Box( new( 39.6f, -8.8f, 91.6f ), new( 45.6f, 8.8f, 94.4f ) ),
					Box( new( 41, -6.8f, 66.5f ), new( 45.7f, 6.8f, 81.1f ) )
				],
				MaxHeight = 82,
				Solids =
				[
					Box( new( 50, 16.8f, 5.6f ), new( 100.9f, 22.2f, 8 ) ),
					Box( new( 50, -22.2f, 5.6f ), new( 100.9f, -16.8f, 8 ) ),
					Box( new( 46.8f, -24.6f, 8 ), new( 51, 24.6f, 53.8f ) )
				]
			},

			SteeringWheel = new( 18.2f, 0, 56.4f ),
			SteeringColumn = new( 0.42f, 0, -0.91f ),
			SteeringWheelRadius = 6.6f
		},

		// The engine and the counterweight are at the back.
		MassCenter = new( -12, 0, 24 ),
		Horsepower = 50,
		DrivetrainEfficiency = 0.8f,
		MaxRpm = 2600,
		ShiftRpm = 2500,
		Gears = [2.2f, 1],
		AxleRatio = 18.7f,
		HasFrontDrive = false,
		DriveWheelRadius = 13.42f,

		TopSpeedMph = 11,
		ReverseSpeedMph = 11,
		TurningCircleFeet = 15,
		Braking = 0.4f,
		DragArea = 3,
		WheelMass = 40,

		IsOpenTopped = true,
		Driver = Seat.On( -8, 0, 48.5f, 31, 27 ),

		Headlight = new( 20, 20, 91 ),
		Exhaust = new( new( -57, 8, 20 ), Vector3.Backward )
	};
}
