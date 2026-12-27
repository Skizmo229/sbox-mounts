using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>What the names of all of the M38's model files start with.</summary>
	const string M38ModelPrefix = $"{VehicleModels}/military_jeep_m38";

	/// <summary>The M38, the jeep that the ones below are made from.</summary>
	/// <remarks>
	/// <para>Sources: the army's manual for it, TM 9-8012 (weight, engine, gears, speeds, turning circle).</para>
	/// <para>Estimates: brakes, drag, center of mass.</para>
	/// </remarks>
	static VehicleDefinition M38 => new()
	{
		Name = "jeep_m38",
		Title = "M38 Jeep",

		Shape = new()
		{
			Path = $"{DrivableModels}/military_jeep_m38.mdl",
			Pieces =
			[
				new( $"{M38ModelPrefix}_default.mdl" ),
				new( $"{M38ModelPrefix}_rubber.mdl" ),
				new( $"{M38ModelPrefix}_glass.mdl", IsSolid: false )
			],
			Offset = new( 0, -2.06f, 0 ),

			Mass = 1247,
			// The game's jeeps can't be blown up. Of its cars that can, the one of this size has this much, and the bigger ones 1800.
			Health = 1300,
			// The burnt body, windshield, hood, spare wheel, back of a seat and lamp. The game only has these lying around, so each is
			// placed where the whole jeep has the same part.
			Wreck =
			[
				new( $"{M38ModelPrefix}_gib1.mdl" ),
				new( $"{M38ModelPrefix}_gib2.mdl", new( 7.4f, 2.1f, 58.6f ) ),
				new( $"{M38ModelPrefix}_gib3.mdl", new( 37.7f, 2.1f, 46.1f ) ),
				new( $"{M38ModelPrefix}_gib4.mdl", new( -79.1f, -11.1f, 42.1f ) ),
				new( $"{M38ModelPrefix}_gib5.mdl", new( -29.8f, -14.5f, 45.2f ) ),
				new( $"{M38ModelPrefix}_gib6.mdl", new( 43.8f, 27.7f, 43.4f ) )
			],

			GroundClearance = 12,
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
		DriveWheelRadius = 15,

		TopSpeedMph = 60,
		ReverseSpeedMph = 16,
		// The manual says 19 ft across. That is half of what the manual of the next jeep says, and half of what these wheels can do, so
		// this is twice as much.
		TurningCircleFeet = 38,
		Braking = 0.6f,
		DragArea = 1.9f,

		IsOpenTopped = true,
		Driver = new( new( -21.6f, 12.65f, 39.9f ), new( 4.8f, 12.65f, 28 ) ),
		Passengers = [new( new( -21.6f, -13.4f, 39.9f ), new( 2, -13.4f, 28 ) )],

		Headlight = new( 57.5f, 16.85f, 41.5f ),
		Exhaust = new( new( -76.3f, -9.5f, 17.4f ), new( -0.87f, 0, -0.5f ) )
	};

	/// <summary>
	/// The M38's shape with a gun: the body that the game has for the recoilless rifle, with the windshield folded onto the hood. Over a
	/// standing windshield, a gun in the back couldn't hit anything on level ground ahead.
	/// </summary>
	static VehicleShape ArmedM38Shape => M38.Shape with
	{
		Pieces = [new( $"{M38ModelPrefix}_m40.mdl" ), new( $"{M38ModelPrefix}_rubber.mdl" )]
	};

	/// <summary>The M38 with a .50 cal machine gun on a post behind the seats. Its gunner stands in the back.</summary>
	/// <remarks>
	/// <para>Differs: the real mount, the M31, goes from 25 degrees down to 85 up. This one stops where the gunner can't hold the gun any
	/// more.</para>
	/// <para>Estimates: the weight of the gun and its post, and the rounds aboard.</para>
	/// </remarks>
	static VehicleDefinition M38Browning => M38 with
	{
		Name = "jeep_m38_m2",
		Title = "M38 Jeep with .50 Cal",

		Shape = ArmedM38Shape with
		{
			Path = $"{DrivableModels}/military_jeep_m38_m2.mdl",
			// The recoilless rifle, its mounting, and what holds its barrel while driving.
			ExcludedBoxes =
			[
				Box( new( -100, -8, 56 ), new( 42, 11, 80.5f ) ),
				Box( new( -66, -5, 49.5f ), new( -57, 4, 66 ) ),
				Box( new( -60, -6, 41 ), new( -26.9f, 5, 56.5f ) ),
				Box( new( -36, -3, 29 ), new( -22.9f, 2, 43 ) ),
				Box( new( -73, -29, 29 ), new( -54, 28, 46.5f ) )
			],

			Mass = 1335,

			Mounts =
			[
				new()
				{
					Path = $"{DrivableModels}/military_jeep_m38_m2_gun.mdl",
					Piece = new( $"{M38ModelPrefix}_machinegun.mdl" ) { ExcludedMaterial = BuiltInBrowningMaterial },
					Pivot = new( -28.8f, -1.65f, 74 ),
					Trunnion = M38PostBrowning.Position,
					Muzzle = M38PostBrowning.Muzzle,
					ElevatingPieces = [M38PostBrowning.GetTiltingPiece()],
					TraversingPieces = [M38PostBrowning.GetTurningPiece()],
					ElevatingParts =
					[
						Box( new( -52, -8, 72.9f ), new( 15, 2, 81 ) ),
						Box( new( -43, -3, 71 ), new( -39, 0, 73.5f ) )
					],
					TraversingParts = [Box( new( -34, -3.2f, 59 ), new( -30, 0, 62 ) )],
					Strut = Box( new( -42.2f, -2.3f, 60.7f ), new( -32.5f, -0.9f, 73.2f ) ),
					LeftHand = M38PostBrowning.LeftHand,
					RightHand = M38PostBrowning.RightHand,
					Ejector = M38PostBrowning.Ejector
				}
			]
		},

		MassCenter = new( -2, 0, 28 ),

		Mounts =
		[
			new()
			{
				PitchRange = new( -25, 60 ),
				YawRange = new( -90, 90 ),
				Gunner = Seat.InHatch( -65, -1.65f, 29.3f ),
				ArmLength = 15,
				GunnerFloor = Box( new( -66, -15, 29 ), new( -46, 15, 29.5f ) ),
				MainGun = BrowningMachineGun( 500 )
			}
		]
	};

	static PlacedGun M38PostBrowning => TripodBrowning.PlaceAt( -28.8f, -1.65f, 71.6f );

	/// <summary>
	/// The M38 with the 106 mm recoilless rifle, as the game has it. The real jeeps that carried it were the M38A1C and, with room for six
	/// shells, the M151A1C.
	/// </summary>
	/// <remarks>
	/// <para>The real rifle goes from 17 degrees down to 27 up over a leg of its mounting, and all the way round. Its shells leave it at
	/// 503 m/s, it fires five a minute at most, and it weighs 203 kg with the mounting.</para>
	/// <para>Estimates: traverse and elevation speed, the magazines of the spotting rifle, and a shell's damage to a tank, which is that of
	/// a T-55's shell.</para>
	/// </remarks>
	static VehicleDefinition M38Recoilless => M38 with
	{
		Name = "jeep_m38_m40",
		Title = "M38 Jeep with M40",

		Shape = ArmedM38Shape with
		{
			Path = $"{DrivableModels}/military_jeep_m38_m40.mdl",
			// The rifle and its elevation wheel. The mounting stays in the body.
			ExcludedBoxes =
			[
				Box( new( -101, -8.2f, 64.1f ), new( 42.5f, 11, 81 ) ),
				Box( new( -70, 1.4f, 58.9f ), new( -58.9f, 6.7f, 69.5f ) )
			],

			Mass = 1450,

			Mounts =
			[
				new()
				{
					Path = $"{DrivableModels}/military_jeep_m38_m40_gun.mdl",
					Pivot = new( -55, -0.55f, 56 ),
					Trunnion = M38PostRifle.Position,
					Muzzle = M38PostRifle.Muzzle,
					CoaxialMuzzle = new( -31, -0.55f, 73.6f ),
					ElevatingPieces = [M38PostRifle.GetTiltingPiece()],
					ElevatingParts = [Box( new( -100, -8, 64.2f ), new( 42, 11, 80.5f ) )],
					// The traverse wheels, and the arm that the rifle is on. The drum under those stands still.
					TraversingParts =
					[
						Box( new( -70, -7, 56 ), new( -49, 8, 70 ) ),
						Box( new( -66, -5, 49.7f ), new( -57.5f, 3, 66 ) )
					],
					LeftHand = M38PostRifle.LeftHand,
					RightHand = M38PostRifle.RightHand
				}
			]
		},

		MassCenter = new( -8, 0, 31 ),

		Mounts =
		[
			new()
			{
				TraverseSpeed = 30,
				ElevationSpeed = 12,
				PitchRange = new( -17, 27 ),
				// Over the hood and the steering wheel.
				FrontSectorYaw = 40,
				FrontMinPitch = -6.5f,
				Gunner = Seat.InHatch( -60, 16, 29.3f ),
				Sight = new( -54, 5.2f, 77.3f ),
				Zoom = 3,
				MainGun = RecoillessRifle( "106 mm recoilless rifle", capacity: 6, reloadTime: 12 ),
				CoaxialGun = new( ".50 cal spotting rifle", "Weapon_Turrets_M2Browning.Single", "vietnam_turrets_muzzleflash_dshk" )
				{
					Capacity = 60, RoundsPerLoad = 10, ReloadTime = 3, FireRate = 3,
					Damage = 55, Spread = 0.0005f
				}
			}
		]
	};

	static PlacedGun M38PostRifle => TripodRecoilless.PlaceAt( -64.25f, -0.55f, 65.04f );

	/// <summary>The M38 with the radios of an AN/MRC-108 in the back, where the game puts them.</summary>
	/// <remarks>
	/// <para>The real set was made in 1965 for the air force's forward air controllers and went into the M151A1.</para>
	/// <para>Estimates: its weight, 150 kg. No source gives it.</para>
	/// </remarks>
	static VehicleDefinition M38Radio => M38 with
	{
		Name = "jeep_m38_radio",
		Title = "M38 Jeep with Radio",

		Shape = M38.Shape with
		{
			Path = $"{DrivableModels}/military_jeep_m38_radio.mdl",
			Pieces = [.. M38.Shape.Pieces, new( M38RadioModel, Position: new( -49, -2.06f, 42.92f ) )],
			Mass = 1397,
			Wreck = [.. M38.Shape.Wreck, new( M38RadioModel, new( -49, 0, 42.92f ), NeedsCharring: true )]
		},

		MassCenter = new( -6, 0, 29 )
	};

	/// <summary>The radios of an AN/MRC-108 on their pallet, with their masts.</summary>
	const string M38RadioModel = "models/props_military/radio_communications_mrc108_jeep.mdl";

	/// <summary>The M38 with its canvas top up.</summary>
	/// <remarks>Estimates: the weight of the top and its bows, 20 kg. The manual has none.</remarks>
	static VehicleDefinition M38Top => M38 with
	{
		Name = "jeep_m38_top",
		Title = "M38 Jeep with Top",

		Shape = M38.Shape with
		{
			Path = $"{DrivableModels}/military_jeep_m38_top.mdl",
			// The first piece is the body with the bows that hold the top.
			Pieces =
			[
				new( $"{M38ModelPrefix}_awning_a.mdl" ),
				new( $"{M38ModelPrefix}_rubber.mdl" ),
				new( $"{M38ModelPrefix}_glass.mdl", IsSolid: false ),
				new( $"{M38ModelPrefix}_awning_b.mdl", IsSolid: false )
			],

			Mass = 1267
		},

		MassCenter = new( 0, 0, 27 ),
		IsOpenTopped = false
	};

	/// <summary>
	/// The M38 as a front-line ambulance, with a frame for two litters behind the seats and a canvas with red crosses over them. The
	/// wounded lie on the litters, so nobody rides there.
	/// </summary>
	/// <remarks>
	/// Estimates: the weight of all that, 50 kg. The army's own such jeep, the M170, weighs 298 lb more than the M38A1 that it is made
	/// from, but its body is longer too.
	/// </remarks>
	static VehicleDefinition M38Litter => M38 with
	{
		Name = "jeep_m38_litter",
		Title = "M38 Litter Jeep",

		Shape = M38.Shape with
		{
			Path = $"{DrivableModels}/military_jeep_m38_litter.mdl",
			// The second piece has the tires too.
			Pieces =
			[
				new( $"{M38ModelPrefix}_cross_a.mdl" ),
				new( $"{M38ModelPrefix}_cross_b.mdl" ),
				new( $"{M38ModelPrefix}_glass.mdl", IsSolid: false ),
				new( $"{M38ModelPrefix}_cross_c.mdl", IsSolid: false )
			],

			Mass = 1297
		},

		MassCenter = new( -3, 0, 28 ),
		IsOpenTopped = false
	};
}
