using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The T-55, a main battle tank.</summary>
	/// <remarks>
	/// <para>Sources: the Russian data for it (weight, 581 hp at 2000 rpm, top speed, cross-country speed, a 32 degree hill, 43 shells and
	/// 3500 rounds, elevation, 15 degrees of traverse a second, a final drive of 6.706).</para>
	/// <para>Estimates: the gears, which weren't in anything that could be read. With them, the tank's 13 teeth and links of 137 mm, 2000
	/// rpm in fifth are the 50 km/h that it is known for. Also elevation speed, and 7 shells a minute.</para>
	/// <para>Model: one with belts and all, and another for the turret.</para>
	/// </remarks>
	static VehicleDefinition T55 => new()
	{
		Name = "tank_t55",
		Title = "T-55 Tank",

		Shape = new()
		{
			Path = $"{DrivableModels}/military_tank_t55.mdl",
			Pieces = ModelPieces( "military_tank_t55", ["_base"] ),
			Yaw = -90,
			Offset = new( 0, 0, 0.85f ),

			Mass = 36000,
			// The game has no health for a tank. Five rockets of an RPG-7 destroy this one.
			Health = 3500,
			BulletDamageScale = 0,
			Wreck =
			[
				new( $"{VehicleModels}/military_tank_t55_gib01.mdl" ),
				new( $"{VehicleModels}/military_tank_t55_gib08.mdl" ),
				.. new[] { 2, 3, 4, 5, 6, 7, 9, 11 }
					.Select( i => new VehicleShape.Fragment( $"{VehicleModels}/military_tank_t55_gib{i:00}.mdl" ) )
			],

			GroundClearance = 16.7f,

			Tracks = new()
			{
				Path = $"{DrivableModels}/military_tank_t55_tracks.mdl",
				LinkTriangles = (20, 36),
				RoadWheels = WheelRow( y: 57.4f, z: 20.47f, x: [81.24f, 31.4f, -5.83f, -42.49f, -78.32f] ),
				RoadWheelRadius = 17.5f,
				RoadWheelWidth = 18.8f,
				Sprocket = new( -110.67f, 57.4f, 31.51f ),
				SprocketRadius = 14.83f,
				SprocketTeeth = 13,
				Idler = new( 116.34f, 57.4f, 36.1f ),
				IdlerRadius = 10.72f,
				BeltWidth = 22.8f
			},

			Turret = new()
			{
				Path = $"{DrivableModels}/military_tank_t55_turret.mdl",
				Pieces =
				[
					new( $"{VehicleModels}/military_tank_t55_tower.mdl" )
					{
						// The model's own machine gun. A better one goes in its place.
						ExcludedBoxes =
						[
							Box( new( -17.3f, -25.6f, 105.6f ), new( -7.5f, -18.8f, 114.4f ) ),
							Box( new( -9, -24.9f, 105.9f ), new( 38, -20.5f, 115 ) ),
							Box( new( -5, -25, 111.4f ), new( 1.3f, -19.5f, 112.4f ) ),
							Box( new( -8, -19.9f, 106.4f ), new( 1.8f, -9.2f, 113.6f ) )
						]
					}
				],
				// Starts at the deck, so that nothing gets through between the hull and the turret.
				DomeProfile = [(57, 53), (57, 64), (54, 78), (40, 92), (28, 98)],
				Trunnion = new( 44, -1.85f, 78.6f ),
				Muzzle = new( 235.6f, -1.85f, 78.6f ),
				BarrelStartX = 67,
				CoaxialMuzzle = new( 61, -18.5f, 77.2f ),
				CoaxialParts = [new( null, new( 52, -18.5f, 77.1f ), Vector3.Forward, 3, 12 )],

				RoofGun = new()
				{
					HatchCenter = new( -21.9f, -23.4f, 97.8f ),
					RingRadius = 21,
					LidHinge = new( -33.2f, -22, 99.8f ),
					MaxLidHeight = 101.6f,
					OriginalGun = Box( new( -22, -40, 102.8f ), new( 42, -8, 121 ) ),
					ElevatingPieces = [T55RoofDshk.GetTiltingPiece()],
					Trunnion = new( -6.1f, -22.7f, 111.2f ),
					Muzzle = T55RoofDshk.Muzzle,
					LeftHand = T55RoofDshk.LeftHand,
					RightHand = T55RoofDshk.RightHand,
					Ejector = T55RoofDshk.Ejector
				}
			},

			SteeringWheel = new( 88, 25, 46 ),
			SteeringColumn = HiddenLeverColumn,
			SteeringWheelRadius = HiddenLeverRadius
		},

		MassCenter = new( 1, 0, 38 ),
		Horsepower = 581,
		DrivetrainEfficiency = 0.85f,
		MaxRpm = 2000,
		ShiftRpm = 1900,
		Cylinders = 12,
		IsDiesel = true,
		Gears = [6, 2.8f, 2, 1.43f, 0.9f],
		// There is no torque converter. A diesel pulls this much harder when it turns slowly, which gets the tank up its 32 degree hill.
		StallTorqueRatio = 1.2f,
		// The final drive, with the gears that bring the engine's speed up before the gearbox.
		AxleRatio = 6.706f * 0.7f,
		DriveWheelRadius = 11.16f,

		TopSpeedMph = 31,
		ReverseSpeedMph = 4.7f,
		// It turns about the track that stands still.
		TurningCircleFeet = 17.3f,
		Braking = 0.4f,
		RollingResistance = 0.04f,
		DragArea = 6.5f,

		RoofHeight = 100,
		Driver = Seat.On( 56, 25, 30, 20 ) with { Periscope = new( 84, 25, 72 ) },
		Passengers = [Seat.OnRoof( -92, 66, 64 ), Seat.OnRoof( -92, -66, 65.3f ), Seat.OnRoof( -52, -66, 65.3f )],

		Turret = new()
		{
			TraverseSpeed = 15,
			ElevationSpeed = 4.5f,
			PitchRange = new( -5, 18 ),
			// Over the two fuel drums.
			RearSectorYaw = 155,
			RearMinPitch = 6,
			Gunner = Seat.On( 10, 22, 38, 20 ) with { Periscope = new( 13, 25.5f, 106 ) },
			Sight = new( 63, 14.6f, 81 ),
			Zoom = 3.5f,
			// The blast is that of the game's artillery, whose shells are as big.
			MainGun = Cannon( "100 mm gun", capacity: 43, reloadTime: 8.6f, damage: 250 ) with
			{
				BlastRadius = 450, ShellSpeed = 900, PiercingDamage = 1400, Spread = 0.0005f, RecoilImpulse = 22000
			},
			CoaxialGun = PkMachineGun( 3500 ),
			// High enough to see over the gun, and far enough back for its grips.
			RoofGunner = Seat.InHatch( -28, -23.4f, 62 ),
			RoofGun = DshkMachineGun( 300 )
		},

		// Both are to the right of the middle.
		Headlight = new( 99, -10.9f, 60.6f ),
		RightHeadlight = new( 99, -19.8f, 60.6f ),
		Exhaust = new( new( -63, 71, 56 ), new( -0.3f, 1, 0.1f ) )
	};

	static PlacedGun T55RoofDshk => TripodDshk.PlaceAt( -17, -22.7f, 111.5f );
}
