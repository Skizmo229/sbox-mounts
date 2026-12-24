using Source1.Mcv;
using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

/// <summary>The cars, a minibus and a forklift.</summary>
/// <remarks>
/// Their real figures are from reprints of handbooks and from road tests. Those say nothing about drag and where the weight is, and about
/// brakes only how soon a full load stops. So those three are what such a vehicle would have when it is empty.
/// </remarks>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The Renault 4CV, the game's taxi. Its engine is in the back.</summary>
	/// <remarks>Its figures are from the sources named at the top of this file.</remarks>
	static VehicleDefinition Renault4Cv => new()
	{
		Name = "car_renault_4cv",
		Title = "Renault 4CV Taxi",

		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/car_type_6.mdl",
			Pieces = Parts( "car_type_6", ["", "_rubber"], 6, "_glass" ),
			// The taxi's blue is in its texture. The game has the texture in white too, which takes on any color.
			Paint = new( "4cv_color_01" ) { Repainted = "4cv_color_02", Own = new Color32( 30, 75, 105 ) },
			Yaw = 90,
			Offset = new( 0, 0, 0.5f ),

			Mass = 560,
			Health = 1800,
			Wreck = Burnt( "car_type_6_gib", 5 ),

			Clearance = 8,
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
		WheelPower = 0.85f,
		MaxRpm = 4100,
		ShiftRpm = 3900,
		Gears = [3.7f, 1.85f, 1.07f],
		AxleRatio = 4.71f,
		FrontDrive = false,
		TyreRadius = 12,

		TopSpeed = 58,
		ReverseSpeed = 17,
		TurningCircle = 29,
		Braking = 0.6f,
		DragArea = 1,
		WheelMass = 12,

		Driver = Seat.On( 16, 12.5f, 24.8f, 13, 27 ),
		Passengers = [Seat.On( 16, -13, 24.8f, 13, 27 ), .. Seat.Rows( 1, 0, Seat.On( -17.5f, 12.5f, 25.4f, 13, 23 ) )],

		Headlight = new( 85, 26.5f, 34 ),
		// The model has no exhaust pipe, so this is under the rear bumper, where the engine is.
		Exhaust = new( new( -80, 17, 12 ), Vector3.Backward )
	};

	/// <summary>The first Ford Transit, a van, with the 1.7 liter V4.</summary>
	/// <remarks>
	/// <para>Its figures are from the sources named at the top of this file.</para>
	/// <para>Nothing found has the ratios of its gears, so they are the ones of Ford's Corsair, a car with that engine. Its top speed is in
	/// the middle of what a road test and a catalog say.</para>
	/// </remarks>
	static VehicleDefinition Transit => new()
	{
		Name = "van_ford_transit",
		Title = "Ford Transit",

		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/car_type_7.mdl",
			Pieces = Parts( "car_type_7", ["", "_rubber"], 3, "_glass" ),
			Paint = new( "1965_color_01" ),
			Yaw = 90,
			Offset = new( 0, 0, 41.3f ),

			Mass = 1185,
			Health = 1800,
			Wreck = Burnt( "car_type_7_gib", 3 ),

			Clearance = 10,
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
		WheelPower = 0.85f,
		MaxRpm = 4750,
		ShiftRpm = 4400,
		Gears = [3.543f, 2.396f, 1.412f, 1],
		AxleRatio = 4.444f,
		FrontDrive = false,
		TyreRadius = 12.6f,

		TopSpeed = 72,
		ReverseSpeed = 20,
		TurningCircle = 34,
		Braking = 0.7f,
		DragArea = 1.5f,
		WheelMass = 18,

		Driver = Seat.On( 20, 22.8f, 36.1f, 21.8f ),
		Passengers = [Seat.On( 20, -22.5f, 36.1f, 21.8f )],

		Headlight = new( 93, 38, 46.5f ),
		// The model has no exhaust pipe.
		Exhaust = new( new( -98, 25, 13 ), Vector3.Backward )
	};

	/// <summary>The Datsun 510, a car.</summary>
	/// <remarks>Its figures are from the sources named at the top of this file.</remarks>
	static VehicleDefinition Datsun510 => new()
	{
		Name = "car_datsun_510",
		Title = "Datsun 510",

		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/car_type_9.mdl",
			Pieces = Parts( "car_type_9", ["", "_wheel"], 6, "_glass" ),
			Paint = new( "datsan_color_01" ),
			Yaw = 90,
			Offset = new( 0, 0, 0.4f ),

			Mass = 978,
			Health = 1800,
			Wreck = Burnt( "car_type_9_gib", 3 ),

			Clearance = 8,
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
		WheelPower = 0.75f,
		MaxRpm = 5600,
		ShiftRpm = 5300,
		Gears = [3.66f, 2.18f, 1.419f, 1],
		AxleRatio = 3.7f,
		FrontDrive = false,
		TyreRadius = 11.4f,

		TopSpeed = 96,
		ReverseSpeed = 28,
		TurningCircle = 31,
		Braking = 0.8f,
		DragArea = 0.85f,
		WheelMass = 15,

		Driver = Seat.On( 4, 17.2f, 22.3f, 11.7f ),
		Passengers = [Seat.On( 4, -17.5f, 22.3f, 11.7f ), .. Seat.Rows( 1, 0, Seat.On( -27, 16, 25.5f, 11.4f, 24 ) )],

		Headlight = new( 99, 30, 30.9f ),
		Exhaust = new( new( -94, 28.1f, 16.1f ), Vector3.Backward )
	};

	/// <summary>The three-wheeled minibus that the game calls Bro 660: a Lambretta Lambro 550, the xe lam of Saigon.</summary>
	/// <remarks>
	/// <para>From lambretta.com and thelambro.com: its weight (390 kg), 198 cc engine, four gears and one back, and top speed (62
	/// km/h).</para>
	/// <para>Estimates: what power it has, the ratios of its gears and its turning circle.</para>
	/// <para>Its handlebars turn the one wheel at the front. For the Sandbox game that is two wheels in the same place, of which one is
	/// seen. Only the rear wheels keep it upright, so it falls over sooner than a car.</para>
	/// </remarks>
	static VehicleDefinition Lambro => new()
	{
		Name = "minibus_lambro",
		Title = "Lambro Minibus",

		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/car_type_8.mdl",
			Pieces = Parts( "car_type_8", [""], 1, "_glass" ),
			Paint = new( "bro660_color_01" ),
			Yaw = 90,
			Offset = new( 0, 0, 0.31f ),

			Mass = 390,
			Health = 1000,
			Wreck = Burnt( "car_type_8_gib", 3 ),

			Clearance = 9,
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
		WheelPower = 0.85f,
		MaxRpm = 4600,
		Cylinders = 1,
		IsTwoStroke = true,
		ShiftRpm = 4300,
		Gears = [4.6f, 2.4f, 1.45f, 1],
		AxleRatio = 7.1f,
		FrontDrive = false,
		TyreRadius = 10,

		TopSpeed = 39,
		ReverseSpeed = 8,
		TurningCircle = 25,
		Braking = 0.45f,
		DragArea = 0.9f,
		WheelMass = 8,

		// The driver sits in the middle of the bench, as the real ones did.
		Driver = Seat.On( 1, 0, 33.9f, 13 ),
		// The passengers sit along both sides of the back, facing each other.
		Passengers = [.. Seat.Rows( 4, 17.5f, Seat.On( -21.5f, 16.5f, 38.2f, 23.4f, 24, -90 ) )],

		Headlight = new( 38, 17.7f, 28.5f ),
		Exhaust = new( new( -16, 0.2f, 14 ), new( -1, 0, -0.1f ) )
	};

	/// <summary>
	/// A forklift that runs on gas, with room for one. Its driver raises and lowers the forks, and what stands on them goes along.
	/// </summary>
	/// <remarks>
	/// <para>The game doesn't say whose make it is, and it isn't quite like any. So all of its figures are what a forklift of its size had:
	/// about 4 t with its counterweight, some 50 horsepower, 11 miles per hour and forks that go up 82 in.</para>
	/// <para>Its small wheels at the back steer, and the ones at the front pull.</para>
	/// </remarks>
	static VehicleDefinition Forklift => new()
	{
		Name = "forklift",
		PictureZoom = 1.4f,
		Title = "Forklift",

		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/forklift.mdl",
			Pieces = Parts( "forklift", ["_base"] ),
			Offset = new( 0, 0, 0.07f ),

			Mass = 4000,
			Health = 1500,
			Wreck = Burnt( "forklift_gib", 10 ),

			Clearance = 6,
			FrontWheel = new( -39.45f, 18.55f, 9.64f ),
			RearWheel = new( 27.72f, 21.7f, 13.5f ),
			WheelRadius = 13.42f,
			FrontWheelRadius = 9.64f,
			WheelWidth = 8.6f,
			RearWheelWidth = 14,

			Lift = new()
			{
				Path = $"{VehicleModels}/drivable/forklift_mast.mdl",
				Forks = [new( new Vector3( 46.6f, -25, 5.4f ), new Vector3( 101.1f, 25, 54.1f ) )],

				// The inner rails, which slide in the outer ones, what joins them at the top, and the rod that pushes them up, with the
				// wheels of the chain on it.
				Mast =
				[
					new( new Vector3( 38.7f, 8.4f, 19.8f ), new Vector3( 46.4f, 12.5f, 95.4f ) ),
					new( new Vector3( 38.7f, -12.5f, 19.8f ), new Vector3( 46.4f, -8.4f, 95.4f ) ),
					new( new Vector3( 39.6f, -8.8f, 91.6f ), new Vector3( 45.6f, 8.8f, 94.4f ) ),
					new( new Vector3( 41, -6.8f, 66.5f ), new Vector3( 45.7f, 6.8f, 81.1f ) )
				],

				Most = 82,
				Solids =
				[
					new( new Vector3( 50, 16.8f, 5.6f ), new Vector3( 100.9f, 22.2f, 8 ) ),
					new( new Vector3( 50, -22.2f, 5.6f ), new Vector3( 100.9f, -16.8f, 8 ) ),
					new( new Vector3( 46.8f, -24.6f, 8 ), new Vector3( 51, 24.6f, 53.8f ) )
				]
			},

			SteeringWheel = new( 18.2f, 0, 56.4f ),
			SteeringColumn = new( 0.42f, 0, -0.91f ),
			SteeringWheelRadius = 6.6f
		},

		// The engine and the counterweight are at the back.
		MassCenter = new( -12, 0, 24 ),
		Horsepower = 50,
		WheelPower = 0.8f,
		MaxRpm = 2600,
		ShiftRpm = 2500,
		Gears = [2.2f, 1],
		AxleRatio = 18.7f,
		FrontDrive = false,
		TyreRadius = 13.42f,

		TopSpeed = 11,
		ReverseSpeed = 11,
		TurningCircle = 15,
		Braking = 0.4f,
		DragArea = 3,
		WheelMass = 40,

		IsOpen = true,
		Driver = Seat.On( -8, 0, 48.5f, 31, 27 ),

		Headlight = new( 20, 20, 91 ),
		Exhaust = new( new( -57, 8, 20 ), Vector3.Backward )
	};
}
