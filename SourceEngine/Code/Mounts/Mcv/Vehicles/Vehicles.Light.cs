using Source1.Mcv;
using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

/// <summary>
/// The jeeps and cars besides the M38. Their real figures are from reprints of handbooks and from road tests. Those say nothing about drag and
/// where the weight is, and about brakes only how soon a full load stops, so those are what such a vehicle would have when it is empty.
/// </summary>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The one with gears in its wheel hubs, which is what makes it stand so high.</summary>
	static VehicleDefinition Uaz469 => new()
	{
		Name = "jeep_uaz469",
		Title = "UAZ-469",
		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/military_uaz469.mdl",
			// The rear window is the one that its own pose doesn't put in its place.
			Pieces = [.. Parts( "military_uaz469", ["_base", "_rubber", "_roof"], 8 ).Select( piece => piece.Path.EndsWith( "_glass_2.mdl" ) ? piece with { Yaw = 90 } : piece )],
			Mass = 1650,
			Health = 1300,
			Wreck = Charred( "military_uaz469_base" ),
			Clearance = 12,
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
		WheelPower = 0.7f,
		MaxRpm = 4000,
		ShiftRpm = 3600,
		Gears = [4.12f, 2.64f, 1.58f, 1],
		LowRange = 1.94f,
		AxleRatio = 5.38f,
		TyreRadius = 14.4f,
		TopSpeed = 62,
		ReverseSpeed = 12,
		TurningCircle = 43,
		Braking = 0.6f,
		DragArea = 2,
		WheelMass = 35,
		// People here sit as high as real ones do with a smaller head and no helmet. Under a low roof they have to sink into the seats, here and below.
		Driver = Seat.On( 4.5f, 13.7f, 36.5f, 23.7f ),
		Passengers = [Seat.On( 4.5f, -14.5f, 36.5f, 23.7f ), .. Seat.Rows( 1, 0, Seat.On( -28.5f, 14, 36.5f, 23.7f, 24 ) )],
		Headlight = new( 76, 21, 39.5f ),
		Exhaust = new( new( -66.3f, -16.9f, 18.1f ), Vector3.Backward )
	};

	/// <summary>With two benches along the sides under its canvas.</summary>
	static VehicleDefinition Gaz69 => new()
	{
		Name = "jeep_gaz69",
		Title = "GAZ-69",
		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/vc_soviet_military_jeep_a.mdl",
			Pieces = [.. Parts( "vc_soviet_military_jeep_a", ["_base", "_rubber"], canvas: "_awning" ), new( $"{VehicleModels}/vc_soviet_military_jeep_a_glass_2.mdl", Solid: false )],
			Mass = 1525,
			Health = 1300,
			Wreck = Charred( "vc_soviet_military_jeep_a_base" ),
			Clearance = 12,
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
		WheelPower = 0.7f,
		// Its best is at 3600, but the 56 miles per hour that it can go take this much.
		MaxRpm = 3900,
		ShiftRpm = 3400,
		Gears = [3.115f, 1.772f, 1],
		LowRange = 2.42f,
		AxleRatio = 5.125f * 1.15f,
		TyreRadius = 14.2f,
		TopSpeed = 56,
		ReverseSpeed = 14,
		TurningCircle = 39,
		Braking = 0.6f,
		DragArea = 2,
		WheelMass = 30,
		Driver = Seat.On( -10, 16.1f, 29.5f, 22.5f, 27 ),
		Passengers = [Seat.On( -10, -16.3f, 29.5f, 22.5f, 27 ), Seat.On( -34, 15.5f, 31, 24.2f, 18, -90 ), Seat.On( -46, -15.5f, 31, 24.2f, 18, 90 ),
			Seat.On( -59, 15.5f, 31, 24.2f, 18, -90 ), Seat.On( -70, -15.5f, 31, 24.2f, 18, 90 )],
		Headlight = new( 57, 20, 33 ),
		Exhaust = new( new( -33.2f, -29.8f, 14.5f ), new( -0.62f, -0.78f, 0 ) )
	};

	/// <summary>The other body for it, with a seat across the back. This one is open.</summary>
	static VehicleDefinition Gaz69A => Gaz69 with
	{
		Name = "jeep_gaz69a",
		Title = "GAZ-69A",
		Shape = Gaz69.Shape with
		{
			Path = $"{VehicleModels}/drivable/vc_soviet_military_jeep_b.mdl",
			Pieces = Parts( "vc_soviet_military_jeep_b", ["_base", "_rubber"], 1 ),
			Mass = 1535,
			Wreck = Charred( "vc_soviet_military_jeep_b_base" )
		},
		IsOpen = true,
		Driver = Seat.On( -10, 16.1f, 33.7f, 22.5f, 27 ),
		Passengers = [Seat.On( -10, -16.3f, 33.7f, 22.5f, 27 ), .. Seat.Rows( 1, 0, Seat.On( -39, 12.5f, 33.7f, 22.5f, 21 ) )]
	};

	/// <summary>The taxi, which has its engine in the back.</summary>
	static VehicleDefinition Renault4Cv => new()
	{
		Name = "car_renault_4cv",
		Title = "Renault 4CV Taxi",
		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/car_type_6.mdl",
			Pieces = Parts( "car_type_6", ["", "_rubber"], 6, "_glass" ),
			// The taxi's blue is in its texture. The game has it in white too, which takes on any colour.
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
		// The model has no pipe, so this is under the bumper, where its engine is.
		Exhaust = new( new( -80, 17, 12 ), Vector3.Backward )
	};

	/// <summary>
	/// The first Transit, with the 1.7 liter V4. Nothing found has the ratios of its gears, so they are the ones of Ford's Corsair, a car with that engine.
	/// Its top speed is in the middle of what a road test and a catalog say.
	/// </summary>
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
		// It has none either.
		Exhaust = new( new( -98, 25, 13 ), Vector3.Backward )
	};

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

	const string JeepRadio = "models/props_military/radio_communications_mrc108_jeep.mdl";

	/// <summary>
	/// The M38 with the radios of an AN/MRC-108 on a pallet in the back, and their masts, where the game puts them. The real set was made in 1965 for
	/// the air force's forward air controllers and went into the M151A1. Nothing found gives its weight, so the 150 kg of it are an estimate.
	/// </summary>
	static VehicleDefinition M38Radio => M38 with
	{
		Name = "jeep_m38_radio",
		Title = "M38 Jeep with Radio",
		Shape = M38.Shape with
		{
			Path = $"{VehicleModels}/drivable/military_jeep_m38_radio.mdl",
			Pieces = [.. M38.Shape.Pieces, new( JeepRadio, At: new( -49, -2.06f, 42.92f ) )],
			Mass = 1397,
			Wreck = [.. M38.Shape.Wreck, new( JeepRadio, new( -49, 0, 42.92f ), Charred: true )]
		},
		MassCenter = new( -6, 0, 29 )
	};

	/// <summary>The M38 with its canvas top up. Its manual has no weight for the top and its bows, so their 20 kg are an estimate.</summary>
	static VehicleDefinition M38Top => M38 with
	{
		Name = "jeep_m38_top",
		Title = "M38 Jeep with Top",
		Shape = M38.Shape with
		{
			Path = $"{VehicleModels}/drivable/military_jeep_m38_top.mdl",
			// The body with the bows that hold the top.
			Pieces = [new( $"{Jeep}_awning_a.mdl" ), new( $"{Jeep}_rubber.mdl" ), new( $"{Jeep}_glass.mdl", Solid: false ), new( $"{Jeep}_awning_b.mdl", Solid: false )],
			Mass = 1267
		},
		MassCenter = new( 0, 0, 27 ),
		IsOpen = false
	};

	/// <summary>
	/// The M38 made into a front-line ambulance, with a frame for two litters behind the seats and a canvas with red crosses over them. The army's own
	/// such jeep, the M170, weighs 298 lb more than the M38A1 that it is made from, but its body is longer too. The 50 kg here are an estimate.
	/// The wounded lie on the litters, so nobody rides there.
	/// </summary>
	static VehicleDefinition M38Litter => M38 with
	{
		Name = "jeep_m38_litter",
		Title = "M38 Litter Jeep",
		Shape = M38.Shape with
		{
			Path = $"{VehicleModels}/drivable/military_jeep_m38_litter.mdl",
			// The second has the tyres too.
			Pieces = [new( $"{Jeep}_cross_a.mdl" ), new( $"{Jeep}_cross_b.mdl" ), new( $"{Jeep}_glass.mdl", Solid: false ), new( $"{Jeep}_cross_c.mdl", Solid: false )],
			Mass = 1297
		},
		MassCenter = new( -3, 0, 28 ),
		IsOpen = false
	};

	/// <summary>The GAZ-69A with its canvas top up. It was made with that top, so it weighs what the open one does. Those in front sit lower under it.</summary>
	static VehicleDefinition Gaz69ATop => Gaz69A with
	{
		Name = "jeep_gaz69a_top",
		Title = "GAZ-69A with Top",
		Shape = Gaz69A.Shape with
		{
			Path = $"{VehicleModels}/drivable/vc_soviet_military_jeep_b_top.mdl",
			Pieces = Parts( "vc_soviet_military_jeep_b", ["_base", "_rubber"], 2, canvas: "_awning" )
		},
		IsOpen = false,
		Driver = Seat.On( -10, 16.1f, 32.5f, 22.5f, 27 ),
		Passengers = [Seat.On( -10, -16.3f, 32.5f, 22.5f, 27 ), .. Seat.Rows( 1, 0, Seat.On( -39, 12.5f, 33.7f, 22.5f, 21 ) )]
	};

	/// <summary>
	/// The three-wheeled minibus that the game calls Bro 660: a Lambretta Lambro 550, the xe lam of Saigon. Its weight (390 kg), 198 cc engine, four gears and one
	/// back and top speed (62 km/h) are from lambretta.com and thelambro.com. What power it has, the ratios of its gears and its turning circle are estimates.
	/// Its handlebars turn the one wheel at the front. For the Sandbox game that is two wheels in the same place, of which one is seen. It leans on its rear
	/// ones alone, so it falls over sooner than a car.
	/// </summary>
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
		// Its engine is under the driver.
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
		// In the middle of the bench, as they had it.
		Driver = Seat.On( 1, 0, 33.9f, 13 ),
		// Along both sides of the back, facing each other.
		Passengers = [.. Seat.Rows( 4, 17.5f, Seat.On( -21.5f, 16.5f, 38.2f, 23.4f, 24, -90 ) )],
		Headlight = new( 38, 17.7f, 28.5f ),
		Exhaust = new( new( -16, 0.2f, 14 ), new( -1, 0, -0.1f ) )
	};

	/// <summary>
	/// A forklift that runs on gas, with room for one. The game doesn't say whose it is, and it isn't quite like any, so all of its figures are what one of its
	/// size had: about 4 t with its counterweight, some 50 horsepower, 11 miles per hour and forks that go up 82 in. Its small wheels at the back steer, and the
	/// ones at the front pull. Its driver raises and lowers the forks, and what stands on them goes along.
	/// </summary>
	static VehicleDefinition Forklift => new()
	{
		Name = "forklift",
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
				// The rails that slide in the outer ones, what joins them at the top, and the rod that pushes them up with the wheels of the chain on it.
				Mast = [new( new Vector3( 38.7f, 8.4f, 19.8f ), new Vector3( 46.4f, 12.5f, 95.4f ) ), new( new Vector3( 38.7f, -12.5f, 19.8f ), new Vector3( 46.4f, -8.4f, 95.4f ) ),
					new( new Vector3( 39.6f, -8.8f, 91.6f ), new Vector3( 45.6f, 8.8f, 94.4f ) ), new( new Vector3( 41, -6.8f, 66.5f ), new Vector3( 45.7f, 6.8f, 81.1f ) )],
				Most = 82,
				Solids = [new( new Vector3( 50, 16.8f, 5.6f ), new Vector3( 100.9f, 22.2f, 8 ) ), new( new Vector3( 50, -22.2f, 5.6f ), new Vector3( 100.9f, -16.8f, 8 ) ),
					new( new Vector3( 46.8f, -24.6f, 8 ), new Vector3( 51, 24.6f, 53.8f ) )]
			},
			SteeringWheel = new( 18.2f, 0, 56.4f ),
			SteeringColumn = new( 0.42f, 0, -0.91f ),
			SteeringWheelRadius = 6.6f
		},
		// Its engine and counterweight are at the back.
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
