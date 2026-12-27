using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The M551 Sheridan, the light tank of the armored cavalry in Vietnam from 1969.</summary>
	/// <remarks>
	/// <para>Sources: Wikipedia and the AFV Database (15.2 t, 300 hp at 2800 rpm, four gears forward, 43 mph, a 60% hill, a 33 in wall, 19
	/// in clearance, elevation from -8 to 19.5 degrees at 4 degrees a second, traverse at 36 a second, 20 shells, 3000 rounds of 7.62 and
	/// 1000 of .50 cal); Inetres (9 mph in reverse, a 7 ft trench, which is 8 ft in the AFV Database).</para>
	/// <para>Estimates: gear ratios, turning circle, shell speed and damage, four shots a minute (which Wikipedia's text has, but no
	/// table), the gunsight, health.</para>
	/// <para>Differs: it has neither the missiles that it could fire nor the canister round, a load of thousands of darts that crews in
	/// Vietnam liked best. Its shells are high explosive anti-tank ones, which burst. The real one swam with a screen put up round it. The
	/// game's hasn't got that, so it doesn't swim.</para>
	/// <para>Model: a hull with the wheels in it, both belts, and the turret, all about 8% bigger than the real ones. The turret turns
	/// about the hull's origin, as in the game's own test map, on a ring 76 in across like the real one's. The exhaust is at the back in
	/// the middle, where a crewman's account puts it. It has no wreck of its own.</para>
	/// </remarks>
	static VehicleDefinition M551 => new()
	{
		Name = "tank_m551",
		Title = "M551 Sheridan",

		Shape = new()
		{
			Path = $"{DrivableModels}/military_m551.mdl",
			Pieces = ModelPieces( "military_m551", ["_body"] ),
			Yaw = 90,

			Mass = 15200,
			// An aluminum hull, which heavy machine guns get through, and a steel turret.
			Health = 2500,
			BulletDamageScale = 0.15f,
			Wreck =
			[
				.. CharredWreck( "military_m551_body" ),
				.. CharredWreck( "military_m551_tower" ),
				.. CharredWreck( "military_m551_tracks" )
			],

			GroundClearance = 19.4f,
			WheelWidth = 18.9f,

			Tracks = new()
			{
				Path = $"{DrivableModels}/military_m551_tracks.mdl",
				Piece = new( $"{VehicleModels}/military_m551_tracks.mdl" ),
				WheelsInBody = true,
				// Each link has a pin, a plate and a pad. Where a belt goes round the wheels, some plates are no longer than the pins.
				LinkTriangles = (20, 8),
				RoadWheels = WheelRow( y: 52.7f, z: 17.16f, x: [73.32f, 35.3f, -3.79f, -40.48f, -78.95f] ),
				RoadWheelRadius = 15.29f,
				// Without the arm on its inside.
				RoadWheelWidth = 11.4f,
				AreWheelsFusedToArms = true,
				Sprocket = new( -113.87f, 47.55f, 30.61f ),
				SprocketRadius = 10,
				SprocketTeeth = 9,
				Idler = new( 113.92f, 48.45f, 30.69f ),
				IdlerRadius = 7.88f,
				BeltWidth = 19.4f
			},

			Turret = new()
			{
				Path = $"{DrivableModels}/military_m551_turret.mdl",
				Pieces = [new( $"{VehicleModels}/military_m551_tower.mdl" ) { ExcludedMaterial = BuiltInBrowningMaterial }],
				RingCenter = new( 0, 0, 68.9f ),
				DomeProfile = [(54, 69), (59, 77), (60, 84), (52, 90), (46, 96), (34, 98)],
				Trunnion = new( 56, 0, 81.15f ),
				Muzzle = new( 128.4f, 0, 81.15f ),
				BarrelParts = [Box( new( 64, -7, 74 ), new( 129.5f, 7, 88 ) )],
				// The shield, with the machine gun, the sight and the searchlight on it.
				ElevatingParts = [Box( new( 44, -24, 70 ), new( 90, 27, 109 ) )],
				CoaxialMuzzle = new( 75.4f, -13.4f, 84.9f ),

				// The commander's cupola, with the .50 cal on a bracket at its front.
				RoofGun = new()
				{
					HatchCenter = new( -19.6f, -21.4f, 101.5f ),
					RingRadius = 33.5f,
					LidHinge = new( -35.4f, -21.4f, 102 ),
					MaxLidHeight = 108,
					LidRadius = 10,
					OriginalGun = Box( new( -1, -26, 116 ), new( 82, -17, 127.5f ) ),
					ElevatingPieces = [M551CupolaBrowning.GetTiltingPiece()],
					Trunnion = new( 11.2f, -21.4f, 120 ),
					Muzzle = M551CupolaBrowning.Muzzle,
					LeftHand = M551CupolaBrowning.LeftHand,
					RightHand = M551CupolaBrowning.RightHand,
					Ejector = M551CupolaBrowning.Ejector
				}
			},

			// A T-bar, which nobody can see. This only places the driver's hands.
			SteeringWheel = new( 60, 0, 40 ),
			SteeringColumn = HiddenLeverColumn,
			SteeringWheelRadius = HiddenLeverRadius
		},

		MassCenter = new( -12, 0, 40 ),
		Horsepower = 300,
		// 255 hp are net, and the cross drive takes some of those.
		DrivetrainEfficiency = 0.7f,
		MaxRpm = 2800,
		ShiftRpm = 2700,
		Cylinders = 6,
		IsTwoStroke = true,
		IsDiesel = true,
		// First gear is low enough for the 60% hill.
		Gears = [5, 2.6f, 1.55f, 1],
		StallTorqueRatio = 2.5f,
		AxleRatio = 3.49f,
		// Nine links of 6.29 in to a turn.
		DriveWheelRadius = 9.01f,

		TopSpeedMph = 43,
		ReverseSpeedMph = 9,
		TurningCircleFeet = 18,
		Braking = 0.4f,
		// Light road wheels with rubber on them, like the M113's.
		RollingResistance = 0.03f,
		DragArea = 6,

		// The top of the cupola. The aerials stand much higher.
		RoofHeight = 108,
		Driver = Seat.On( 56, 0, 34, 21 ) with { Periscope = new( 76, 0, 67.5f ) },
		// Troops rode on the engine deck.
		Passengers = [.. SeatPair( Seat.OnRoof( -100, 55, 68.6f ) ), .. SeatPair( Seat.OnRoof( -118, 50, 69.4f ) )],

		Turret = new()
		{
			TraverseSpeed = 36,
			ElevationSpeed = 4,
			PitchRange = new( -8, 19.5f ),
			// Over the driver's hatch in front, and the engine deck at the back.
			FrontSectorYaw = 12,
			FrontMinPitch = -5,
			RearSectorYaw = 158,
			RearMinPitch = -5,
			RecoilLength = 10,
			Gunner = Seat.On( 24, -20, 40, 21 ) with { Periscope = new( 30, -22, 98 ) },
			Sight = new( 73, -2.6f, 92.5f ),
			Zoom = 4,
			// The blast is that of the game's artillery, whose shells are nearer to this size.
			MainGun = Cannon( "152 mm gun", capacity: 20, reloadTime: 15, damage: 300 ) with
			{
				BlastRadius = 500, ShellSpeed = 680, PiercingDamage = 1400, Spread = 0.0008f, RecoilImpulse = 22000
			},
			CoaxialGun = M60MachineGun( 3000 ) with { Title = "7.62 mm machine gun", Casings = null, Spread = 0.002f },
			RoofGunner = Seat.InHatch( -17, -21.4f, 70 ),
			RoofGun = BrowningMachineGun( 1000 ),
			// The loader, in the hatch on the left.
			Crew = [Seat.InHatch( -17, 14, 60 )]
		},

		Headlight = new( 65, 45.7f, 64.6f ),
		RightHeadlight = new( 65, -45.7f, 64.6f ),
		Exhaust = new( new( -128, 0, 60 ), new( -1, 0, 0.3f ) )
	};

	static PlacedGun M551CupolaBrowning => TripodBrowning.PlaceAt( 20, -21.4f, 116.95f, 1.08f );
}
