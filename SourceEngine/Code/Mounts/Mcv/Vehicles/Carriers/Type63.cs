using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The Type 63, or YW531, the Chinese armored personnel carrier that the North Vietnamese had.</summary>
	/// <remarks>
	/// <para>Sources: Wikipedia (12.6 t, a diesel of 260 hp, five gears and one back, 65 km/h, a crew of two and ten or more in the back, a
	/// 12.7 mm machine gun in the open, swims pushed by its tracks).</para>
	/// <para>Differs: the real gun turns all the way round. Here it stops at 80 degrees to either side.</para>
	/// <para>Estimates: engine speed, gear ratios, reverse and water speed, turning circle, rounds for the gun.</para>
	/// <para>Model: its gunner's hatch is shut, so here the hatch's lid lies on the roof behind it. The gun is the game's own from a
	/// tripod, on the pivot of the plainer one that the model was made with. The board that was put up at the front to swim isn't
	/// there.</para>
	/// </remarks>
	static VehicleDefinition Type63 => new()
	{
		Name = "apc_type63",
		Title = "Type 63 APC",

		Shape = new()
		{
			Path = $"{DrivableModels}/military_type63.mdl",
			Pieces =
			[
				new( $"{VehicleModels}/military_type63_body.mdl" ),
				// The hatch's lid, moved to the roof behind the hatch.
				new( $"{VehicleModels}/military_type63_body.mdl", Yaw: -90, IsSolid: false, Position: new( -36, 0, 5.65f ) )
				{
					IncludedBoxes = [Box( new( -85.2f, -17.5f, 78.9f ), new( -50, 17.5f, 83.2f ) )]
				}
			],
			// The hatch's lid, and the gun but for its pivot and cradle.
			ExcludedBoxes =
			[
				Box( new( -48.8f, -17.3f, 78.9f ), new( -14.3f, 17.3f, 83.2f ) ),
				Box( new( -24, -9, 81.2f ), new( 35, 3.9f, 100 ) ),
				Box( new( -24, 1.5f, 83 ), new( -19.5f, 4.6f, 92 ) ),
				Box( new( -14, 3.9f, 84 ), new( -3, 15.3f, 92.6f ) ),
				Box( new( -17.5f, -3.2f, 88.6f ), new( -13.8f, 4.9f, 92.2f ) )
			],
			Yaw = -90,
			Offset = new( 0, 0, 5.65f ),

			Mass = 12600,
			// Steel of 14 mm at most.
			Health = 2300,
			BulletDamageScale = 0.1f,
			Wreck = GibWreck( "military_type63_body_gib", 8 ),

			GroundClearance = 15,

			Tracks = new()
			{
				Path = $"{DrivableModels}/military_type63_tracks.mdl",
				Piece = new( $"{VehicleModels}/military_type63_track.mdl" ),
				WheelsInBody = true,
				RoadWheels = WheelRow( y: 53.4f, z: 16.85f, x: [59.8f, 21.5f, -17.25f, -56.7f] ),
				RoadWheelRadius = 15.7f,
				RoadWheelWidth = 10,
				Sprocket = new( 91.9f, 53.4f, 25.4f ),
				SprocketRadius = 13.1f,
				SprocketTeeth = 9,
				Idler = new( -93.68f, 54, 24.72f ),
				IdlerRadius = 10.5f,
				BeltWidth = 18.4f
			},

			// A tub between the tracks with wide sides over them, as deep on the whole as this.
			Hull = new()
			{
				Sections =
				[
					new( -106, 28, 57.8f, 49 ),
					new( -94, 20, 57.8f, 40 ),
					new( -84, 16, 57.8f, 34 ),
					new( -40, 16, 57.8f, 33.5f ),
					new( 0, 16, 57.8f, 33.5f ),
					new( 40, 17, 57.8f, 34 ),
					new( 76, 18, 57.8f, 34.5f ),
					new( 90, 19, 57.8f, 37 ),
					new( 104, 30, 57.8f, 45 ),
					new( 116, 45, 57.8f, 57 )
				],
				Nozzles = [new( -88, 53.4f, 22 ), new( -88, -53.4f, 22 )],
				Intake = new( 0, 0, 12 ),
				IsPlaningHull = false,
				ModelScale = 1.06f
			},

			Mounts =
			[
				new()
				{
					Path = $"{DrivableModels}/military_type63_gun.mdl",
					Pivot = new( -12.65f, 0.37f, 84 ),
					Trunnion = new( -15, 0.68f, 90.35f ),
					Muzzle = Type63RoofDshk.Muzzle,
					ElevatingPieces = [Type63RoofDshk.GetTiltingPiece()],
					ElevatingParts = [],
					TraversingParts = [Box( new( -16.4f, -3.3f, 83.7f ), new( -10, 4.7f, 91.9f ) )],
					LeftHand = Type63RoofDshk.LeftHand,
					RightHand = Type63RoofDshk.RightHand,
					Ejector = Type63RoofDshk.Ejector
				}
			],

			SteeringWheel = new( 62, 34, 56 ),
			SteeringColumn = HiddenLeverColumn,
			SteeringWheelRadius = HiddenLeverRadius
		},

		MassCenter = new( 4, 0, 40 ),
		Horsepower = 260,
		DrivetrainEfficiency = 0.7f,
		MaxRpm = 2000,
		ShiftRpm = 1900,
		Cylinders = 8,
		IsDiesel = true,
		// First gear is low enough for a 60% hill.
		Gears = [10.5f, 5.2f, 3, 1.7f, 1],
		AxleRatio = 3.15f,
		DriveWheelRadius = 10.6f,

		TopSpeedMph = 40,
		ReverseSpeedMph = 5,
		WaterSpeedMph = 3.7f,
		TurningCircleFeet = 24,
		Braking = 0.4f,
		RollingResistance = 0.035f,
		DragArea = 5,

		Jets = new()
		{
			EngineCount = 1,
			PumpFlow = 1.8f,
			PumpEfficiency = 0.16f,
			MaxDeflection = 30,
			AsternThrustFraction = 0.8f,
			DraftFeet = 4,
			DriveFact = "pushed by its tracks"
		},

		RoofHeight = 83,
		// Through the periscopes ahead of the shut hatch.
		Driver = Seat.On( 46, 34, 38, 20 ) with { Periscope = new( 70, 34, 80 ) },
		Passengers = [.. Seat.Rows( 2, 28, Seat.OnRoof( -54, 42, 79.3f ) )],
		HoldSeats = [.. Seat.Rows( 5, 12.5f, Seat.On( -42, 34, 36, 18, yaw: -90 ) )],
		// The rear door, which doesn't open.
		HoldHatch = Box( new( -112, -22, 20 ), new( -98, 22, 72 ) ),

		Mounts =
		[
			new()
			{
				PitchRange = new( -8, 60 ),
				YawRange = new( -80, 80 ),
				Gunner = Seat.InHatch( -33, 0.4f, 40 ),
				ArmLength = 15,
				GunnerFloor = Box( new( -39, -8, 39.7f ), new( -27, 8, 40.2f ) ),
				MainGun = DshkMachineGun( 500 )
			}
		],

		Headlight = new( 79, 52.8f, 75.8f ),
		// The grille high on the right of the hull.
		Exhaust = new( new( -12, -52, 64 ), new( 0, -1, 0.2f ) )
	};

	static PlacedGun Type63RoofDshk => TripodDshk.PlaceAt( -23.5f, 0.68f, 90.35f );
}
