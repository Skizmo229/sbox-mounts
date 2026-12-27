using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The Dodge WC-54, an ambulance.</summary>
	/// <remarks>Sources: reprints of handbooks, and road tests. Estimates: brakes, drag, center of mass.</remarks>
	static VehicleDefinition Wc54 => new()
	{
		Name = "ambulance_wc54",
		Title = "Dodge WC-54 Ambulance",

		Shape = new()
		{
			Path = $"{DrivableModels}/military_ambulance_wc54.mdl",
			Pieces = ModelPieces( "military_ambulance_wc54", [""], windowCount: 4 ),
			Yaw = -90,
			Offset = new( 0, 0, 0.9f ),

			Mass = 2685,
			Health = 1800,
			Wreck = CharredWreck( "military_ambulance_wc54" ),

			GroundClearance = 14,
			FrontWheel = new( 70.8f, 37.8f, 18.5f ),
			RearWheel = new( -60.8f, 37.8f, 18.5f ),
			WheelRadius = 18.5f,
			WheelWidth = 12.3f,

			SteeringWheel = new( 28.31f, 14.63f, 53.12f ),
			SteeringColumn = new( 0.817f, 0, -0.576f ),
			SteeringWheelRadius = 7.41f
		},

		MassCenter = new( 1, 0, 33 ),
		Horsepower = 92,
		DrivetrainEfficiency = 0.85f,
		MaxRpm = 3200,
		ShiftRpm = 2900,
		Cylinders = 6,
		Gears = [6.4f, 3.09f, 1.69f, 1],
		AxleRatio = 5.83f,
		DriveWheelRadius = 16.8f,

		TopSpeedMph = 55,
		ReverseSpeedMph = 7,
		TurningCircleFeet = 52,
		Braking = 0.6f,
		DragArea = 3,
		WheelMass = 55,

		Driver = Seat.On( 18, 14.8f, 41.7f, 26.2f ),
		Passengers = [Seat.On( 18, -15.5f, 41.7f, 26.2f ), .. Seat.Rows( 3, 22, Seat.On( -53, 28, 48.5f, 26, 28, -90 ) )],

		Headlight = new( 89, 23, 46.4f ),
		Exhaust = new( new( -19.1f, 28.7f, 13.2f ), new( -0.71f, 0.69f, -0.12f ) )
	};

	/// <summary>The GAZ-63, a small Soviet army truck.</summary>
	/// <remarks>Sources: reprints of handbooks, and road tests. Estimates: brakes, drag, center of mass.</remarks>
	static VehicleDefinition Gaz63 => new()
	{
		Name = "truck_gaz63",
		Title = "GAZ-63",

		Shape = new()
		{
			Path = $"{DrivableModels}/vc_soviet_military_small_truck.mdl",
			Pieces = ModelPieces( "vc_soviet_military_small_truck", ["_base", "_rubber"], windowCount: 3 ),
			Offset = new( 0, 0, 0.45f ),

			Mass = 3200,
			Health = 1800,
			Wreck = CharredWreck( "vc_soviet_military_small_truck_base" ),

			GroundClearance = 15,
			FrontWheel = new( 90.2f, 34, 18.25f ),
			RearWheel = new( -44.8f, 34, 18.25f ),
			WheelRadius = 18.25f,
			WheelWidth = 11.9f,

			SteeringWheel = new( 59.59f, 14.26f, 60.57f ),
			SteeringColumn = new( 0.699f, 0, -0.715f ),
			SteeringWheelRadius = 7.68f
		},

		MassCenter = new( 24, 0, 34 ),
		Horsepower = 70,
		DrivetrainEfficiency = 0.75f,
		MaxRpm = 2800,
		ShiftRpm = 2600,
		Cylinders = 6,
		Gears = [6.4f, 3.09f, 1.69f, 1],
		LowRange = 1.96f,
		AxleRatio = 7.6f,
		// No source has the radius of the tires. This is what the truck's speed in top gear takes.
		DriveWheelRadius = 18.4f,

		TopSpeedMph = 40,
		ReverseSpeedMph = 5,
		TurningCircleFeet = 57,
		Braking = 0.6f,
		DragArea = 3.5f,
		WheelMass = 85,

		Driver = Seat.On( 46, 14.2f, 44, 36.5f, 26 ),
		Passengers = [Seat.On( 46, -14, 44, 36.5f, 26 ), .. Seat.Rows( 5, 25, Seat.OnFloor( 10, 26, 44, -90 ) )],

		Headlight = new( 114, 24, 42 ),
		// The model has no exhaust pipe. This is under the side of the bed, between the cab and the mudguard.
		Exhaust = new( new( -4, 34, 27 ), new( -0.3f, 0.95f, -0.1f ) )
	};

	/// <summary>
	/// The M35A2, a cargo truck, without its canvas so that whoever rides in the back can see out. The game has it that way too.
	/// </summary>
	/// <remarks>Sources: reprints of handbooks, and road tests. Estimates: brakes, drag, center of mass.</remarks>
	static VehicleDefinition M35A2 => new()
	{
		Name = "truck_m35a2",
		Title = "M35A2 Cargo Truck",

		Shape = new()
		{
			Path = $"{DrivableModels}/military_truck_m35a2.mdl",
			Pieces =
			[
				.. ModelPieces( "military_m35a2", ["_chassis", "_cab", "_body_noawning", "_rubber"] ),
				new( $"{VehicleModels}/military_truck_m35a2_glass.mdl", IsSolid: false )
			],
			Offset = new( 0, -6.45f, 0.5f ),

			Mass = 5910,
			Health = 1800,
			Wreck = CharredWreck( "military_m35a2_broken" ),

			GroundClearance = 16,
			FrontWheel = new( 96.4f, 34.9f, 21.1f ),
			RearWheel = new( -65.5f, 37.5f, 21.1f ),
			TandemSpacing = 48.5f,
			WheelRadius = 21.1f,
			WheelWidth = 10.8f,
			RearWheelWidth = 23.8f,

			SteeringWheel = new( 56.87f, 18.47f, 76.05f ),
			SteeringColumn = new( 0.837f, 0, -0.547f ),
			SteeringWheelRadius = 7.96f
		},

		MassCenter = new( 8, 0, 37 ),
		Horsepower = 140,
		DrivetrainEfficiency = 0.8f,
		MaxRpm = 2600,
		ShiftRpm = 2400,
		Cylinders = 6,
		IsDiesel = true,
		Gears = [5.02f, 2.78f, 1.62f, 1, 0.79f],
		LowRange = 1.96f,
		AxleRatio = 6.72f * 1.01f,
		DriveWheelRadius = 19.4f,

		TopSpeedMph = 56,
		ReverseSpeedMph = 9,
		TurningCircleFeet = 75,
		Braking = 0.6f,
		DragArea = 4.5f,
		WheelMass = 110,

		Driver = Seat.On( 38.5f, 18, 62.4f, 46.2f ),
		Passengers = [Seat.On( 38.5f, -13, 62.4f, 46.2f ), .. Seat.Rows( 6, 24, Seat.OnFloor( 2, 39, 55.9f, -90 ) )],

		Headlight = new( 130, 19.5f, 60.5f ),
		// The stack bends away from the cab at the top.
		Exhaust = new( new( 70.1f, -40.7f, 107 ), Vector3.Right )
	};

	/// <summary>The M35A2 with its bows and canvas over the back.</summary>
	/// <remarks>
	/// Estimates: the weight of both, 60 kg. The army gives about 60 lb for such a cover on a trailer, and 80 lb for a long 5-ton truck's.
	/// </remarks>
	static VehicleDefinition M35A2Covered => M35A2 with
	{
		Name = "truck_m35a2_covered",
		Title = "M35A2 Cargo Truck with Cover",

		Shape = M35A2.Shape with
		{
			Path = $"{DrivableModels}/military_truck_m35a2_covered.mdl",
			Pieces =
			[
				.. ModelPieces( "military_m35a2", ["_chassis", "_cab", "_body", "_rubber"], canvasSuffix: "_awning" ),
				new( $"{VehicleModels}/military_truck_m35a2_glass.mdl", IsSolid: false )
			],

			Mass = 5970
		},

		MassCenter = new( 7, 0, 38 )
	};

	/// <summary>The Ural-375D, a truck with a canvas over its bed.</summary>
	/// <remarks>Sources: reprints of handbooks, and road tests. Estimates: brakes, drag, center of mass.</remarks>
	static VehicleDefinition Ural375 => new()
	{
		Name = "truck_ural375",
		Title = "Ural-375D",

		Shape = new()
		{
			Path = $"{DrivableModels}/military_ural375.mdl",
			Pieces = ModelPieces( "military_ural375", ["_base", "_rubber"], windowCount: 5, canvasSuffix: "_awning" ),

			Mass = 8400,
			Health = 1800,
			Wreck = CharredWreck( "military_ural375_base" ),

			GroundClearance = 18,
			FrontWheel = new( 91.2f, 37.6f, 23.2f ),
			RearWheel = new( -67.85f, 37.6f, 23.2f ),
			TandemSpacing = 52.7f,
			WheelRadius = 23.2f,
			WheelWidth = 14.5f,

			SteeringWheel = new( 63.67f, 19.61f, 77.09f ),
			SteeringColumn = new( 0.643f, 0, -0.766f ),
			SteeringWheelRadius = 8.71f
		},

		MassCenter = new( 4, 0, 39 ),
		Horsepower = 180,
		DrivetrainEfficiency = 0.75f,
		MaxRpm = 3200,
		ShiftRpm = 2900,
		Cylinders = 8,
		Gears = [6.17f, 3.4f, 1.79f, 1, 0.78f],
		LowRange = 2.15f / 1.3f,
		AxleRatio = 8.9f * 1.3f,
		DriveWheelRadius = 23,

		TopSpeedMph = 47,
		ReverseSpeedMph = 6,
		TurningCircleFeet = 69,
		Braking = 0.6f,
		DragArea = 6,
		WheelMass = 190,

		Driver = Seat.On( 46.5f, 19.5f, 58.5f, 44.3f ),
		Passengers = [Seat.On( 46.5f, -11, 58.5f, 44.3f ), .. Seat.Rows( 6, 24, Seat.OnFloor( -7, 41, 50.7f, -90 ) )],

		Headlight = new( 129, 26, 52 ),
		Exhaust = new( new( -13.1f, -34, 44.7f ), Vector3.Right )
	};

	/// <summary>
	/// The Ural-375D with a missile to load the <see cref="S125"/> with, as the game has it. The missile is on the right, on a frame in
	/// place of the bed. Only those in the cab ride along.
	/// </summary>
	/// <remarks>
	/// <para>The missile weighs 953 kg.</para>
	/// <para>Estimates: the weight of the frame, 500 kg more than the bed.</para>
	/// </remarks>
	static VehicleDefinition Ural375Missile => Ural375 with
	{
		Name = "truck_ural375_s125",
		Title = "Ural-375D with S-125 Missile",

		Shape = Ural375.Shape with
		{
			Path = $"{DrivableModels}/military_ural375_s125.mdl",
			Pieces = ModelPieces( "military_ural375", ["_s125_base", "_rubber"], windowCount: 5 ),
			Mass = 9853,
			Wreck = CharredWreck( "military_ural375_s125_base" )
		},

		MassCenter = new( -2.5f, -2.4f, 48.5f ),
		Passengers = [Ural375.Passengers[0]]
	};

	/// <summary>The ZiL-157, a truck, with the engine and gears of the later ones, from 1961 on.</summary>
	/// <remarks>Sources: reprints of handbooks, and road tests. Estimates: brakes, drag, center of mass.</remarks>
	static VehicleDefinition Zil157 => new()
	{
		Name = "truck_zil157",
		Title = "ZiL-157",

		Shape = new()
		{
			Path = $"{DrivableModels}/vc_soviet_military_big_truck.mdl",
			Pieces = ModelPieces( "vc_soviet_military_big_truck", ["_base", "_rubber"], windowCount: 3, canvasSuffix: "_awning" ),
			Offset = new( 0, 0, -1.5f ),

			Mass = 5540,
			Health = 1800,
			Wreck = CharredWreck( "vc_soviet_military_big_truck_base" ),

			GroundClearance = 16,
			FrontWheel = new( 100.1f, 32.5f, 19.5f ),
			RearWheel = new( -62.35f, 32.5f, 20.05f ),
			TandemSpacing = 48.7f,
			WheelRadius = 19.75f,
			WheelWidth = 12.3f,

			SteeringWheel = new( 58.96f, 13.81f, 66.35f ),
			SteeringColumn = new( 0.699f, 0, -0.715f ),
			SteeringWheelRadius = 7.44f
		},

		MassCenter = new( 11, 0, 35 ),
		Horsepower = 109,
		DrivetrainEfficiency = 0.75f,
		MaxRpm = 2800,
		ShiftRpm = 2600,
		Cylinders = 6,
		Gears = [7.44f, 4.1f, 2.29f, 1.47f, 1],
		LowRange = 2.27f / 1.16f,
		AxleRatio = 6.67f * 1.16f,
		DriveWheelRadius = 19.9f,

		TopSpeedMph = 40,
		ReverseSpeedMph = 6,
		TurningCircleFeet = 73,
		Braking = 0.55f,
		DragArea = 5,
		WheelMass = 115,

		Driver = Seat.On( 48, 14.5f, 49.5f, 40.7f, 25 ),
		Passengers = [Seat.On( 48, -10, 49.5f, 40.7f, 25 ), .. Seat.Rows( 6, 24, Seat.OnFloor( 8, 35, 47.8f, -90 ) )],

		Headlight = new( 115, 20, 54.5f ),
		Exhaust = new( new( -60.7f, -31.7f, 39.6f ), Vector3.Right )
	};

	/// <summary>The ZiL-157 with boards along its bed, poles on its cab and branches over it, as the game has one.</summary>
	/// <remarks>Estimates: the weight of all that, 250 kg.</remarks>
	static VehicleDefinition Zil157Camouflaged => Zil157 with
	{
		Name = "truck_zil157_camo",
		Title = "ZiL-157 Camouflaged",
		PictureZoom = 1.32f,

		Shape = Zil157.Shape with
		{
			Path = $"{DrivableModels}/vc_soviet_military_big_truck_camo.mdl",
			Pieces = ModelPieces( "vc_soviet_military_big_truck", ["_base", "_rubber", "_accessory"], windowCount: 3 ),
			Mass = 5790
		},

		MassCenter = new( 12, 0, 35.5f )
	};

	/// <summary>
	/// The ZiL-157 with the same frame and missile as the Ural-375D. The real loaders, the PR-14A, were built on this truck and carried two
	/// missiles. The game's has one.
	/// </summary>
	static VehicleDefinition Zil157Missile => Zil157 with
	{
		Name = "truck_zil157_s125",
		Title = "ZiL-157 with S-125 Missile",

		Shape = Zil157.Shape with
		{
			Path = $"{DrivableModels}/vc_soviet_military_big_truck_s125.mdl",
			Pieces = ModelPieces( "vc_soviet_military_big_truck", ["_s125", "_rubber"], windowCount: 3 ),
			Mass = 6993,
			Wreck = CharredWreck( "vc_soviet_military_big_truck_s125" )
		},

		MassCenter = new( 1, -3, 46 ),
		Passengers = [Zil157.Passengers[0]]
	};
}
