using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>
	/// The M107, the US Army's 175 mm self-propelled gun in Vietnam from 1966: a long gun on an open mount at the back of a light tracked
	/// hull, firing high explosive shells some 20 miles.
	/// </summary>
	/// <remarks>
	/// <para>Sources: AFV Database (28.2 t, a diesel of 405 hp at 2300 rpm, four gears forward, 34 mph, a 60% hill, a 40 in wall, an 84 in
	/// trench, 17.4 in clearance, a 24 ft turning circle, 30 degrees of traverse each way at 8 degrees a second, elevation from -2 to 65
	/// degrees at 6 a second, two shells on board, who rides where); Federation of American Scientists (a shell of 66.6 kg at 914 m/s);
	/// Wikipedia (one shot a minute at the quickest). The gun's recoil is 28 to 70 in by how high it points. This has the 28 in that it
	/// keeps to at the top.</para>
	/// <para>Estimates: gear ratios, reverse speed, shell damage and recoil, how long the spade takes and what it leaves of the recoil, the
	/// gunsight.</para>
	/// <para>Differs: MCV has no gun this big that fires. This one has the recoilless rifle's sound, together with that of the guns that
	/// are heard far away before the game's artillery strike. It comes down level for its next shell, because the model's loading tray
	/// never goes up with the gun: it is behind the breech in the game's level gun, and swung aside in the two raised ones, by 35 and 45
	/// degrees.</para>
	/// <para>Model: a hull with the belts and wheels in it, and the gun on its mount. It is about as big as the real one, with the bottom
	/// of the belts 2 in above its origin. The rear road wheels are also the idlers. How the spade goes down is from the game's two models
	/// of the hull, with the spade up for driving and dug in.</para>
	/// </remarks>
	static VehicleDefinition M107 => new()
	{
		Name = "tank_m107",
		Title = "M107 175 mm gun",

		Shape = new()
		{
			Path = $"{DrivableModels}/military_spg_m107.mdl",
			// The hull with its spade up.
			Pieces = ModelPieces( "military_spg_m107", ["_base_mounted"] ),
			Yaw = 90,
			Offset = new( 0, 0, -1.97f ),

			Mass = 28200,
			// 13 mm of aluminum in front of the driver, and nothing round the gun's crew.
			Health = 2500,
			BulletDamageScale = 0.15f,
			Wreck = GibWreck( "military_spg_m107_gib", 18, format: "00" ),

			GroundClearance = 18.8f,

			Tracks = new()
			{
				Path = $"{DrivableModels}/military_spg_m107_tracks.mdl",
				LinkTriangles = (28, 16),
				RoadWheels = WheelRow( y: 49.7f, z: 22.41f, x: [23.92f, -20.6f, -66.06f, -110.12f, -155.58f] ),
				RoadWheelRadius = 20.36f,
				// With the caps on the hubs, which stand out further than the belt.
				RoadWheelWidth = 19.8f,
				Sprocket = new( 60.82f, 49.86f, 35.48f ),
				SprocketRadius = 16.94f,
				SprocketTeeth = 9,
				BeltWidth = 21.6f
			},

			Turret = new()
			{
				Path = $"{DrivableModels}/military_spg_m107_turret.mdl",
				Pieces = ModelPieces( "military_spg_m107", ["_cannon"] ),
				// The middle of the mount's round base.
				RingCenter = new( -117.47f, 0, 60.03f ),
				DomeProfile = [(47.6f, 58.8f), (47.6f, 60.03f)],
				FloorHeight = 60.03f,
				// The trunnions are 11 in below the line of the barrel.
				Trunnion = new( -101.25f, 0, 101.1f ),
				Muzzle = new( 350.36f, 0, 112.33f ),
				BarrelParts = [Box( new( -135.59f, -12.17f, 100.21f ), new( 350.41f, 12.17f, 124.56f ) )],
				// The cradle with its cylinders, and the breech.
				ElevatingParts =
				[
					Box( new( -205.33f, -15.74f, 68.99f ), new( 31.7f, 15.74f, 126.43f ) ),
					Box( new( -98.37f, -18.63f, 96.6f ), new( -5.01f, 18.63f, 123.94f ) ),
					Box( new( -193.39f, -18.7f, 65.68f ), new( -136.26f, 4.11f, 132.29f ) )
				],
				Tray = Box( new( -205.34f, -7.09f, 65.67f ), new( -134.51f, 15.24f, 105.37f ) ),
				TrayPivot = new( -155.25f, 16.23f, 65.67f )
			},

			Spade = new()
			{
				Path = $"{DrivableModels}/military_spg_m107_spade.mdl",
				Moving = Box( new( -251.45f, -47.13f, 28.7f ), new( -189.75f, 47.13f, 86.3f ) ),
				// The hook for a tow and its frame, the ends of the hinge, and the plate that all of these are on.
				Fixed =
				[
					Box( new( -197.1f, -1.1f, 30.6f ), new( -189.7f, 1.1f, 37.4f ) ),
					Box( new( -203.1f, -20.3f, 43.4f ), new( -189.7f, 20.3f, 58.9f ) ),
					.. MirrorBoxes( Box( new( -193, 33.9f, 29.3f ), new( -190.3f, 37.7f, 32.1f ) ) ),
					Box( new( -190.4f, -47.2f, 28.7f ), new( -189.7f, 47.2f, 60 ) )
				],
				CylinderBox = Box( new( -222.26f, 37.99f, 47.69f ), new( -180.16f, 45.24f, 73.92f ) ),
				RodBox = Box( new( -233.32f, 39.95f, 59.06f ), new( -201.64f, 43.08f, 80.01f ) ),
				Hinge = new( -191.58f, 0, 30.79f ),
				CylinderPivot = new( -182.52f, 41.51f, 49.78f ),
				RodPin = new( -232.44f, 41.41f, 78.63f ),
				LoweredAngle = 59.44f,
				LoweredEdge = new( -239.2f, 0, -10.97f ),
				Solids =
				[
					Box( new( -247.2f, -47.2f, 48.7f ), new( -225.6f, 47.2f, 80.3f ) ),
					Box( new( -233.5f, -35.7f, 32.3f ), new( -192.8f, 35.7f, 61.3f ) )
				]
			},

			SteeringWheel = new( 0, 20.65f, 45 ),
			SteeringColumn = HiddenLeverColumn,
			SteeringWheelRadius = HiddenLeverRadius
		},

		// Between the engine at the front and the gun at the back.
		MassCenter = new( -55, 0, 48 ),
		Horsepower = 405,
		// The fan and the torque converter take the rest of the power.
		DrivetrainEfficiency = 0.7f,
		MaxRpm = 2300,
		ShiftRpm = 2200,
		Cylinders = 8,
		IsTwoStroke = true,
		IsDiesel = true,
		Gears = [5.5f, 2.8f, 1.6f, 1],
		StallTorqueRatio = 2.5f,
		AxleRatio = 5.88f,
		// Nine links of 10.21 in to a turn.
		DriveWheelRadius = 14.62f,

		TopSpeedMph = 34,
		ReverseSpeedMph = 8,
		TurningCircleFeet = 24,
		Braking = 0.4f,
		// Belts with rubber pads, like the M113's.
		RollingResistance = 0.03f,
		DragArea = 8,

		RoofHeight = 137,
		// Under the hatch with three periscopes, left of the engine.
		Driver = Seat.On( -0.2f, 20.65f, 34, 21 ) with { Periscope = new( 14, 20.65f, 71 ) },
		// The two loaders, on the seats at the back, facing the gun.
		Passengers =
		[
			Seat.On( -142.6f, -48.15f, 72.77f, 44.7f, 29, 90 ) with { IsOutside = true },
			Seat.On( -160.6f, -48.15f, 72.77f, 44.7f, 29, 90 ) with { IsOutside = true }
		],

		Turret = new()
		{
			TraverseSpeed = 8,
			ElevationSpeed = 6,
			PitchRange = new( -2, 65 ),
			YawRange = new( -30, 30 ),
			RecoilLength = 28,
			RecoilReturnTime = 2,
			TrayStowedYaw = -45,
			// The little seat on the left of the mount, by the trunnion.
			Gunner = Seat.On( -96.1f, 36.6f, 84, 72.5f ) with { IsOutside = true },
			// The telescope, out on the left where the cradle's cylinders don't fill the view.
			Sight = new( -88, 33, 114 ),
			Zoom = 4,
			IsOpenSight = true,
			MainGun = Cannon( "175 mm gun", capacity: 2, reloadTime: 60, damage: 600 ) with
			{
				BoomSound = "Airstrike.IncomingCannon", BlastRadius = 1000, ShellSpeed = 914, PiercingDamage = 3000, Spread = 0.0005f,
				RecoilImpulse = 30000
			},
			// The assistant gunner, on the platform on the right of the mount.
			Crew = [Seat.InHatch( -96.6f, -33.7f, 72.5f )]
		},

		Headlight = new( 56, 47.55f, 65.5f ),
		RightHeadlight = new( 56, -47.55f, 65.5f ),
		Exhaust = new( new( 20, -40, 74 ), new( 0, -0.3f, 1 ) )
	};
}
