using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The Datsun 510. This is the simplest entry, so it is a good one to copy for a new vehicle.</summary>
	/// <remarks>Sources: reprints of handbooks, and road tests. Estimates: brakes, drag, center of mass.</remarks>
	static VehicleDefinition Datsun510 => new()
	{
		Name = "car_datsun_510",
		Title = "Datsun 510",

		Shape = new()
		{
			Path = $"{DrivableModels}/car_type_9.mdl",
			Pieces = ModelPieces( "car_type_9", ["", "_wheel"], windowCount: 6, windowSuffix: "_glass" ),
			Yaw = 90,
			Offset = new( 0, 0, 0.4f ),
			Paint = new( "datsan_color_01" ),

			Mass = 978,
			Health = 1800,
			Wreck = GibWreck( "car_type_9_gib", 3 ),

			GroundClearance = 8,
			FrontWheel = new( 68.2f, 34, 14.1f ),
			RearWheel = new( -53.1f, 34, 14.1f ),
			WheelRadius = 14.1f,
			WheelWidth = 8.2f,

			SteeringWheel = new( 21.01f, 16.85f, 43.12f ),
			SteeringColumn = new( 0.885f, 0, -0.465f ),
			SteeringWheelRadius = 9.58f
		},

		MassCenter = new( 13, 0, 20 ),
		Horsepower = 96,
		DrivetrainEfficiency = 0.75f,
		MaxRpm = 5600,
		ShiftRpm = 5300,
		Gears = [3.66f, 2.18f, 1.419f, 1],
		AxleRatio = 3.7f,
		HasFrontDrive = false,
		DriveWheelRadius = 11.4f,

		TopSpeedMph = 96,
		ReverseSpeedMph = 28,
		TurningCircleFeet = 31,
		Braking = 0.8f,
		DragArea = 0.85f,
		WheelMass = 15,

		Driver = Seat.On( 4, 17.2f, 22.3f, 11.7f ),
		Passengers = [Seat.On( 4, -17.5f, 22.3f, 11.7f ), .. SeatPair( Seat.On( -27, 16, 25.5f, 11.4f, 24 ) )],

		Headlight = new( 99, 30, 30.9f ),
		Exhaust = new( new( -94, 28.1f, 16.1f ), Vector3.Backward )
	};

	/// <summary>The Renault 4CV, the game's taxi, with its engine in the back.</summary>
	/// <remarks>Sources: reprints of handbooks, and road tests. Estimates: brakes, drag, center of mass.</remarks>
	static VehicleDefinition Renault4Cv => new()
	{
		Name = "car_renault_4cv",
		Title = "Renault 4CV Taxi",

		Shape = new()
		{
			Path = $"{DrivableModels}/car_type_6.mdl",
			Pieces = ModelPieces( "car_type_6", ["", "_rubber"], windowCount: 6, windowSuffix: "_glass" ),
			Yaw = 90,
			Offset = new( 0, 0, 0.5f ),
			// The taxi's blue is in its texture. The game has the texture in white too, which takes on any color.
			Paint = new( "4cv_color_01" ) { RepaintMaterial = "4cv_color_02", OriginalColor = new Color32( 30, 75, 105 ) },

			Mass = 560,
			Health = 1800,
			Wreck = GibWreck( "car_type_6_gib", 5 ),

			GroundClearance = 8,
			FrontWheel = new( 60.3f, 30, 14 ),
			RearWheel = new( -43.3f, 30, 14 ),
			WheelRadius = 14,
			WheelWidth = 7.1f,

			SteeringWheel = new( 30.54f, 12.06f, 45.67f ),
			SteeringColumn = new( 0.766f, 0, -0.643f ),
			SteeringWheelRadius = 7.56f
		},

		MassCenter = new( -8, 0, 20 ),
		Horsepower = 21,
		DrivetrainEfficiency = 0.85f,
		MaxRpm = 4100,
		ShiftRpm = 3900,
		Gears = [3.7f, 1.85f, 1.07f],
		AxleRatio = 4.71f,
		HasFrontDrive = false,
		DriveWheelRadius = 12,

		TopSpeedMph = 58,
		ReverseSpeedMph = 17,
		TurningCircleFeet = 29,
		Braking = 0.6f,
		DragArea = 1,
		WheelMass = 12,

		Driver = Seat.On( 16, 12.5f, 24.8f, 13, 27 ),
		Passengers = [Seat.On( 16, -13, 24.8f, 13, 27 ), .. SeatPair( Seat.On( -17.5f, 12.5f, 25.4f, 13, 23 ) )],

		Headlight = new( 85, 26.5f, 34 ),
		// The model has no exhaust pipe. This is under the rear bumper, by the engine.
		Exhaust = new( new( -80, 17, 12 ), Vector3.Backward )
	};

	/// <summary>The first Ford Transit, a van, with the 1.7 liter V4.</summary>
	/// <remarks>
	/// <para>Sources: reprints of handbooks, and road tests. The gear ratios are those of Ford's Corsair, a car with that engine, because
	/// none were found for the van. The top speed is between those of a road test and a catalog.</para>
	/// <para>Estimates: brakes, drag, center of mass.</para>
	/// </remarks>
	static VehicleDefinition Transit => new()
	{
		Name = "van_ford_transit",
		Title = "Ford Transit",

		Shape = new()
		{
			Path = $"{DrivableModels}/car_type_7.mdl",
			Pieces = ModelPieces( "car_type_7", ["", "_rubber"], windowCount: 3, windowSuffix: "_glass" ),
			Yaw = 90,
			Offset = new( 0, 0, 41.3f ),
			Paint = new( "1965_color_01" ),

			Mass = 1185,
			Health = 1800,
			Wreck = GibWreck( "car_type_7_gib", 3 ),

			GroundClearance = 10,
			FrontWheel = new( 60.2f, 38.3f, 15.4f ),
			RearWheel = new( -60, 38.3f, 15.4f ),
			WheelRadius = 15.4f,
			WheelWidth = 7.8f,

			SteeringWheel = new( 37.01f, 23, 58.39f ),
			SteeringColumn = new( 0.775f, 0, -0.632f ),
			SteeringWheelRadius = 7.8f
		},

		MassCenter = new( 6, 0, 28 ),
		Horsepower = 73,
		DrivetrainEfficiency = 0.85f,
		MaxRpm = 4750,
		ShiftRpm = 4400,
		Gears = [3.543f, 2.396f, 1.412f, 1],
		AxleRatio = 4.444f,
		HasFrontDrive = false,
		DriveWheelRadius = 12.6f,

		TopSpeedMph = 72,
		ReverseSpeedMph = 20,
		TurningCircleFeet = 34,
		Braking = 0.7f,
		DragArea = 1.5f,
		WheelMass = 18,

		Driver = Seat.On( 20, 22.8f, 36.1f, 21.8f ),
		Passengers = [Seat.On( 20, -22.5f, 36.1f, 21.8f )],

		Headlight = new( 93, 38, 46.5f ),
		// The model has no exhaust pipe.
		Exhaust = new( new( -98, 25, 13 ), Vector3.Backward )
	};

	/// <summary>The Lambretta Lambro 550, the xe lam of Saigon: a minibus on three wheels, which the game calls Bro 660.</summary>
	/// <remarks>
	/// <para>Sources: lambretta.com and thelambro.com (390 kg, 198 cc, four gears and one back, 62 km/h).</para>
	/// <para>Estimates: power, gear ratios, turning circle.</para>
	/// <para>Model: the handlebars turn the one wheel at the front. For the Sandbox game that is two wheels in the same place, of which one
	/// is seen. Only the rear wheels keep it upright, so it falls over sooner than a car.</para>
	/// </remarks>
	static VehicleDefinition Lambro => new()
	{
		Name = "minibus_lambro",
		Title = "Lambro Minibus",

		Shape = new()
		{
			Path = $"{DrivableModels}/car_type_8.mdl",
			Pieces = ModelPieces( "car_type_8", [""], windowCount: 1, windowSuffix: "_glass" ),
			Yaw = 90,
			Offset = new( 0, 0, 0.31f ),
			Paint = new( "bro660_color_01" ),

			Mass = 390,
			Health = 1000,
			Wreck = GibWreck( "car_type_8_gib", 3 ),

			GroundClearance = 9,
			FrontWheel = new( 39.64f, 0.5f, 10.63f ),
			RearWheel = new( -48.21f, 21.2f, 10.63f ),
			WheelRadius = 10.63f,
			WheelWidth = 6.1f,

			SteeringWheel = new( 25.6f, 0, 46.6f ),
			SteeringColumn = new( 0.4f, 0, -0.92f ),
			SteeringWheelRadius = 13
		},

		// The engine is under the driver.
		MassCenter = new( -8, 0, 15 ),
		Horsepower = 9,
		DrivetrainEfficiency = 0.85f,
		MaxRpm = 4600,
		ShiftRpm = 4300,
		Cylinders = 1,
		IsTwoStroke = true,
		Gears = [4.6f, 2.4f, 1.45f, 1],
		AxleRatio = 7.1f,
		HasFrontDrive = false,
		DriveWheelRadius = 10,

		TopSpeedMph = 39,
		ReverseSpeedMph = 8,
		TurningCircleFeet = 25,
		Braking = 0.45f,
		DragArea = 0.9f,
		WheelMass = 8,

		// In the middle of the bench, as in the real ones.
		Driver = Seat.On( 1, 0, 33.9f, 13 ),
		// Along both sides of the back, facing each other.
		Passengers = [.. Seat.Rows( 4, 17.5f, Seat.On( -21.5f, 16.5f, 38.2f, 23.4f, 24, -90 ) )],

		Headlight = new( 38, 17.7f, 28.5f ),
		Exhaust = new( new( -16, 0.2f, 14 ), new( -1, 0, -0.1f ) )
	};

	/// <summary>A city bus, which isn't a real one.</summary>
	/// <remarks>
	/// <para>Sources: reprints of handbooks, and road tests, of the Leyland Worldmaster, which has its size. The axle is the middle one of
	/// those that Leyland had for such a bus.</para>
	/// <para>Estimates: turning circle, brakes, drag, center of mass.</para>
	/// </remarks>
	static VehicleDefinition Bus => new()
	{
		Name = "bus",
		Title = "City Bus",

		Shape = new()
		{
			Path = $"{DrivableModels}/urban_bus.mdl",
			Pieces = ModelPieces( "urban_bus", ["_base", "_rubber"], windowCount: 5 ),
			Yaw = 90,
			Offset = new( 0, 0, 24.7f ),
			// The texture doesn't mark what is paint, so the panels are listed. The second one is the lid on the roof. The game's cream
			// texture is the lightest, and keeps a darker stripe in any color.
			Paint = new( "bus_base_01" )
			{
				RepaintMaterial = "bus_base_03",
				OriginalColor = new Color32( 74, 130, 104 ),
				TextureColor = new Color32( 219, 196, 129 ),
				Panels = [(new( 0, 0.405f, 1, 1 ), 60), (new( 0.805f, 0.83f, 0.9f, 0.89f ), 20)],
				// The bars of the grille. The board that says where the bus goes is on the panel over the windshield, and takes its color.
				UnpaintedAreas = [new( 0.158f, 0.772f, 0.24f, 0.808f )]
			},

			Mass = 8740,
			Health = 1800,
			Wreck = CharredWreck( "urban_bus_base" ),

			GroundClearance = 13,
			FrontWheel = new( 155.6f, 43.7f, 21.8f ),
			RearWheel = new( -97.5f, 37.5f, 21.8f ),
			WheelRadius = 21.8f,
			WheelWidth = 13.3f,
			RearWheelWidth = 26,

			SteeringWheel = new( 185.05f, 35.07f, 75.58f ),
			SteeringColumn = new( 0.359f, 0, -0.933f ),
			SteeringWheelRadius = 8.72f
		},

		MassCenter = new( 0, 0, 36 ),
		Horsepower = 150,
		DrivetrainEfficiency = 0.9f,
		MaxRpm = 2000,
		ShiftRpm = 1850,
		Cylinders = 6,
		IsDiesel = true,
		Gears = [4.28f, 2.43f, 1.59f, 1],
		AxleRatio = 4.82f,
		HasFrontDrive = false,
		DriveWheelRadius = 20.8f,

		TopSpeedMph = 52,
		ReverseSpeedMph = 9,
		TurningCircleFeet = 72,
		Braking = 0.6f,
		DragArea = 5,
		WheelMass = 100,

		Driver = Seat.On( 165, 36.5f, 59.4f, 42.4f ),
		Passengers =
		[
			Seat.On( 143, -43, 60, 41.8f, 24, 90 ),
			Seat.On( 161, -43, 60, 41.8f, 24, 90 ),
			.. new[] { 98f, 53, 6, -36, -143, -181 }
				.SelectMany( x => new[] { 41.5f, 23.5f }.Select( y => Seat.On( x, y, 63.1f, 41.8f, 27 ) ) ),
			.. new[] { 53f, 6, -143, -181 }
				.SelectMany( x => new[] { -41.5f, -23.5f }.Select( y => Seat.On( x, y, 63.1f, 41.8f, 27 ) ) ),
			.. Seat.Rows( 2, 18, Seat.On( -86, 38, 60.5f, 41.8f, 24, -90 ) )
		],

		Headlight = new( 208, 38, 52.3f ),
		Exhaust = new( new( -202.6f, 26.2f, 22.4f ), new( -1, 0, 0.07f ) )
	};
}
