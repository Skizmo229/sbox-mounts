using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The ZSU-57-2: two anti-aircraft guns on the hull of a T-54 with one road wheel less.</summary>
	/// <remarks>
	/// <para>Sources: Wikipedia (weight, 520 hp at 2000 rpm, top speed, a 30 degree hill, a 0.8 m wall and a 2.7 m trench, elevation from
	/// -5 to 85 degrees, 36 degrees of traverse and 20 of elevation a second, 240 shots a minute, 300 shells at 1000 m/s, clips of four,
	/// how far the barrels slide back). Firing for long, its loaders keep up with 100 to 140 shots a minute. Two seconds for the next clips
	/// make that 120.</para>
	/// <para>The gears are the T-55's, which go with the same top speed, engine speed and tracks.</para>
	/// <para>Estimates: shell damage, the gunsight, how well its thin steel holds.</para>
	/// <para>Model: the turret turns about the same point as the hull, and has seats for the gunner and the commander, and the shells in
	/// their racks.</para>
	/// </remarks>
	static VehicleDefinition Zsu57 => new()
	{
		Name = "tank_zsu57",
		Title = "ZSU-57-2",

		Shape = new()
		{
			Path = $"{DrivableModels}/military_zsu_57.mdl",
			Pieces = ModelPieces( "military_zsu_57", ["_base"] ),
			Yaw = -90,
			Offset = new( 0, 0, 0.85f ),

			Mass = 28100,
			// Steel of 8 to 15 mm, about as good as the M113's aluminum.
			Health = 2500,
			BulletDamageScale = 0.1f,
			Wreck = [new( $"{VehicleModels}/military_zsu_57_gib01.mdl" ), new( $"{VehicleModels}/military_zsu_57_gib02.mdl" )],

			GroundClearance = 16.7f,

			Tracks = new()
			{
				Path = $"{DrivableModels}/military_zsu_57_tracks.mdl",
				LinkTriangles = (20, 36),
				RoadWheels = WheelRow( y: 57.4f, z: 20.47f, x: [92.24f, 42.4f, -9.56f, -63.61f] ),
				RoadWheelRadius = 17.5f,
				RoadWheelWidth = 18.8f,
				Sprocket = new( -99.67f, 57.4f, 31.51f ),
				SprocketRadius = 14.83f,
				SprocketTeeth = 13,
				Idler = new( 127.34f, 57.4f, 36.1f ),
				IdlerRadius = 10.72f,
				BeltWidth = 22.8f
			},

			Turret = new()
			{
				Path = $"{DrivableModels}/military_zsu_57_turret.mdl",
				Pieces = ModelPieces( "military_zsu_57", ["_tower"] ),
				DomeProfile = [(60, 60), (60, 80), (55, 96), (46, 110)],
				FloorHeight = 68,
				// The turret's front, which reaches further than its round part, and the basket for empty cases.
				ArmorPlates =
				[
					Box( new( 56, -50, 68 ), new( 73, 50, 96 ) ),
					Box( new( -78, -38, 74 ), new( -59, 38, 99 ) )
				],
				Trunnion = new( 42, 0, 89.57f ),
				Muzzle = new( 229.8f, 10.72f, 84.95f ),
				SecondMuzzle = new( 229.8f, -10.72f, 84.95f ),
				BarrelParts = MirrorBoxes( Box( new( 67, 5, 79.3f ), new( 231, 16.5f, 91 ) ) ),
				// The guns with their trays, the discs that they hang on, and what holds the barrels together.
				ElevatingParts =
				[
					.. MirrorBoxes( Box( new( 19.8f, 4.6f, 76.2f ), new( 95, 36, 91.6f ) ),
						Box( new( 25, 4, 71 ), new( 59, 8, 107 ) ) ),
					Box( new( 78, -7, 82 ), new( 87, 7, 87 ) )
				]
			},

			SteeringWheel = new( 102, 22, 46 ),
			SteeringColumn = HiddenLeverColumn,
			SteeringWheelRadius = HiddenLeverRadius
		},

		MassCenter = new( 13, 0, 40 ),
		Horsepower = 520,
		DrivetrainEfficiency = 0.85f,
		MaxRpm = 2000,
		ShiftRpm = 1900,
		Cylinders = 12,
		IsDiesel = true,
		Gears = [6, 2.8f, 2, 1.43f, 0.9f],
		StallTorqueRatio = 1.2f,
		AxleRatio = 6.706f * 0.7f,
		DriveWheelRadius = 11.16f,

		TopSpeedMph = 31,
		ReverseSpeedMph = 4.7f,
		TurningCircleFeet = 17.3f,
		Braking = 0.4f,
		RollingResistance = 0.04f,
		DragArea = 7,

		RoofHeight = 111,
		Driver = Seat.On( 70, 22, 30, 20 ) with { Periscope = new( 95, 21, 70 ) },

		Turret = new()
		{
			TraverseSpeed = 36,
			ElevationSpeed = 20,
			PitchRange = new( -5, 85 ),
			// Over the guard of the headlight.
			FrontSectorYaw = 28,
			FrontMinPitch = -3.3f,
			RecoilLength = 13.8f,
			RecoilReturnTime = 0.35f,
			Gunner = Seat.On( -3, 25.4f, 84, 67.5f ) with { IsOutside = true },
			Sight = new( 62, 22, 97 ),
			Zoom = 3,
			MainGun = new( "57 mm guns", "Weapon_Turrets_SPG9.Single", "vietnam_turrets_muzzleflash_dshk" )
			{
				LoadSound = "Weapon_Foley_Turrets_SPG9.Cycle",
				Capacity = 300, RoundsPerLoad = 8, ReloadTime = 2, FireRate = 4,
				Damage = 110, BlastRadius = 200, ShellSpeed = 1000, Spread = 0.001f, RecoilImpulse = 4500,
				ShellModel = "models/weapons/shells/m40rr_shell.mdl", ExplosionType = "underbarrelgrenade", ShellsGlow = true
			},
			// The commander, a loader beside each gun, and whoever sets the sights.
			Crew =
			[
				Seat.On( -3, -25.4f, 84, 67.5f ) with { IsOutside = true },
				Seat.InHatch( 25, 35.5f, 67.5f ) with { Yaw = -30 },
				Seat.InHatch( 25, -35.5f, 67.5f ) with { Yaw = 30 },
				Seat.InHatch( -27, 22, 67.5f )
			]
		},

		Headlight = new( 103, 57.3f, 62.7f ),
		RightHeadlight = new( 109, -27, 64 ),
		Exhaust = new( new( -52, 71, 57.5f ), new( -0.3f, 1, 0.1f ) )
	};
}
