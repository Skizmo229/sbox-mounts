using Source1.Mcv;
using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

/// <summary>The trucks, the bus and the armored one. Their figures come from the same kinds of sources as the jeeps' do.</summary>
public sealed partial class MilitaryConflictVietnam
{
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
		// Not in any of the sources. It is what its speed in top gear takes.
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
		// The model has no pipe. This is under the side of its bed, between the cab and the mudguard.
		Exhaust = new( new( -4, 34, 27 ), new( -0.3f, 0.95f, -0.1f ) )
	};

	/// <summary>
	/// Its cab is the one that the British AEC Mercury had. What that weighs with a tank, and how tight it turns, isn't in any of the sources, so those are
	/// estimates. Its tank is empty.
	/// </summary>
	static VehicleDefinition Tanker => new()
	{
		Name = "truck_tanker",
		Title = "Tanker Truck",
		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/civil_truck_tanker.mdl",
			Pieces = [.. Parts( "civil_truck_base", [""], 6 ), new( $"{VehicleModels}/civil_truck_back_b.mdl" )],
			// The cab. The game leaves what is behind it as it is.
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

	/// <summary>
	/// It isn't a real one. Its figures are those of a Leyland Worldmaster, which has its size, with the middle one of the axles that Leyland had for such
	/// a bus. The turning circle is an estimate.
	/// </summary>
	static VehicleDefinition Bus => new()
	{
		Name = "bus",
		Title = "City Bus",
		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/urban_bus.mdl",
			Pieces = Parts( "urban_bus", ["_base", "_rubber"], 5 ),
			// Its texture doesn't mark the paint. The cream one that the game has too is the lightest, and keeps a darker stripe in any colour. The second is
			// the lid on the roof.
			Paint = new( "bus_base_01" )
			{
				Repainted = "bus_base_03", Own = new Color32( 74, 130, 104 ), Base = new Color32( 219, 196, 129 ),
				Panels = [(new( 0, 0.405f, 1, 1 ), 60), (new( 0.805f, 0.83f, 0.9f, 0.89f ), 20)],
				// The bars of its grille. The board with where it goes is painted on the panel over the windshield, and takes the colour with that.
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
			Seat.On( 143, -43, 60, 41.8f, 24, 90 ), Seat.On( 161, -43, 60, 41.8f, 24, 90 ),
			.. new[] { 98f, 53, 6, -36, -143, -181 }.SelectMany( x => new[] { 41.5f, 23.5f }.Select( y => Seat.On( x, y, 63.1f, 41.8f, 27 ) ) ),
			.. new[] { 53f, 6, -143, -181 }.SelectMany( x => new[] { -41.5f, -23.5f }.Select( y => Seat.On( x, y, 63.1f, 41.8f, 27 ) ) ),
			.. Seat.Rows( 2, 18, Seat.On( -86, 38, 60.5f, 41.8f, 24, -90 ) )
		],
		Headlight = new( 208, 38, 52.3f ),
		Exhaust = new( new( -202.6f, 26.2f, 22.4f ), new( -1, 0, 0.07f ) ),
		IsDiesel = true
	};

	/// <summary>Without its canvas, as the game has it too, so that whoever rides in the back can see out.</summary>
	static VehicleDefinition M35A2 => new()
	{
		Name = "truck_m35a2",
		Title = "M35A2 Cargo Truck",
		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/military_truck_m35a2.mdl",
			Pieces = [.. Parts( "military_m35a2", ["_chassis", "_cab", "_body_noawning", "_rubber"] ), new( $"{VehicleModels}/military_truck_m35a2_glass.mdl", Solid: false )],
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
		// The stack bends away from the cab at the top.
		Exhaust = new( new( 70.1f, -40.7f, 107 ), Vector3.Right ),
		IsDiesel = true
	};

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

	/// <summary>With the engine and gears of the later ones, from 1961 on.</summary>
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
	/// The BTR-152V, which is built on the truck before the ZiL-157. Its armor stops rifles at any range, but a machine gun can wear it down here.
	/// Its own machine gun goes from 6 degrees down to 24 up and 45 to either side, and has 1250 rounds. It does as much harm as the game's PK.
	/// </summary>
	static VehicleDefinition Btr152 => new()
	{
		Name = "apc_btr152",
		Title = "BTR-152",
		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/vc_soviet_apc.mdl",
			Pieces = Parts( "vc_soviet_apc", ["_base", "_rubber"] ),
			Offset = new( 0, 0, -1.5f ),
			Mass = 7050,
			// The game's can't be destroyed, so these are ours.
			Health = 2500,
			BulletDamage = 0.1f,
			Wreck = Charred( "vc_soviet_apc_base" ),
			Clearance = 15,
			FrontWheel = new( 100.1f, 32.5f, 19.5f ),
			RearWheel = new( -56.25f, 32.5f, 20.05f ),
			Tandem = 48.7f,
			WheelRadius = 19.75f,
			WheelWidth = 12.3f,
			Mounts =
			[
				new()
				{
					Path = $"{VehicleModels}/drivable/vc_soviet_apc_gun.mdl",
					Axis = new( 21.4f, -0.5f, 80 ),
					Trunnion = new( 23, 1.25f, 82.9f ),
					Muzzle = new( 56.5f, 1.25f, 86.85f ),
					Tilting = [new( new Vector3( 12.5f, -2, 81.7f ), new Vector3( 57, 12.3f, 90 ) )],
					Turning = [new( new Vector3( 20, -2, 79.9f ), new Vector3( 23, 1, 82.3f ) )],
					LeftHand = new( 13.1f, 3.3f, 85.4f ),
					RightHand = new( 13.1f, -0.75f, 85.4f ),
					Ejector = new( 25, -0.5f, 85 )
				}
			],
			SteeringWheel = new( 46.75f, 20.43f, 54.74f ),
			SteeringColumn = new( 0.818f, -0.042f, -0.574f ),
			SteeringWheelRadius = 7.49f
		},
		MassCenter = new( 9, 0, 36 ),
		Horsepower = 110,
		WheelPower = 0.75f,
		MaxRpm = 3000,
		Cylinders = 6,
		ShiftRpm = 2800,
		Gears = [6.24f, 3.32f, 1.898f, 1, 0.81f],
		LowRange = 2.44f / 1.24f,
		AxleRatio = 7.6f * 1.24f,
		TyreRadius = 19.9f,
		TopSpeed = 40,
		ReverseSpeed = 6,
		TurningCircle = 72,
		Braking = 0.55f,
		DragArea = 4,
		WheelMass = 115,
		Driver = Seat.On( 33.5f, 21, 38.5f, 25.4f ),
		Mounts =
		[
			new()
			{
				Pitch = new( -6, 24 ),
				Yaw = new( -45, 45 ),
				Gunner = Seat.InHatch( -2, 1.25f, 36.5f ),
				Main = new( "7.62 mm machine gun", "Weapon_PK.Single", "vietnam_turrets_muzzleflash_dshk" )
				{
					Casings = "vietnam_weaponeffect_shelleject_side_mg_m60", Capacity = 1250, Load = 250, LoadTime = 8, Damage = 45, Spread = 0.0025f
				}
			}
		],
		Passengers = [Seat.On( 33.5f, -21.5f, 38.5f, 25.4f ), .. Seat.Rows( 4, 19.5f, Seat.On( -26.5f, 19.5f, 46.6f, 36.5f, 18, -90 ) )],
		Headlight = new( 107, 31.5f, 53 ),
		// The end of its muffler, under the hull.
		Exhaust = new( new( -34.9f, -11.8f, 26.6f ), Vector3.Backward )
	};

	/// <summary>
	/// With its bows and canvas over the back. The army gives about 60 lb for such a cover on a trailer, and 80 lb for a long 5-ton truck's. With the
	/// bows, the 60 kg here are an estimate.
	/// </summary>
	static VehicleDefinition M35A2Covered => M35A2 with
	{
		Name = "truck_m35a2_covered",
		Title = "M35A2 Cargo Truck with Cover",
		Shape = M35A2.Shape with
		{
			Path = $"{VehicleModels}/drivable/military_truck_m35a2_covered.mdl",
			Pieces = [.. Parts( "military_m35a2", ["_chassis", "_cab", "_body", "_rubber"], canvas: "_awning" ), new( $"{VehicleModels}/military_truck_m35a2_glass.mdl", Solid: false )],
			Mass = 5970
		},
		MassCenter = new( 7, 0, 38 )
	};

	/// <summary>
	/// The tanker's truck with a box on it instead. What the box weighs and how much more air it pushes, it being taller than the cab, are estimates,
	/// as the rest of this truck's weight is. It is empty.
	/// </summary>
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

	/// <summary>
	/// A missile of the S-125 weighs 953 kg. The game has one on a frame that takes the place of the bed, to load the launchers with. What the frame
	/// weighs is an estimate: 500 kg more than the bed. The missile is on the right, and only those in the cab ride along.
	/// </summary>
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

	/// <summary>
	/// The same frame and missile on the ZiL-157, which is what the real loaders were, the PR-14A. They carried two missiles; the game's has one.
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

	/// <summary>With boards along its bed, poles on its cab and branches over it, as the game has one. They weigh 250 kg, an estimate.</summary>
	static VehicleDefinition Zil157Camouflaged => Zil157 with
	{
		Name = "truck_zil157_camo",
		Title = "ZiL-157 Camouflaged",
		Shape = Zil157.Shape with
		{
			Path = $"{VehicleModels}/drivable/vc_soviet_military_big_truck_camo.mdl",
			Pieces = Parts( "vc_soviet_military_big_truck", ["_base", "_rubber", "_accessory"], 3 ),
			Mass = 5790
		},
		MassCenter = new( 12, 0, 35.5f )
	};

	/// <summary>
	/// The BTR-152 with a canvas over its troops. The machine gun's place is under it, so the gun stays as it is. The canvas is an estimate of 30 kg.
	/// </summary>
	static VehicleDefinition Btr152Covered => Btr152 with
	{
		Name = "apc_btr152_covered",
		Title = "BTR-152 with Canvas",
		Shape = Btr152.Shape with
		{
			Path = $"{VehicleModels}/drivable/vc_soviet_apc_covered.mdl",
			Pieces = Parts( "vc_soviet_apc", ["_base", "_rubber"], canvas: "_accessory2" ),
			Mass = 7080,
			Mounts = []
		},
		MassCenter = new( 9, 0, 36 ),
		Mounts = []
	};

	/// <summary>The same canvas with branches all over it. Those are an estimate of 50 kg more.</summary>
	static VehicleDefinition Btr152Camouflaged => Btr152Covered with
	{
		Name = "apc_btr152_camo",
		Title = "BTR-152 Camouflaged",
		Shape = Btr152Covered.Shape with
		{
			Path = $"{VehicleModels}/drivable/vc_soviet_apc_camo.mdl",
			Pieces = Parts( "vc_soviet_apc", ["_base", "_rubber"], canvas: "_accessory1" ),
			Mass = 7130
		},
		MassCenter = new( 9, 0, 36.5f )
	};
}
