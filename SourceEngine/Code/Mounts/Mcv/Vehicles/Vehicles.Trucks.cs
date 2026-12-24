using Source1.Mcv;
using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

/// <summary>The trucks, the ambulance and the bus.</summary>
/// <remarks>
/// Their real figures are from reprints of handbooks and from road tests. Those say nothing about drag and where the weight is, and about
/// brakes only how soon a full load stops. So those three are what such a vehicle would have when it is empty.
/// </remarks>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The Dodge WC-54, an ambulance.</summary>
	/// <remarks>Its figures are from the sources named at the top of this file.</remarks>
	static VehicleDefinition Wc54 => new()
	{
		Name = "ambulance_wc54",
		Title = "Dodge WC-54 Ambulance",

		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/military_ambulance_wc54.mdl",
			Pieces = Parts( "military_ambulance_wc54", [""], 4 ),
			Yaw = -90,
			Offset = new( 0, 0, 0.9f ),

			Mass = 2685,
			Health = 1800,
			Wreck = Charred( "military_ambulance_wc54" ),

			Clearance = 14,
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
		WheelPower = 0.85f,
		MaxRpm = 3200,
		Cylinders = 6,
		ShiftRpm = 2900,
		Gears = [6.4f, 3.09f, 1.69f, 1],
		AxleRatio = 5.83f,
		TyreRadius = 16.8f,

		TopSpeed = 55,
		ReverseSpeed = 7,
		TurningCircle = 52,
		Braking = 0.6f,
		DragArea = 3,
		WheelMass = 55,

		Driver = Seat.On( 18, 14.8f, 41.7f, 26.2f ),
		Passengers = [Seat.On( 18, -15.5f, 41.7f, 26.2f ), .. Seat.Rows( 3, 22, Seat.On( -53, 28, 48.5f, 26, 28, -90 ) )],

		Headlight = new( 89, 23, 46.4f ),
		Exhaust = new( new( -19.1f, 28.7f, 13.2f ), new( -0.71f, 0.69f, -0.12f ) )
	};

	/// <summary>The GAZ-63, a small Soviet army truck.</summary>
	/// <remarks>Its figures are from the sources named at the top of this file.</remarks>
	static VehicleDefinition Gaz63 => new()
	{
		Name = "truck_gaz63",
		Title = "GAZ-63",

		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/vc_soviet_military_small_truck.mdl",
			Pieces = Parts( "vc_soviet_military_small_truck", ["_base", "_rubber"], 3 ),
			Offset = new( 0, 0, 0.45f ),

			Mass = 3200,
			Health = 1800,
			Wreck = Charred( "vc_soviet_military_small_truck_base" ),

			Clearance = 15,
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
		WheelPower = 0.75f,
		MaxRpm = 2800,
		Cylinders = 6,
		ShiftRpm = 2600,
		Gears = [6.4f, 3.09f, 1.69f, 1],
		LowRange = 1.96f,
		AxleRatio = 7.6f,
		// No source has the radius of the tires. This is what the truck's speed in top gear takes.
		TyreRadius = 18.4f,

		TopSpeed = 40,
		ReverseSpeed = 5,
		TurningCircle = 57,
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
	/// The M35A2, a cargo truck, without its canvas, so that whoever rides in the back can see out. The game has it that way too.
	/// </summary>
	/// <remarks>Its figures are from the sources named at the top of this file.</remarks>
	static VehicleDefinition M35A2 => new()
	{
		Name = "truck_m35a2",
		Title = "M35A2 Cargo Truck",

		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/military_truck_m35a2.mdl",
			Pieces =
			[
				.. Parts( "military_m35a2", ["_chassis", "_cab", "_body_noawning", "_rubber"] ),
				new( $"{VehicleModels}/military_truck_m35a2_glass.mdl", Solid: false )
			],
			Offset = new( 0, -6.45f, 0.5f ),

			Mass = 5910,
			Health = 1800,
			Wreck = Charred( "military_m35a2_broken" ),

			Clearance = 16,
			FrontWheel = new( 96.4f, 34.9f, 21.1f ),
			RearWheel = new( -65.5f, 37.5f, 21.1f ),
			Tandem = 48.5f,
			WheelRadius = 21.1f,
			WheelWidth = 10.8f,
			RearWheelWidth = 23.8f,

			SteeringWheel = new( 56.87f, 18.47f, 76.05f ),
			SteeringColumn = new( 0.837f, 0, -0.547f ),
			SteeringWheelRadius = 7.96f
		},

		MassCenter = new( 8, 0, 37 ),
		Horsepower = 140,
		WheelPower = 0.8f,
		MaxRpm = 2600,
		Cylinders = 6,
		ShiftRpm = 2400,
		Gears = [5.02f, 2.78f, 1.62f, 1, 0.79f],
		LowRange = 1.96f,
		AxleRatio = 6.72f * 1.01f,
		TyreRadius = 19.4f,

		TopSpeed = 56,
		ReverseSpeed = 9,
		TurningCircle = 75,
		Braking = 0.6f,
		DragArea = 4.5f,
		WheelMass = 110,

		Driver = Seat.On( 38.5f, 18, 62.4f, 46.2f ),
		Passengers = [Seat.On( 38.5f, -13, 62.4f, 46.2f ), .. Seat.Rows( 6, 24, Seat.OnFloor( 2, 39, 55.9f, -90 ) )],

		Headlight = new( 130, 19.5f, 60.5f ),
		// The exhaust stack bends away from the cab at the top.
		Exhaust = new( new( 70.1f, -40.7f, 107 ), Vector3.Right ),
		IsDiesel = true
	};

	/// <summary>The M35A2 with its bows and canvas over the back.</summary>
	/// <remarks>
	/// The army gives about 60 lb for such a cover on a trailer, and 80 lb for a long 5-ton truck's. With the bows, the 60 kg here are an
	/// estimate.
	/// </remarks>
	static VehicleDefinition M35A2Covered => M35A2 with
	{
		Name = "truck_m35a2_covered",
		Title = "M35A2 Cargo Truck with Cover",

		Shape = M35A2.Shape with
		{
			Path = $"{VehicleModels}/drivable/military_truck_m35a2_covered.mdl",
			Pieces =
			[
				.. Parts( "military_m35a2", ["_chassis", "_cab", "_body", "_rubber"], canvas: "_awning" ),
				new( $"{VehicleModels}/military_truck_m35a2_glass.mdl", Solid: false )
			],
			Mass = 5970
		},

		MassCenter = new( 7, 0, 38 )
	};

	/// <summary>The Ural-375D, a truck with a canvas over its bed.</summary>
	/// <remarks>Its figures are from the sources named at the top of this file.</remarks>
	static VehicleDefinition Ural375 => new()
	{
		Name = "truck_ural375",
		Title = "Ural-375D",

		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/military_ural375.mdl",
			Pieces = Parts( "military_ural375", ["_base", "_rubber"], 5, canvas: "_awning" ),

			Mass = 8400,
			Health = 1800,
			Wreck = Charred( "military_ural375_base" ),

			Clearance = 18,
			FrontWheel = new( 91.2f, 37.6f, 23.2f ),
			RearWheel = new( -67.85f, 37.6f, 23.2f ),
			Tandem = 52.7f,
			WheelRadius = 23.2f,
			WheelWidth = 14.5f,

			SteeringWheel = new( 63.67f, 19.61f, 77.09f ),
			SteeringColumn = new( 0.643f, 0, -0.766f ),
			SteeringWheelRadius = 8.71f
		},

		MassCenter = new( 4, 0, 39 ),
		Horsepower = 180,
		WheelPower = 0.75f,
		MaxRpm = 3200,
		Cylinders = 8,
		ShiftRpm = 2900,
		Gears = [6.17f, 3.4f, 1.79f, 1, 0.78f],
		LowRange = 2.15f / 1.3f,
		AxleRatio = 8.9f * 1.3f,
		TyreRadius = 23,

		TopSpeed = 47,
		ReverseSpeed = 6,
		TurningCircle = 69,
		Braking = 0.6f,
		DragArea = 6,
		WheelMass = 190,

		Driver = Seat.On( 46.5f, 19.5f, 58.5f, 44.3f ),
		Passengers = [Seat.On( 46.5f, -11, 58.5f, 44.3f ), .. Seat.Rows( 6, 24, Seat.OnFloor( -7, 41, 50.7f, -90 ) )],

		Headlight = new( 129, 26, 52 ),
		Exhaust = new( new( -13.1f, -34, 44.7f ), Vector3.Right )
	};

	/// <summary>
	/// The Ural-375D with a missile of the S-125, to load the launchers with, as the game has it. The missile is on the right, on a frame
	/// that takes the place of the bed. Only those in the cab ride along.
	/// </summary>
	/// <remarks>The missile weighs 953 kg. What the frame weighs is an estimate: 500 kg more than the bed.</remarks>
	static VehicleDefinition Ural375Missile => Ural375 with
	{
		Name = "truck_ural375_s125",
		Title = "Ural-375D with S-125 Missile",
		Shape = Ural375.Shape with
		{
			Path = $"{VehicleModels}/drivable/military_ural375_s125.mdl",
			Pieces = Parts( "military_ural375", ["_s125_base", "_rubber"], 5 ),
			Mass = 9853,
			Wreck = Charred( "military_ural375_s125_base" )
		},
		MassCenter = new( -2.5f, -2.4f, 48.5f ),
		Passengers = [Ural375.Passengers[0]]
	};

	/// <summary>The ZiL-157, a truck, with the engine and gears of the later ones, from 1961 on.</summary>
	/// <remarks>Its figures are from the sources named at the top of this file.</remarks>
	static VehicleDefinition Zil157 => new()
	{
		Name = "truck_zil157",
		Title = "ZiL-157",

		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/vc_soviet_military_big_truck.mdl",
			Pieces = Parts( "vc_soviet_military_big_truck", ["_base", "_rubber"], 3, canvas: "_awning" ),
			Offset = new( 0, 0, -1.5f ),

			Mass = 5540,
			Health = 1800,
			Wreck = Charred( "vc_soviet_military_big_truck_base" ),

			Clearance = 16,
			FrontWheel = new( 100.1f, 32.5f, 19.5f ),
			RearWheel = new( -62.35f, 32.5f, 20.05f ),
			Tandem = 48.7f,
			WheelRadius = 19.75f,
			WheelWidth = 12.3f,

			SteeringWheel = new( 58.96f, 13.81f, 66.35f ),
			SteeringColumn = new( 0.699f, 0, -0.715f ),
			SteeringWheelRadius = 7.44f
		},

		MassCenter = new( 11, 0, 35 ),
		Horsepower = 109,
		WheelPower = 0.75f,
		MaxRpm = 2800,
		Cylinders = 6,
		ShiftRpm = 2600,
		Gears = [7.44f, 4.1f, 2.29f, 1.47f, 1],
		LowRange = 2.27f / 1.16f,
		AxleRatio = 6.67f * 1.16f,
		TyreRadius = 19.9f,

		TopSpeed = 40,
		ReverseSpeed = 6,
		TurningCircle = 73,
		Braking = 0.55f,
		DragArea = 5,
		WheelMass = 115,

		Driver = Seat.On( 48, 14.5f, 49.5f, 40.7f, 25 ),
		Passengers = [Seat.On( 48, -10, 49.5f, 40.7f, 25 ), .. Seat.Rows( 6, 24, Seat.OnFloor( 8, 35, 47.8f, -90 ) )],

		Headlight = new( 115, 20, 54.5f ),
		Exhaust = new( new( -60.7f, -31.7f, 39.6f ), Vector3.Right )
	};

	/// <summary>
	/// The ZiL-157 with the same frame and missile as the Ural-375D. This is what the real loaders were, the PR-14A. They carried two
	/// missiles, and the game's has one.
	/// </summary>
	static VehicleDefinition Zil157Missile => Zil157 with
	{
		Name = "truck_zil157_s125",
		Title = "ZiL-157 with S-125 Missile",
		Shape = Zil157.Shape with
		{
			Path = $"{VehicleModels}/drivable/vc_soviet_military_big_truck_s125.mdl",
			Pieces = Parts( "vc_soviet_military_big_truck", ["_s125", "_rubber"], 3 ),
			Mass = 6993,
			Wreck = Charred( "vc_soviet_military_big_truck_s125" )
		},
		MassCenter = new( 1, -3, 46 ),
		Passengers = [Zil157.Passengers[0]]
	};

	/// <summary>
	/// The ZiL-157 with boards along its bed, poles on its cab and branches over it, as the game has one. All that weighs 250 kg, an
	/// estimate.
	/// </summary>
	static VehicleDefinition Zil157Camouflaged => Zil157 with
	{
		Name = "truck_zil157_camo",
		PictureZoom = 1.32f,
		Title = "ZiL-157 Camouflaged",
		Shape = Zil157.Shape with
		{
			Path = $"{VehicleModels}/drivable/vc_soviet_military_big_truck_camo.mdl",
			Pieces = Parts( "vc_soviet_military_big_truck", ["_base", "_rubber", "_accessory"], 3 ),
			Mass = 5790
		},
		MassCenter = new( 12, 0, 35.5f )
	};

	/// <summary>A tanker truck with the cab that the British AEC Mercury had. Its tank is empty.</summary>
	/// <remarks>
	/// <para>Its figures are from the sources named at the top of this file.</para>
	/// <para>Estimates, as none of the sources has them: what this truck weighs with a tank, and how tight it turns.</para>
	/// </remarks>
	static VehicleDefinition Tanker => new()
	{
		Name = "truck_tanker",
		Title = "Tanker Truck",

		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/civil_truck_tanker.mdl",
			Pieces = [.. Parts( "civil_truck_base", [""], 6 ), new( $"{VehicleModels}/civil_truck_back_b.mdl" )],
			// Only the cab takes a color. The game leaves what is behind the cab as it is.
			Paint = new( "civil_truck_cabine" ),
			Yaw = 90,
			Offset = new( 0, 0, 1.3f ),

			Mass = 6600,
			Health = 1800,
			Wreck = [.. Burnt( "civil_truck_base_gib_", 3 ), .. Charred( "civil_truck_back_b" )],

			Clearance = 15,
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
		WheelPower = 0.9f,
		MaxRpm = 2400,
		Cylinders = 6,
		ShiftRpm = 2200,
		Gears = [6.63f, 4.44f, 2.54f, 1.53f, 1, 0.75f],
		AxleRatio = 5.87f,
		FrontDrive = false,
		TyreRadius = 19.9f,

		TopSpeed = 57,
		ReverseSpeed = 7,
		TurningCircle = 52,
		Braking = 0.6f,
		DragArea = 4.5f,
		WheelMass = 95,

		Driver = Seat.On( 39, 27.5f, 61.3f, 45.4f ),
		Passengers = [Seat.On( 39, -27.3f, 61.3f, 45.4f )],

		Headlight = new( 76, 33, 34.3f ),
		IsDiesel = true
	};

	/// <summary>The tanker's truck with an empty box on it instead of the tank.</summary>
	/// <remarks>
	/// Estimates, as the rest of this truck's weight is: what the box weighs, and how much more air it pushes, as it is taller than the
	/// cab.
	/// </remarks>
	static VehicleDefinition BoxTruck => Tanker with
	{
		Name = "truck_box",
		Title = "Box Truck",
		Shape = Tanker.Shape with
		{
			Path = $"{VehicleModels}/drivable/civil_truck_box.mdl",
			Pieces = [.. Parts( "civil_truck_base", [""], 6 ), new( $"{VehicleModels}/civil_truck_back_a.mdl" )],
			Mass = 6100,
			Wreck = [.. Burnt( "civil_truck_base_gib_", 3 ), .. Charred( "civil_truck_back_a" )]
		},
		MassCenter = new( -40, 0, 42 ),
		DragArea = 5.5f
	};

	/// <summary>A tractor: the cab of the tanker and the box truck, with nothing on its frame but the plate for a semi-trailer.</summary>
	static VehicleDefinition Tractor => Tanker with
	{
		Name = "truck_tractor",
		Title = "Tractor Truck",
		Shape = Tanker.Shape with
		{
			Path = $"{VehicleModels}/drivable/civil_truck_tractor.mdl",
			Pieces = Parts( "civil_truck_base", [""], 6 ),
			Mass = 5000,
			Wreck = Burnt( "civil_truck_base_gib_", 3 )
		},
		MassCenter = new( -25, 0, 34 ),
		FifthWheel = new( -98, 0, 48 )
	};

	/// <summary>A city bus, which isn't a real one.</summary>
	/// <remarks>
	/// <para>Its figures are those of a Leyland Worldmaster, which has its size, with the middle one of the axles that Leyland had for such
	/// a bus.</para>
	/// <para>Estimate: the turning circle.</para>
	/// </remarks>
	static VehicleDefinition Bus => new()
	{
		Name = "bus",
		Title = "City Bus",

		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/urban_bus.mdl",
			Pieces = Parts( "urban_bus", ["_base", "_rubber"], 5 ),

			// The texture of the bus doesn't mark what is paint, so its panels are listed here. The cream texture that the game has too is
			// the lightest, and keeps a darker stripe in any color. The second panel is the lid on the roof.
			Paint = new( "bus_base_01" )
			{
				Repainted = "bus_base_03",
				Own = new Color32( 74, 130, 104 ),
				Base = new Color32( 219, 196, 129 ),
				Panels = [(new( 0, 0.405f, 1, 1 ), 60), (new( 0.805f, 0.83f, 0.9f, 0.89f ), 20)],
				// The bars of the grille aren't painted. The board that says where the bus goes is on the panel over the windshield, and
				// takes the color with that.
				Bare = [new( 0.158f, 0.772f, 0.24f, 0.808f )]
			},

			Yaw = 90,
			Offset = new( 0, 0, 24.7f ),

			Mass = 8740,
			Health = 1800,
			Wreck = Charred( "urban_bus_base" ),

			Clearance = 13,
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
		WheelPower = 0.9f,
		MaxRpm = 2000,
		Cylinders = 6,
		ShiftRpm = 1850,
		Gears = [4.28f, 2.43f, 1.59f, 1],
		AxleRatio = 4.82f,
		FrontDrive = false,
		TyreRadius = 20.8f,

		TopSpeed = 52,
		ReverseSpeed = 9,
		TurningCircle = 72,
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
		Exhaust = new( new( -202.6f, 26.2f, 22.4f ), new( -1, 0, 0.07f ) ),
		IsDiesel = true
	};
}
