using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>
	/// The first M113, a tracked armored personnel carrier, with the gasoline engine. Its troops ride on the roof, as most did in Vietnam,
	/// or in the hold, which had room for eleven.
	/// </summary>
	/// <remarks>
	/// <para>Sources: AFV Database, with R. P. Hunnicutt's data (weight, power, speed, turning circle, elevation of the gun); Federation of
	/// American Scientists, with the army's data (20 mph in 12 seconds, and a stop from there in 40 ft); Wikipedia and the Federation of
	/// American Scientists (swims at 5.8 km/h, pushed by its tracks). The gun has 2000 rounds, 100 of them ready to fire, and the whole
	/// cupola turns with it.</para>
	/// <para>Estimates: the gears, which get it to 20 mph in the 12 seconds and up the 60% hill that the sources say it climbs, reverse
	/// speed, traverse speed by hand. How low it floats isn't in the sources either.</para>
	/// <para>Model: it has the shields that crews in Vietnam added, and no interior. It is a seventh bigger all round than the real one,
	/// and floats as deep as the real one would for its weight. The trim vane, which was put up at the front before it swam, isn't
	/// there.</para>
	/// </remarks>
	static VehicleDefinition M113 => new()
	{
		Name = "apc_m113",
		Title = "M113 APC",

		Shape = new()
		{
			Path = $"{DrivableModels}/military_m113.mdl",
			Pieces = ModelPieces( "military_m113", ["_body_part1"] ),
			Yaw = -90,
			Offset = new( 0, 0, 0.5f ),

			// Without the crew and what they carry.
			Mass = 9212,
			// Health and bullet damage are the BTR-152's.
			Health = 2500,
			BulletDamageScale = 0.1f,
			Wreck = GibWreck( "military_m113_body_gib", 10, format: "00" ),

			GroundClearance = 16,

			Tracks = new()
			{
				Path = $"{DrivableModels}/military_m113_tracks.mdl",
				Piece = new( $"{VehicleModels}/military_m113_wheel.mdl" ),
				RoadWheels = WheelRow( y: 51.8f, z: 15.1f, x: [64.95f, 34, 4.15f, -26.45f, -57.2f] ),
				RoadWheelRadius = 13.2f,
				Sprocket = new( 94.15f, 51.8f, 24.15f ),
				SprocketRadius = 12.95f,
				SprocketTeeth = 10,
				Idler = new( -84.65f, 51.8f, 25.35f ),
				IdlerRadius = 9.55f,
				BeltWidth = 17.4f
			},

			// The underside, out to the sides above the tracks. The tracks push it along in the water, so its nozzles are there.
			Hull = new()
			{
				Sections =
				[
					new( -103.2f, 25.5f, 51.8f, 80 ),
					new( -87.2f, 14.5f, 59.2f, 35.8f ),
					new( -71.2f, 10.2f, 59.2f, 25.8f ),
					new( -55.2f, 7.5f, 59.2f, 22.8f ),
					new( -39.2f, 7.5f, 59.2f, 21.8f ),
					new( -23.2f, 7.5f, 59.2f, 22.7f ),
					new( -7.2f, 7.5f, 59.2f, 22.7f ),
					new( 8.8f, 7.5f, 59.2f, 22.7f ),
					new( 24.8f, 7.5f, 59.2f, 22.7f ),
					new( 40.8f, 7.5f, 59.2f, 22.7f ),
					new( 56.8f, 7.5f, 59.2f, 22.8f ),
					new( 72.8f, 7.5f, 59.2f, 23.6f ),
					new( 88.8f, 8.9f, 59.2f, 31.7f ),
					new( 104.8f, 16.4f, 59.2f, 39.3f )
				],
				Nozzles = [new( -84, 51.8f, 20 ), new( -84, -51.8f, 20 )],
				Intake = new( 0, 0, 10 ),
				IsPlaningHull = false,
				ModelScale = 1.14f
			},

			Mounts =
			[
				new()
				{
					Path = $"{DrivableModels}/military_m113_gun.mdl",
					Piece = new( $"{VehicleModels}/military_m113_body_part2.mdl" ) { ExcludedMaterial = BuiltInBrowningMaterial },
					Pivot = new( 2.85f, 0, 85 ),
					Trunnion = new( 27.85f, 0, 107.6f ),
					Muzzle = M113CupolaBrowning.Muzzle,
					ElevatingPieces = [M113CupolaBrowning.GetTiltingPiece()],
					ElevatingParts = [Box( new( 16.5f, -8, 105.5f ), new( 94, 4, 117 ) )],
					TraversingParts = [Box( new( -31, -22, 80 ), new( 95, 22, 120 ) )],
					LeftHand = M113CupolaBrowning.LeftHand,
					RightHand = M113CupolaBrowning.RightHand,
					Ejector = M113CupolaBrowning.Ejector,
					// The shields, and the hatch that stands open behind them.
					Shields =
					[
						Box( new( 31.3f, -19, 88 ), new( 35.4f, 19, 115 ) ),
						Box( new( 15.7f, 15.1f, 88 ), new( 31.7f, 19, 115 ) ),
						Box( new( 15.7f, -19, 88 ), new( 31.7f, -15.1f, 115 ) ),
						Box( new( -20.3f, -13, 91.8f ), new( -14, 13, 117 ) )
					]
				}
			],

			SteeringWheel = new( 68, 34, 58 ),
			SteeringColumn = HiddenLeverColumn,
			SteeringWheelRadius = HiddenLeverRadius
		},

		MassCenter = new( 6, 0, 38 ),
		Horsepower = 215,
		// The fan, the gears and the turning sprockets took about half of the power.
		DrivetrainEfficiency = 0.45f,
		MaxRpm = 4000,
		ShiftRpm = 3800,
		Cylinders = 8,
		Gears = [5.3f, 2.8f, 1.6f, 1],
		StallTorqueRatio = 2.5f,
		AxleRatio = 5.68f,
		// A sprocket of ten teeth for links of 6 in.
		DriveWheelRadius = 9.55f,

		TopSpeedMph = 40,
		ReverseSpeedMph = 7,
		WaterSpeedMph = 3.6f,
		TurningCircleFeet = 26,
		Braking = 0.33f,
		RollingResistance = 0.029f,
		DragArea = 4.4f,

		// Tracks push water poorly: about a sixth of the power ends up doing that. To turn, one track pushes harder than the other.
		Jets = new()
		{
			EngineCount = 1,
			PumpFlow = 1.5f,
			PumpEfficiency = 0.16f,
			MaxDeflection = 30,
			AsternThrustFraction = 0.8f,
			DraftFeet = 3.2f,
			DriveFact = "pushed by its tracks"
		},

		RoofHeight = 92,
		// Through the periscopes ahead of the shut hatch.
		Driver = Seat.On( 46, 34, 41, 24 ) with { Periscope = new( 64, 34, 94 ) },
		Passengers =
		[
			Seat.OnRoof( 3, 51, 83.3f ),
			Seat.OnRoof( 3, -51, 83.3f ),
			Seat.OnRoof( -16, 51, 83.3f ),
			Seat.OnRoof( -44, -51, 83.3f ),
			Seat.OnRoof( -64, 51, 83.3f ),
			Seat.OnRoof( -65, -51, 83.3f ),
			Seat.OnRoof( -85, 51, 83.3f ),
			Seat.OnRoof( -86, -51, 83.3f )
		],
		HoldSeats = [.. Seat.Rows( 5, 19, Seat.On( -10, 40, 38, 21, yaw: -90 ) ), Seat.On( -20, 0, 38, 21, yaw: 180 )],
		// All of the ramp, which doesn't open.
		HoldHatch = Box( new( -112, -35, 30 ), new( -98, 35, 88 ) ),

		Mounts =
		[
			new()
			{
				TraverseSpeed = 75,
				PitchRange = new( -21, 58 ),
				Gunner = Seat.InHatch( 3, 0, 61 ),
				MainGun = BrowningMachineGun( 2000 )
			}
		],

		Headlight = new( 80, 54, 80 ),
		Exhaust = new( new( 61, -53.7f, 89.8f ), Vector3.Up )
	};

	/// <summary>Far enough ahead for its ammunition box to be clear of the shields.</summary>
	static PlacedGun M113CupolaBrowning => TripodBrowning.PlaceAt( 40.5f, 0, 106.34f, 1.14f );

	/// <summary>
	/// The M113 with the 106 mm recoilless rifle on the right of its roof, as the game has it, and its cupola with the .50. The rifle's
	/// gunner sits on the roof next to it.
	/// </summary>
	/// <remarks>
	/// <para>The rifle and its mounting are those of <see cref="M38Recoilless"/>, but the cupola's shields and the roof ahead are in its
	/// way.</para>
	/// <para>Estimates: the extra weight, and the twelve shells.</para>
	/// </remarks>
	static VehicleDefinition M113Recoilless => M113 with
	{
		Name = "apc_m113_m40",
		Title = "M113 APC with M40",

		Shape = M113.Shape with
		{
			Path = $"{DrivableModels}/military_m113_m40.mdl",
			Pieces = ModelPieces( "military_m113", ["_body_part1_m40"] ),
			// The rifle and its elevation wheel. The mounting stays in the body.
			ExcludedBoxes =
			[
				Box( new( -72.5f, -47.1f, 98.85f ), new( 71, -27.9f, 115.75f ) ),
				Box( new( -41.5f, -37.5f, 93.65f ), new( -30.4f, -32.2f, 104.25f ) )
			],

			Mass = 9640,
			Tracks = M113.Shape.Tracks with { Path = $"{DrivableModels}/military_m113_m40_tracks.mdl" },

			Mounts =
			[
				M113.Shape.Mounts[0] with { Path = $"{DrivableModels}/military_m113_m40_gun.mdl" },
				new()
				{
					Path = $"{DrivableModels}/military_m113_m40_rifle.mdl",
					Pivot = new( -26.53f, -39.43f, 90.75f ),
					Trunnion = M113RoofRifle.Position,
					Muzzle = M113RoofRifle.Muzzle,
					CoaxialMuzzle = new( -2.53f, -39.43f, 108.35f ),
					ElevatingPieces = [M113RoofRifle.GetTiltingPiece()],
					ElevatingParts = [Box( new( -71.5f, -46.9f, 98.95f ), new( 70.5f, -27.9f, 115.25f ) )],
					// What turns the rifle, and the arm that it is on. The drum under those stands still.
					TraversingParts =
					[
						Box( new( -41.5f, -45.9f, 90.75f ), new( -20.5f, -30.9f, 104.75f ) ),
						Box( new( -37.5f, -43.9f, 84.45f ), new( -29, -35.9f, 100.75f ) )
					],
					LeftHand = M113RoofRifle.LeftHand,
					RightHand = M113RoofRifle.RightHand
				}
			]
		},

		MassCenter = new( 5, -1, 40 ),

		// Nobody rides on the rifle's side.
		Passengers =
		[
			Seat.OnRoof( 3, 51, 83.3f ),
			Seat.OnRoof( -16, 51, 83.3f ),
			Seat.OnRoof( -64, 51, 83.3f ),
			Seat.OnRoof( -85, 51, 83.3f )
		],

		Mounts =
		[
			M113.Mounts[0],
			M38Recoilless.Mounts[0] with
			{
				Name = "Rifle",
				// From the side of the shields to where the breech gets to them.
				YawRange = new( -95, 12 ),
				FrontSectorYaw = 40,
				FrontMinPitch = -9,
				Gunner = Seat.OnFloor( -44, -24, 83.8f, 0 ) with { IsOutside = true },
				Sight = new( -25.53f, -33.68f, 112.05f ),
				MainGun = M38Recoilless.Mounts[0].MainGun with { Capacity = 12 }
			}
		]
	};

	static PlacedGun M113RoofRifle => TripodRecoilless.PlaceAt( -35.78f, -39.43f, 99.79f );

	/// <summary>
	/// The M132: the M113 with a flamethrower in a small turret instead of its cupola, and its fuel where the troops would be.
	/// </summary>
	/// <remarks>
	/// <para>Sources: AFV Database (10,598 kg, 38 mph and 3.5 in the water, 200 gallons that last for 32 seconds, a flame gun that goes
	/// from 8 degrees down to 55 up and all the way round by hand, 2,000 rounds for the machine gun next to it, a crew of two).</para>
	/// <para>Differs: the flame reached 200 m by the AFV Database. Here it reaches 50, four times as far as the game's own flamethrower,
	/// because the maps aren't big enough for more.</para>
	/// <para>Estimates: how fast the gunner cranks the turret.</para>
	/// </remarks>
	static VehicleDefinition M132 => M113 with
	{
		Name = "apc_m132",
		Title = "M132 Flamethrower",

		Shape = M113.Shape with
		{
			Path = $"{DrivableModels}/military_m132.mdl",
			Mass = 10598,
			Tracks = M113.Shape.Tracks with { Path = $"{DrivableModels}/military_m132_tracks.mdl" },

			Turret = new()
			{
				Path = $"{DrivableModels}/military_m132_turret.mdl",
				Pieces = [new( $"{VehicleModels}/military_m132_tower.mdl" )],
				RingCenter = new( 0, 0, 87.3f ),
				DomeProfile = [(21.7f, 87.3f), (21.6f, 97), (9, 104)],
				Trunnion = new( 5.7f, 0, 100.5f ),
				Muzzle = new( 63, 6.77f, 99.1f ),
				ElevatingParts =
				[
					Box( new( 14, -12.8f, 94.8f ), new( 63.2f, -1, 105.2f ) ),
					Box( new( 14, 1, 94.8f ), new( 63.2f, 12.8f, 105.2f ) ),
					Box( new( 2.4f, -14.7f, 98.3f ), new( 8.9f, 14.7f, 102.8f ) )
				],
				CoaxialMuzzle = new( 55.8f, -6.66f, 99.1f )
			},

			Mounts = []
		},

		MassCenter = new( 2, 0, 41 ),
		// It got nearly as fast as the lighter M113 with the same engine.
		DrivetrainEfficiency = 0.56f,
		TopSpeedMph = 38,
		WaterSpeedMph = 3.5f,
		RoofHeight = 105,
		Passengers = [],
		HoldSeats = [],
		HoldHatch = default,

		Turret = new()
		{
			TraverseSpeed = 40,
			ElevationSpeed = 30,
			PitchRange = new( -8, 55 ),
			RecoilLength = 0,
			// Under the dome, looking out through its periscope.
			Gunner = Seat.On( 0, 0, 58, 40 ) with { Periscope = new( 4, 0, 108 ) },
			Sight = new( 5, 0, 108 ),
			Zoom = 2,
			MainGun = FlameGun( 200, 6.25f, 2000 ),
			CoaxialGun = M60MachineGun( 2000 ) with { Title = "7.62 mm machine gun", Casings = null, RoundsPerLoad = 250, Spread = 0.002f }
		},

		Mounts = []
	};
}
