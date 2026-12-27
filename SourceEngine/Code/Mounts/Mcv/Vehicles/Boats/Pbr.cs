using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The model of the patrol boat. The guns of other boats stand on parts of it.</summary>
	const string PbrModel = $"{VehicleModels}/us_patrol_boat_river.mdl";

	/// <summary>The PBR, the navy's river patrol boat, in its second version.</summary>
	/// <remarks>
	/// <para>Sources: Museum of the American G.I., which has one (8.9 short tons with everything aboard, a draft of 2 ft, two diesels of
	/// 216 hp, 28.5 knots); the marker at the one in Hackensack (two jets that moved 10,000 gallons a minute each). Everybody who writes
	/// about the PBR says that it turns in its own length and stops from full speed within a few boat lengths. The efficiency of the jets
	/// and how far they turn are what it takes for that. The guns, two in the tub and one at the stern, are the real one's.</para>
	/// <para>Estimates: how far the guns turn and go up and down, and the rounds aboard.</para>
	/// <para>Model: it is 37 ft long at the waterline's height, where the real one has 32. With the real weight it floats as deep as that
	/// one did.</para>
	/// </remarks>
	static VehicleDefinition Pbr => new()
	{
		Name = "boat_pbr",
		Title = "PBR Patrol Boat",

		Shape = new()
		{
			Path = $"{DrivableModels}/us_patrol_boat_river.mdl",
			Pieces = [new( PbrModel ) { ExcludedMaterial = BuiltInBrowningMaterial }],
			Yaw = 180,
			// Puts the keel on the ground.
			Offset = new( 0, 0, 28.65f ),

			Mass = 8074,
			// The game has no health for this boat. The real hull was only plastic, with some steel round the crew, but the boat stayed
			// afloat with holes in it.
			Health = 2000,
			BulletDamageScale = 0.25f,
			Wreck = CharredWreck( "us_patrol_boat_river" ),

			GroundClearance = 0,
			// The Sandbox game's vehicle needs four wheels. A boat has tiny ones inside its hull, where nobody sees them.
			FrontWheel = new( 60, 20, 30 ),
			RearWheel = new( -60, 20, 30 ),
			WheelRadius = 2,
			WheelWidth = 2,

			Hull = new()
			{
				Sections =
				[
					new( -164, 4.65f, 64, 13.65f ),
					new( -120, 3.65f, 64, 13.15f ),
					new( -76, 2.65f, 66, 14.15f ),
					new( -32, 2.65f, 67, 16.15f ),
					new( 12, 2.15f, 68, 19.15f ),
					new( 56, 1.65f, 68, 23.65f ),
					new( 100, 1.15f, 66, 29.65f ),
					new( 144, 1.15f, 60, 34.65f ),
					new( 180, 4.65f, 53, 41.65f ),
					new( 204, 14.65f, 42, 51.65f ),
					new( 224, 32.65f, 31, 61.65f ),
					new( 242, 53.65f, 17, 67.65f )
				],
				Nozzles = [new( -180, 30.1f, 20.15f ), new( -180, -30.1f, 20.15f )],
				Intake = new( -120, 0, 8.65f )
			},

			Mounts =
			[
				// The two guns in the tub, with a plate in front and a rest for the gunner's back.
				new()
				{
					Path = $"{DrivableModels}/us_patrol_boat_river_tub.mdl",
					Pivot = new( 154.5f, 0, 80 ),
					Trunnion = new( 166, 0.1f, 89.2f ),
					Muzzle = PbrLeftTubBrowning.Muzzle,
					SecondMuzzle = PbrRightTubBrowning.Muzzle,
					ElevatingPieces = [PbrLeftTubBrowning.GetTiltingPiece(), PbrRightTubBrowning.GetTiltingPiece()],
					ElevatingParts = [Box( new( 140, -34, 87.8f ), new( 236, 34, 102 ) )],
					TraversingParts =
					[
						Box( new( 128, -18.5f, 65 ), new( 141, 18.5f, 88 ) ),
						Box( new( 132, -16.5f, 71 ), new( 178, 16.5f, 77 ) ),
						Box( new( 181, -12, 73 ), new( 190, 12, 92 ) ),
						Box( new( 165, -23.5f, 76 ), new( 182, 23.5f, 91 ) )
					],
					// The gunner holds the inner grip of each gun.
					LeftHand = PbrLeftTubBrowning.RightHand,
					RightHand = PbrRightTubBrowning.LeftHand,
					Ejector = PbrRightTubBrowning.Ejector,
					Shields = [Box( new( 181.9f, -11.2f, 73.5f ), new( 189.3f, 11.2f, 91.9f ) )]
				},
				// The gun on three legs at the stern, behind two plates.
				new()
				{
					Path = $"{DrivableModels}/us_patrol_boat_river_stern.mdl",
					ModelYaw = 180,
					Pivot = PbrSternAxis,
					Trunnion = new( -162.6f, 0.35f, 94 ),
					Muzzle = PbrSternBrowning.Muzzle,
					ElevatingPieces = [PbrSternBrowning.GetTiltingPiece( 180, PbrSternAxis )],
					ElevatingParts =
					[
						Box( new( -242.5f, -4.8f, 93.05f ), new( -147, 4.05f, 104 ) ),
						Box( new( -171, 2, 100.2f ), new( -168, 9, 102.5f ) )
					],
					TraversingParts = [Box( new( -179, -21, 77 ), new( -158, 21, 112 ) )],
					LeftHand = PbrSternBrowning.LeftHand,
					RightHand = PbrSternBrowning.RightHand,
					Ejector = PbrSternBrowning.Ejector,
					Shields =
					[
						Box( new( -154.4f, 3.5f, 77.4f ), new( -147.4f, 20.5f, 111.8f ) ),
						Box( new( -154.4f, -20.5f, 77.4f ), new( -147.4f, -3.5f, 111.8f ) )
					]
				}
			],

			SteeringWheel = new( 25, 32.8f, 80.2f ),
			SteeringWheelRadius = 9.1f
		},

		MassCenter = new( -28, 0, 48.65f ),
		Horsepower = 432,
		MaxRpm = 2800,
		ShiftRpm = 2800,
		Cylinders = 6,
		IsTwoStroke = true,
		IsDiesel = true,

		TopSpeedMph = 32.8f,
		ReverseSpeedMph = 8,
		DragArea = 9,
		TurningCircleFeet = 32,

		Jets = new() { EngineCount = 2, PumpFlow = 1.262f, PumpEfficiency = 0.79f, MaxDeflection = 32, DraftFeet = 2 },

		RoofHeight = 137,
		IsOpenTopped = true,
		Driver = StandingSeat( 6, 32.8f, 47.2f ),
		Passengers =
		[
			StandingSeat( 8, -28, 47.2f ),
			// Behind the two shields on the engine covers.
			StandingSeat( -86, 15, 72.7f, 90 ),
			StandingSeat( -86, -15, 72.7f, -90 ),
			// On the lockers at the stern.
			Seat.On( -138, 55, 59.4f, 40.7f, yaw: -90 ),
			Seat.On( -150, -55, 59.4f, 40.7f, yaw: 90 ),
			Seat.On( -166, 55, 59.4f, 40.7f, yaw: -90 )
		],

		Mounts =
		[
			new()
			{
				Name = "Bow guns",
				TraverseSpeed = 75,
				PitchRange = new( -15, 55 ),
				// Over the cabin.
				RearSectorYaw = 130,
				RearMinPitch = 30,
				Gunner = StandingSeat( 135.5f, 0, 38 ) with { Exit = new( 112, 0, 79 ) },
				MainGun = BrowningMachineGun( 2000 ) with { Title = "Twin .50 cal", FireRate = 16, RoundsPerLoad = 200 }
			},
			new()
			{
				Name = "Stern gun",
				PitchRange = new( -20, 60 ),
				// Up to where the gun would point at the cabin.
				YawRange = new( 60, 300 ),
				Gunner = StandingSeat( -191.6f, 0.35f, 40.7f ) with { Exit = new( -125, 0, 45.2f ) },
				ArmLength = 15,
				GunnerFloor = Box( new( -181, -42, 40 ), new( -106, 42, 41 ) ),
				MainGun = BrowningMachineGun( 1000 )
			}
		],

		// On the cabin's roof.
		Headlight = new( 50, 16.2f, 143.4f ),
		RightHeadlight = new( 177, -28, 96 ),
		Exhaust = new( new( -191, 46, 40 ), new( -1, 0, 0.1f ) )
	};

	// The boat's guns are as big as the ones that the model had, which its mounts are made for.

	static PlacedGun PbrLeftTubBrowning => TripodBrowning.PlaceAt( 166, 13.4f, 87.9f, 1.15f );
	static PlacedGun PbrRightTubBrowning => TripodBrowning.PlaceAt( 166, -13.2f, 87.9f, 1.15f );

	/// <summary>Far enough back for its ammunition box to be clear of the shields.</summary>
	static PlacedGun PbrSternBrowning => TripodBrowning.PlaceAt( -160.6f, 0.35f, 92.9f, 1.15f );

	/// <summary>The middle of what the stern gun turns on.</summary>
	static readonly Vector3 PbrSternAxis = new( -162.8f, 0, 86 );

	/// <summary>The patrol boat's stern gun, with its three legs and its two plates, on another boat. It points back there too.</summary>
	/// <param name="path">Where the finished model is in the mount.</param>
	/// <param name="offset">How far the gun is from its place on the patrol boat.</param>
	static MountShape CopyPbrSternMount( string path, Vector3 offset )
	{
		var (boat, gun) = (Pbr.Shape, Pbr.Shape.Mounts[1]);
		BBox[] OffsetBoxes( BBox[] boxes ) => [.. boxes.Select( box => box + offset )];
		return gun with
		{
			Path = path,
			Piece = new( PbrModel, boat.Yaw, Position: boat.Offset + offset )
			{
				ExcludedMaterial = BuiltInBrowningMaterial,
				IncludedBoxes = OffsetBoxes( [Box( new( -179.5f, -21, 38.5f ), new( -143.5f, 21, 112.5f ) )] )
			},
			ElevatingPieces = [.. gun.ElevatingPieces.Select( piece => piece with { Position = piece.Position + offset } )],
			Pivot = gun.Pivot + offset,
			Trunnion = gun.Trunnion + offset,
			Muzzle = gun.Muzzle + offset,
			ElevatingParts = OffsetBoxes( gun.ElevatingParts ),
			TraversingParts = OffsetBoxes( gun.TraversingParts ),
			Shields = OffsetBoxes( gun.Shields ),
			LeftHand = gun.LeftHand + offset,
			RightHand = gun.RightHand + offset,
			Ejector = gun.Ejector + offset
		};
	}
}
