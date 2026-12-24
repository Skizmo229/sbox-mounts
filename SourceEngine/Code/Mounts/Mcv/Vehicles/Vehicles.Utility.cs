using Source1.Mcv;
using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

/// <summary>The utility vehicles: the M38 jeep, the UAZ-469 and the GAZ-69, each in all of its versions.</summary>
/// <remarks>
/// Their real figures are from reprints of handbooks and from road tests. Those say nothing about drag and where the weight is, and about
/// brakes only how soon a full load stops. So those three are what such a vehicle would have when it is empty. The M38's are from the
/// army's manual for it.
/// </remarks>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>What the names of all the M38's model files start with.</summary>
	const string JeepFiles = $"{VehicleModels}/military_jeep_m38";

	/// <summary>The M38, a jeep. It has a wheel for its driver to hold and a seat next to the driver.</summary>
	/// <remarks>
	/// <para>From the army's manual for it, TM 9-8012: its weight, engine, gears, speeds and turning circle.</para>
	/// <para>Not in the manual, but what such a jeep would have: how it brakes, its drag and where its weight is.</para>
	/// </remarks>
	static VehicleDefinition M38 => new()
	{
		Name = "jeep_m38",
		Title = "M38 Jeep",

		Shape = new()
		{
			Path = "models/props_vehicles/drivable/military_jeep_m38.mdl",
			// Shots go through the glass.
			Pieces = [new( $"{JeepFiles}_default.mdl" ), new( $"{JeepFiles}_rubber.mdl" ), new( $"{JeepFiles}_glass.mdl", Solid: false )],
			Offset = new( 0, -2.06f, 0 ),

			Mass = 1247,
			// The game's jeeps can't be blown up. Of the game's cars that can, the one of this size takes this much damage, and the bigger
			// ones 1800.
			Health = 1300,

			// The burnt body, windshield, hood, spare wheel, back of a seat and lamp. The game only has these lying around, so each is
			// placed where the same part of the whole jeep is.
			Wreck =
			[
				new( $"{JeepFiles}_gib1.mdl" ),
				new( $"{JeepFiles}_gib2.mdl", new( 7.4f, 2.1f, 58.6f ) ),
				new( $"{JeepFiles}_gib3.mdl", new( 37.7f, 2.1f, 46.1f ) ),
				new( $"{JeepFiles}_gib4.mdl", new( -79.1f, -11.1f, 42.1f ) ),
				new( $"{JeepFiles}_gib5.mdl", new( -29.8f, -14.5f, 45.2f ) ),
				new( $"{JeepFiles}_gib6.mdl", new( 43.8f, 27.7f, 43.4f ) )
			],

			Clearance = 12,
			FrontWheel = new( 43.64f, 30.39f, 16.31f ),
			RearWheel = new( -48.5f, 30.39f, 16.44f ),
			WheelRadius = 16.3f,
			WheelWidth = 7.2f,

			SteeringWheel = new( -7.12f, 12.65f, 52.33f ),
			SteeringColumn = new( 0.766f, 0, -0.643f ),
			SteeringWheelRadius = 10.1f
		},

		MassCenter = new( 0, 0, 26 ),
		Horsepower = 60,
		MaxRpm = 4000,
		ShiftRpm = 3600,
		Gears = [2.798f, 1.551f, 1],
		LowRange = 2.43f,
		AxleRatio = 5.38f,
		TyreRadius = 15,

		TopSpeed = 60,
		ReverseSpeed = 16,
		// The manual says 19 feet across. That is half of what the manual of the next jeep says, and half of what these wheels can do. So
		// this is twice as much.
		TurningCircle = 38,
		Braking = 0.6f,
		DragArea = 1.9f,

		IsOpen = true,
		Driver = new( new( -21.6f, 12.65f, 39.9f ), new( 4.8f, 12.65f, 28 ) ),
		Passengers = [new( new( -21.6f, -13.4f, 39.9f ), new( 2, -13.4f, 28 ) )],

		Headlight = new( 57.5f, 16.85f, 41.5f ),
		Exhaust = new( new( -76.3f, -9.5f, 17.4f ), new( -0.87f, 0, -0.5f ) )
	};

	/// <summary>
	/// The shape of an M38 that carries a gun: the body that the game has for the jeep with the recoilless rifle. Its windshield lies on
	/// the hood. Over a windshield that stands up, a gun behind it couldn't hit anything on level ground ahead.
	/// </summary>
	static VehicleShape GunJeep => M38.Shape with { Pieces = [new( $"{JeepFiles}_m40.mdl" ), new( $"{JeepFiles}_rubber.mdl" )] };

	/// <summary>The .50 caliber machine gun where it is on the M38, in its fork on the jeep's post.</summary>
	static PlacedGun JeepGun => Browning50.On( -28.8f, -1.65f, 71.6f );

	/// <summary>The M38 with a .50 caliber machine gun on a post behind the seats. Its gunner stands in the back.</summary>
	/// <remarks>
	/// <para>The real mount, the M31, goes from 25 degrees down to 85 up. This one stops where the gunner can't hold the gun any
	/// more.</para>
	/// <para>Estimates: what the gun and its post weigh, and how many rounds go along.</para>
	/// </remarks>
	static VehicleDefinition M38Browning => M38 with
	{
		Name = "jeep_m38_m2",
		Title = "M38 Jeep with .50 Cal",

		Shape = GunJeep with
		{
			Path = $"{VehicleModels}/drivable/military_jeep_m38_m2.mdl",
			Mass = 1335,

			// The recoilless rifle, its mounting and what holds its barrel while driving.
			Omitted =
			[
				new( new Vector3( -100, -8, 56 ), new Vector3( 42, 11, 80.5f ) ),
				new( new Vector3( -66, -5, 49.5f ), new Vector3( -57, 4, 66 ) ),
				new( new Vector3( -60, -6, 41 ), new Vector3( -26.9f, 5, 56.5f ) ),
				new( new Vector3( -36, -3, 29 ), new Vector3( -22.9f, 2, 43 ) ),
				new( new Vector3( -73, -29, 29 ), new Vector3( -54, 28, 46.5f ) )
			],

			Mounts =
			[
				new()
				{
					Path = $"{VehicleModels}/drivable/military_jeep_m38_m2_gun.mdl",
					Piece = new( $"{JeepFiles}_machinegun.mdl" ) { Without = OldBrowningMaterial },
					Added = [JeepGun.Tilting()],
					AddedTurning = [JeepGun.Turning()],
					Axis = new( -28.8f, -1.65f, 74 ),
					Trunnion = JeepGun.Place,
					Muzzle = JeepGun.Muzzle,
					Tilting =
					[
						new( new Vector3( -52, -8, 72.9f ), new Vector3( 15, 2, 81 ) ),
						new( new Vector3( -43, -3, 71 ), new Vector3( -39, 0, 73.5f ) )
					],
					Turning = [new( new Vector3( -34, -3.2f, 59 ), new Vector3( -30, 0, 62 ) )],
					Strut = new( new Vector3( -42.2f, -2.3f, 60.7f ), new Vector3( -32.5f, -0.9f, 73.2f ) ),
					LeftHand = JeepGun.LeftHand,
					RightHand = JeepGun.RightHand,
					Ejector = JeepGun.Ejector
				}
			]
		},

		MassCenter = new( -2, 0, 28 ),

		Mounts =
		[
			new()
			{
				Pitch = new( -25, 60 ),
				Yaw = new( -90, 90 ),
				Gunner = Seat.InHatch( -65, -1.65f, 29.3f ),
				ArmLength = 15,
				Floor = new( new Vector3( -66, -15, 29 ), new Vector3( -46, 15, 29.5f ) ),
				Main = Browning( 500 )
			}
		]
	};

	/// <summary>The 106 mm recoilless rifle where it is on the M38, on the mounting that the jeep's model has for its own rifle.</summary>
	static PlacedGun JeepRifle => Recoilless106.On( -64.25f, -0.55f, 65.04f );

	/// <summary>
	/// The M38 with the 106 mm recoilless rifle, as the game has it. The real jeeps that carried it were the M38A1C and, with room for six
	/// shells, the M151A1C.
	/// </summary>
	/// <remarks>
	/// <para>The real rifle: on its own mounting it goes from 17 degrees down to 27 up over a leg of that mounting, and all the way round.
	/// Its shells leave it at 503 meters per second, and it fires five a minute at most. The rifle and the mounting weigh 203 kg.</para>
	/// <para>Estimates: how fast it turns, the magazines of its spotting rifle, and what a shell does to a tank, which is as much as a
	/// shell of the T-55 does.</para>
	/// </remarks>
	static VehicleDefinition M38Recoilless => M38 with
	{
		Name = "jeep_m38_m40",
		Title = "M38 Jeep with M40",

		Shape = GunJeep with
		{
			Path = $"{VehicleModels}/drivable/military_jeep_m38_m40.mdl",
			Mass = 1450,
			// The rifle and the wheel that points it up and down. The mounting stays in the body.
			Omitted =
			[
				new( new Vector3( -101, -8.2f, 64.1f ), new Vector3( 42.5f, 11, 81 ) ),
				new( new Vector3( -70, 1.4f, 58.9f ), new Vector3( -58.9f, 6.7f, 69.5f ) )
			],

			Mounts =
			[
				new()
				{
					Path = $"{VehicleModels}/drivable/military_jeep_m38_m40_gun.mdl",
					Added = [JeepRifle.Tilting()],
					Axis = new( -55, -0.55f, 56 ),
					Trunnion = JeepRifle.Place,
					Muzzle = JeepRifle.Muzzle,
					BesideMuzzle = new( -31, -0.55f, 73.6f ),
					Tilting = [new( new Vector3( -100, -8, 64.2f ), new Vector3( 42, 11, 80.5f ) )],
					// The wheels that turn the rifle, and the arm that it is on. The drum under those stands still.
					Turning =
					[
						new( new Vector3( -70, -7, 56 ), new Vector3( -49, 8, 70 ) ),
						new( new Vector3( -66, -5, 49.7f ), new Vector3( -57.5f, 3, 66 ) )
					],
					LeftHand = JeepRifle.LeftHand,
					RightHand = JeepRifle.RightHand
				}
			]
		},

		MassCenter = new( -8, 0, 31 ),

		Mounts =
		[
			new()
			{
				TurnSpeed = 30,
				TiltSpeed = 12,
				Pitch = new( -17, 27 ),
				// Pointing ahead, the rifle has to stay above the hood and the steering wheel.
				FrontYaw = 40,
				FrontPitch = -6.5f,
				Gunner = Seat.InHatch( -60, 16, 29.3f ),
				Sight = new( -54, 5.2f, 77.3f ),
				Zoom = 3,
				Main = new( "106 mm recoilless rifle", "Weapon_Turrets_M40RR.Single", "vietnam_turrets_muzzleflash_recoilless" )
				{
					LoadSound = "Weapon_Foley_Turrets_M40RR.Cycle",
					Capacity = 6, LoadTime = 12,
					Damage = 250, BlastRadius = 384, ShellSpeed = 503, ShellsFall = false, Piercing = 1400,
					ShellModel = "models/weapons/shells/m40rr_shell.mdl", BlastFamily = "rpgrocket"
				},
				Beside = new( ".50 cal spotting rifle", "Weapon_Turrets_M2Browning.Single", "vietnam_turrets_muzzleflash_dshk" )
				{
					Capacity = 60, Load = 10, LoadTime = 3, FireRate = 3,
					Damage = 55, Spread = 0.0005f
				}
			}
		]
	};

	/// <summary>The radios of an AN/MRC-108 on their pallet, with their masts.</summary>
	const string JeepRadioModel = "models/props_military/radio_communications_mrc108_jeep.mdl";

	/// <summary>The M38 with the radios of an AN/MRC-108 on a pallet in the back, and their masts, where the game puts them.</summary>
	/// <remarks>
	/// The real set was made in 1965 for the air force's forward air controllers and went into the M151A1. Nothing found gives its weight,
	/// so its 150 kg are an estimate.
	/// </remarks>
	static VehicleDefinition M38Radio => M38 with
	{
		Name = "jeep_m38_radio",
		Title = "M38 Jeep with Radio",
		Shape = M38.Shape with
		{
			Path = $"{VehicleModels}/drivable/military_jeep_m38_radio.mdl",
			Pieces = [.. M38.Shape.Pieces, new( JeepRadioModel, At: new( -49, -2.06f, 42.92f ) )],
			Mass = 1397,
			Wreck = [.. M38.Shape.Wreck, new( JeepRadioModel, new( -49, 0, 42.92f ), Charred: true )]
		},
		MassCenter = new( -6, 0, 29 )
	};

	/// <summary>
	/// The M38 with its canvas top up. The M38's manual has no weight for the top and its bows, so their 20 kg are an estimate.
	/// </summary>
	static VehicleDefinition M38Top => M38 with
	{
		Name = "jeep_m38_top",
		Title = "M38 Jeep with Top",

		Shape = M38.Shape with
		{
			Path = $"{VehicleModels}/drivable/military_jeep_m38_top.mdl",
			// The first piece is the body with the bows that hold the top.
			Pieces =
			[
				new( $"{JeepFiles}_awning_a.mdl" ),
				new( $"{JeepFiles}_rubber.mdl" ),
				new( $"{JeepFiles}_glass.mdl", Solid: false ),
				new( $"{JeepFiles}_awning_b.mdl", Solid: false )
			],
			Mass = 1267
		},

		MassCenter = new( 0, 0, 27 ),
		IsOpen = false
	};

	/// <summary>
	/// The M38 made into a front-line ambulance, with a frame for two litters behind the seats and a canvas with red crosses over them. The
	/// wounded lie on the litters, so nobody rides there.
	/// </summary>
	/// <remarks>
	/// The army's own such jeep, the M170, weighs 298 lb more than the M38A1 that it is made from, but its body is longer too. The 50 kg
	/// here are an estimate.
	/// </remarks>
	static VehicleDefinition M38Litter => M38 with
	{
		Name = "jeep_m38_litter",
		Title = "M38 Litter Jeep",

		Shape = M38.Shape with
		{
			Path = $"{VehicleModels}/drivable/military_jeep_m38_litter.mdl",
			// The second piece has the tires too.
			Pieces =
			[
				new( $"{JeepFiles}_cross_a.mdl" ),
				new( $"{JeepFiles}_cross_b.mdl" ),
				new( $"{JeepFiles}_glass.mdl", Solid: false ),
				new( $"{JeepFiles}_cross_c.mdl", Solid: false )
			],
			Mass = 1297
		},

		MassCenter = new( -3, 0, 28 ),
		IsOpen = false
	};

	/// <summary>The UAZ-469, a jeep. This is the one with gears in its wheel hubs, which is what makes it stand so high.</summary>
	/// <remarks>Its figures are from the sources named at the top of this file.</remarks>
	static VehicleDefinition Uaz469 => new()
	{
		Name = "jeep_uaz469",
		Title = "UAZ-469",

		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/military_uaz469.mdl",
			// The rear window is the only one that its own pose doesn't put in its place, so it is turned here.
			Pieces =
			[
				.. Parts( "military_uaz469", ["_base", "_rubber", "_roof"], 8 )
					.Select( piece => piece.Path.EndsWith( "_glass_2.mdl" ) ? piece with { Yaw = 90 } : piece )
			],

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

		// Players sit as high as real people do who have a smaller head and no helmet. So under a low roof they have to sink into the
		// seats, here and in the other vehicles that have one.
		Driver = Seat.On( 4.5f, 13.7f, 36.5f, 23.7f ),
		Passengers = [Seat.On( 4.5f, -14.5f, 36.5f, 23.7f ), .. Seat.Rows( 1, 0, Seat.On( -28.5f, 14, 36.5f, 23.7f, 24 ) )],

		Headlight = new( 76, 21, 39.5f ),
		Exhaust = new( new( -66.3f, -16.9f, 18.1f ), Vector3.Backward )
	};

	/// <summary>The GAZ-69, a jeep with two benches along the sides under its canvas.</summary>
	/// <remarks>Its figures are from the sources named at the top of this file.</remarks>
	static VehicleDefinition Gaz69 => new()
	{
		Name = "jeep_gaz69",
		Title = "GAZ-69",

		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/vc_soviet_military_jeep_a.mdl",
			Pieces =
			[
				.. Parts( "vc_soviet_military_jeep_a", ["_base", "_rubber"], canvas: "_awning" ),
				new( $"{VehicleModels}/vc_soviet_military_jeep_a_glass_2.mdl", Solid: false )
			],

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
		// The engine has its most power at 3600, but the 56 miles per hour that the jeep can go take this much.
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
			Path = $"{VehicleModels}/drivable/vc_soviet_military_jeep_b.mdl",
			Pieces = Parts( "vc_soviet_military_jeep_b", ["_base", "_rubber"], 1 ),
			Mass = 1535,
			Wreck = Charred( "vc_soviet_military_jeep_b_base" )
		},
		IsOpen = true,
		Driver = Seat.On( -10, 16.1f, 33.7f, 22.5f, 27 ),
		Passengers = [Seat.On( -10, -16.3f, 33.7f, 22.5f, 27 ), .. Seat.Rows( 1, 0, Seat.On( -39, 12.5f, 33.7f, 22.5f, 21 ) )]
	};

	/// <summary>
	/// The GAZ-69A with its canvas top up. The real one was made with that top, so this weighs what the open one does. Those in front sit
	/// lower under the top.
	/// </summary>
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
}
