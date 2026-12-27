using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The PT-76B, an amphibious light tank, with the 12.7 mm machine gun on its roof that some had.</summary>
	/// <remarks>
	/// <para>Sources: Wikipedia and the Federation of American Scientists (weight, 240 hp at 1800 rpm, four gears, 44 km/h on land and 10.2
	/// in the water, 40 shells and 1000 rounds, elevation from -4 to 30 degrees, two water jets, of which it shuts one to turn where it
	/// is).</para>
	/// <para>Estimates: gear ratios, reverse speed, traverse and elevation speed, the gunsight, shell damage.</para>
	/// <para>Model: one for the hull and the wheels, one for the turret and one for both belts. Each belt is one strip with its links as
	/// teeth on it, and the sprocket counts as ten teeth for those. It is about a fifteenth bigger than the real tank, and floats as deep
	/// as that would. It has no wreck.</para>
	/// </remarks>
	static VehicleDefinition Pt76 => new()
	{
		Name = "tank_pt76",
		Title = "PT-76 Amphibious Tank",

		Shape = new()
		{
			Path = $"{DrivableModels}/military_tank_pt76.mdl",
			Pieces = ModelPieces( "military_tank_pt76", ["_base"] ),
			Yaw = -90,

			Mass = 14600,
			// Steel of 5 to 20 mm.
			Health = 2000,
			BulletDamageScale = 0.1f,

			GroundClearance = 16,

			Tracks = new()
			{
				Path = $"{DrivableModels}/military_tank_pt76_tracks.mdl",
				Piece = new( $"{VehicleModels}/military_tank_pt76_track.mdl" ),
				WheelsInBody = true,
				RoadWheels = WheelRow( y: 55.98f, z: 14.87f, x: [52.37f, 19.3f, -13.93f, -47.06f, -78.51f, -111] ),
				RoadWheelRadius = 14.29f,
				RoadWheelWidth = 7.4f,
				Sprocket = new( -140.5f, 55.94f, 21.05f ),
				SprocketRadius = 12.32f,
				SprocketTeeth = 10,
				Idler = new( 82.74f, 55.97f, 22.22f ),
				IdlerRadius = 8.88f,
				BeltWidth = 16.6f
			},

			// A boat's hull, wide out over the tracks above them.
			Hull = new()
			{
				Sections =
				[
					new( -160.2f, 27.4f, 36.7f, 37.8f ),
					new( -144.2f, 16.8f, 53.6f, 28.2f ),
					new( -128.2f, 16, 58.9f, 25.4f ),
					new( -112.2f, 16, 61.2f, 26.8f ),
					new( -96.2f, 16, 61.2f, 26.7f ),
					new( -80.2f, 16, 61.2f, 26.7f ),
					new( -64.2f, 16, 61.2f, 26.7f ),
					new( -48.2f, 16, 61.2f, 26.6f ),
					new( -32.2f, 16.1f, 61.2f, 26.5f ),
					new( -16.2f, 16.1f, 61.2f, 26.3f ),
					new( -0.2f, 16.1f, 61, 26.1f ),
					new( 15.8f, 16.1f, 59.1f, 25.1f ),
					new( 31.8f, 16.1f, 56.8f, 23.6f ),
					new( 47.8f, 16.1f, 54.4f, 21.9f ),
					new( 63.8f, 16.1f, 52.2f, 20.4f ),
					new( 79.8f, 16.7f, 50, 23.9f ),
					new( 95.8f, 24.7f, 47.9f, 38.2f ),
					new( 111.8f, 40.2f, 45.4f, 50.6f )
				],
				// The jets come out of the back, and draw the water in from underneath.
				Nozzles = [new( -164, 34.6f, 48 ), new( -164, -34.6f, 48 )],
				Intake = new( -120, 0, 16 ),
				IsPlaningHull = false,
				ModelScale = 1.07f
			},

			Turret = new()
			{
				Path = $"{DrivableModels}/military_tank_pt76_turret.mdl",
				Pieces =
				[
					new( $"{VehicleModels}/military_tank_pt76_tower.mdl" )
					{
						// The model's own machine gun. A better one goes in its place.
						ExcludedBoxes =
						[
							Box( new( 4.3f, -15.3f, 91.4f ), new( 14.1f, -8.5f, 100.6f ) ),
							Box( new( 12.6f, -14.4f, 91.8f ), new( 62, -9.9f, 102 ) ),
							Box( new( 16.6f, -14.8f, 97.3f ), new( 23.3f, -8.7f, 98.5f ) ),
							Box( new( 13.5f, -9.6f, 92.2f ), new( 23.6f, 2, 99.7f ) )
						]
					}
				],
				RingCenter = new( -0.95f, 0, 63.7f ),
				DomeProfile = [(46.5f, 63.7f), (41.4f, 72), (35, 80), (32, 86), (22, 90)],
				Trunnion = new( 32, 0, 74.25f ),
				Muzzle = new( 151.9f, 0, 74.2f ),
				BarrelParts = [Box( new( 38, -6, 68.5f ), new( 153, 6, 80 ) )],
				// The mantlet, with the gunsight and the machine gun in it.
				ElevatingParts = [Box( new( 33.5f, -10.5f, 67.5f ), new( 48.5f, 16, 81.5f ) )],
				CoaxialMuzzle = new( 47.8f, -9, 75.7f ),

				// On a bracket ahead of the loader's half of the hatch. Whoever stands in the hatch turns it.
				RoofGun = new()
				{
					HatchCenter = new( -8.5f, -12, 90 ),
					RingRadius = 0.5f,
					LidHinge = new( -8.5f, -12, 90 ),
					MaxLidHeight = 90,
					OriginalGun = Box( new( 3, -18, 90.5f ), new( 62, 2.5f, 107 ) ),
					ElevatingPieces = [Pt76RoofDshk.GetTiltingPiece()],
					Trunnion = new( 5.4f, -12, 97.4f ),
					Muzzle = Pt76RoofDshk.Muzzle,
					LeftHand = Pt76RoofDshk.LeftHand,
					RightHand = Pt76RoofDshk.RightHand,
					Ejector = Pt76RoofDshk.Ejector
				}
			},

			SteeringWheel = new( 74, 1.3f, 45 ),
			SteeringColumn = HiddenLeverColumn,
			SteeringWheelRadius = HiddenLeverRadius
		},

		// With the weight here, it floats level.
		MassCenter = new( -30, 0, 36 ),
		Horsepower = 240,
		DrivetrainEfficiency = 0.6f,
		MaxRpm = 1800,
		ShiftRpm = 1700,
		Cylinders = 6,
		IsDiesel = true,
		Gears = [6.2f, 3.1f, 1.75f, 1],
		StallTorqueRatio = 1.2f,
		AxleRatio = 4.02f,
		DriveWheelRadius = 10.24f,

		TopSpeedMph = 27,
		ReverseSpeedMph = 4.5f,
		WaterSpeedMph = 6.3f,
		// It turns about the track that stands still.
		TurningCircleFeet = 17.8f,
		Braking = 0.4f,
		RollingResistance = 0.04f,
		DragArea = 6,

		// Nearly all of the engine's power goes to the jets.
		Jets = new()
		{
			EngineCount = 1,
			PumpFlow = 4,
			PumpEfficiency = 0.9f,
			MaxDeflection = 30,
			AsternThrustFraction = 0.5f,
			DraftFeet = 3.2f,
			TurningFact = "Where it is, one jet pushing ahead and the other astern"
		},

		RoofHeight = 90,
		Driver = Seat.On( 56, 1.3f, 30, 19 ) with { Periscope = new( 75.6f, 1.2f, 64 ) },
		// Infantry rode on the engine deck, in the water too.
		Passengers = [.. Seat.Rows( 2, 30, Seat.OnRoof( -65, 56, 62.3f ) )],

		Turret = new()
		{
			TraverseSpeed = 18,
			ElevationSpeed = 4,
			PitchRange = new( -4, 30 ),
			// Over the boxes above the exhaust.
			RearSectorYaw = 140,
			RearMinPitch = 1,
			// The commander aims the gun, under the cupola on the left.
			Gunner = Seat.On( -4, 14, 42, 22 ) with { Periscope = new( -1.7f, 11.5f, 93 ) },
			Sight = new( 44, 12.5f, 75.7f ),
			Zoom = 4,
			MainGun = Cannon( "76 mm gun", capacity: 40, reloadTime: 8, damage: 180 ) with
			{
				BlastRadius = 350, ShellSpeed = 680, PiercingDamage = 500, Spread = 0.0006f, RecoilImpulse = 6300
			},
			CoaxialGun = PkMachineGun( 1000 ),
			RoofGunner = Seat.InHatch( -8.5f, -12, 53 ),
			RoofGun = DshkMachineGun( 300 )
		},

		Headlight = new( 96.3f, -34, 59.6f ),
		RightHeadlight = new( 96.3f, 30, 59.6f ),
		Exhaust = new( new( -139.6f, 38.9f, 66 ), new( -1, 0, 0.3f ) )
	};

	static PlacedGun Pt76RoofDshk => TripodDshk.PlaceAt( 4.7f, -11.95f, 97.45f );
}
