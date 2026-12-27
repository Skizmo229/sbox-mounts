using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The M50 Ontos: six 106 mm recoilless rifles on a small tracked hull, which the Marines had in Vietnam.</summary>
	/// <remarks>
	/// <para>Sources: AFV Database (8,641 kg, a gasoline engine of 145 hp at 3400 rpm, three gears with a torque converter, 30 mph, a 60%
	/// hill, a 54 in trench, a 28 in wall, on which this one gets stuck, 14.6 in clearance, an 18 ft turning circle, 40 degrees of traverse
	/// each way, elevation from -10 to 20 degrees, both by hand, the order that the rifles are best fired in, 18 shells, 1,000 rounds for
	/// the machine gun).</para>
	/// <para>The rifles do what the jeep's does. Somebody had to get out to load them, so all six are loaded together once the last is
	/// fired. The .50s on four of them, which were for finding the range, don't fire.</para>
	/// <para>Estimates: loading time, reverse speed, how fast the rifles are cranked, gear ratios.</para>
	/// <para>Model: the rifles, their arms and the machine gun are in one model with the turret. The last road wheels are the idlers
	/// too.</para>
	/// </remarks>
	static VehicleDefinition Ontos => new()
	{
		Name = "tank_ontos",
		Title = "M50 Ontos",

		Shape = new()
		{
			Path = $"{DrivableModels}/military_m50_ontos.mdl",
			Pieces = ModelPieces( "military_m50_ontos", ["_base"] ),
			Yaw = 90,
			Offset = new( 0, 0, 0.14f ),

			Mass = 8641,
			Health = 2000,
			BulletDamageScale = 0.1f,
			Wreck = CharredWreck( "military_m50_ontos" ),

			GroundClearance = 14.6f,

			Tracks = new()
			{
				Path = $"{DrivableModels}/military_m50_ontos_tracks.mdl",
				LinkTriangles = (12, 0),
				BandTriangles = 20,
				RoadWheels = WheelRow( y: 37, z: 11.45f, x: [63.82f, 32.48f, 1.16f, -33.02f] ),
				RoadWheelRadius = 10.57f,
				RoadWheelWidth = 12.4f,
				Sprocket = new( 83.42f, 37, 27.1f ),
				SprocketRadius = 9.85f,
				// The real sprocket had 15. The bars of the game's belts are a little further apart.
				SprocketTeeth = 12,
				BeltWidth = 16
			},

			Turret = new()
			{
				Path = $"{DrivableModels}/military_m50_ontos_turret.mdl",
				Pieces = ModelPieces( "military_m50_ontos", ["_tower"] ),
				RingCenter = new( 0, 0, 64.8f ),
				DomeProfile = [(18.5f, 64.8f), (16.5f, 73.9f)],
				// The shield of the machine gun.
				ArmorPlates = [Box( new( 14, -14.8f, 79.9f ), new( 18, 14.8f, 97.5f ) )],
				Trunnion = new( 0, 0, 69.96f ),
				Muzzle = new( 99.7f, 0, 73.9f ),
				// Numbered 1 to 6 clockwise as seen from behind, from the lowest on the left, they fire in the order 1, 6, 2, 5, 3, 4.
				Muzzles =
				[
					new( 99.7f, 44.75f, 65.2f ),
					new( 99.7f, -44.8f, 65.2f ),
					new( 99.7f, 41.45f, 78.5f ),
					new( 99.7f, -41.5f, 78.5f ),
					new( 99.7f, 24.2f, 78.1f ),
					new( 99.7f, -24.2f, 78.1f )
				],
				// The rifles with their arms, the shaft and beam between those, and the machine gun on its fork.
				ElevatingParts =
				[
					.. MirrorBoxes( Box( new( -42, 16.8f, 59 ), new( 100.5f, 54.5f, 90 ) ) ),
					Box( new( -6.5f, -16.7f, 69.5f ), new( 10, 16.7f, 78 ) ),
					Box( new( -14, -6.5f, 77 ), new( 57, 6.5f, 89 ) )
				],
				CoaxialMuzzle = new( 55.7f, 0, 81 )
			},

			SteeringWheel = new( 44, 12.7f, 44 ),
			SteeringColumn = HiddenLeverColumn,
			SteeringWheelRadius = HiddenLeverRadius
		},

		// The engine is at the front on the right.
		MassCenter = new( 14, 0, 36 ),
		Horsepower = 145,
		DrivetrainEfficiency = 0.7f,
		MaxRpm = 3400,
		ShiftRpm = 3200,
		Cylinders = 6,
		// First gear is low enough for the hill and the wall.
		Gears = [4.4f, 2, 1],
		StallTorqueRatio = 2.5f,
		AxleRatio = 6.31f,
		DriveWheelRadius = 9.36f,

		TopSpeedMph = 30,
		ReverseSpeedMph = 8,
		TurningCircleFeet = 18,
		Braking = 0.45f,
		RollingResistance = 0.03f,
		DragArea = 5,

		RoofHeight = 88,
		// Under a hatch with periscopes.
		Driver = Seat.On( 28, 12.7f, 25, 15 ) with { Periscope = new( 48, 12.7f, 66 ) },
		// The loader, by the ammunition behind the doors at the back.
		HoldSeats = [Seat.On( -26, 12, 36, 18, yaw: 180 )],
		HoldHatch = Box( new( -50, -22, 20 ), new( -38, 22, 60 ) ),

		Turret = new()
		{
			TraverseSpeed = 14,
			ElevationSpeed = 8,
			PitchRange = new( -10, 20 ),
			YawRange = new( -40, 40 ),
			// Recoilless rifles throw as much out behind them as ahead.
			RecoilLength = 0,
			Gunner = Seat.On( -10, 0, 27, 15 ) with { Periscope = new( 20, -9, 80 ) },
			Sight = new( 21, -9, 80 ),
			Zoom = 4,
			MainGun = RecoillessRifle( "106 mm recoilless rifles", capacity: 18, reloadTime: 40 ) with { RoundsPerLoad = 6, FireRate = 3 },
			CoaxialGun = new( ".30 cal machine gun", "Weapon_M1919A6.Single", "vietnam_muzzleflash_machinegun_type4_tp" )
			{
				Capacity = 1000, RoundsPerLoad = 250, ReloadTime = 8, FireRate = 8,
				Damage = 45, Spread = 0.002f
			}
		},

		Headlight = new( 100.5f, 19.8f, 39.6f ),
		RightHeadlight = new( 100.5f, -19.8f, 39.6f ),
		// The end of the muffler.
		Exhaust = new( new( -14, -48, 42 ), new( -0.5f, -0.7f, 0.4f ) )
	};
}
