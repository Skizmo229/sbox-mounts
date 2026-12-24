using Source1.Mcv;
using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

/// <summary>The guns on tracks that aren't tanks: anti-aircraft guns, a long-range gun, an antitank gun and recoilless rifles.</summary>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The ZSU-57-2: two anti-aircraft guns on the hull of a T-54 with one road wheel less.</summary>
	/// <remarks>
	/// <para>From Wikipedia: its weight, engine (520 horsepower at 2000 rpm), top speed, the 30 degree hill, the 0.8 m wall and the 2.7 m
	/// trench, how far the guns go up and down (-5 to 85), how fast the turret turns them (36 and 20 degrees a second), their 240 shots a
	/// minute, 300 shells at 1000 m/s, the clips of four and how far the barrels slide back.</para>
	/// <para>Firing for long, its loaders keep up with 100 to 140 shots a minute. Two seconds for the next clips make that 120.</para>
	/// <para>The gears are the T-55's, which go with the same top speed, engine speed and tracks.</para>
	/// <para>Estimates: what a shell does, its gunsight and how well its thin steel holds.</para>
	/// <para>Model: in the game it only stands there, with the turret turning about the same point as the hull, seats for the gunner and
	/// the commander, and the shells in their racks.</para>
	/// </remarks>
	static VehicleDefinition Zsu57 => new()
	{
		Name = "tank_zsu57",
		Title = "ZSU-57-2",

		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/military_zsu_57.mdl",
			Pieces = Parts( "military_zsu_57", ["_base"] ),
			Yaw = -90,
			Offset = new( 0, 0, 0.85f ),

			Mass = 28100,
			// The steel is 8 to 15 mm thick, which is about as good as the M113's aluminum.
			Health = 2500,
			BulletDamage = 0.1f,
			Wreck = [new( $"{VehicleModels}/military_zsu_57_gib01.mdl" ), new( $"{VehicleModels}/military_zsu_57_gib02.mdl" )],

			Clearance = 16.7f,
			FrontWheel = new( 92.24f, 57.4f, 20.47f ),
			RearWheel = new( -63.61f, 57.4f, 20.47f ),
			WheelRadius = 20.47f,
			WheelWidth = 22.8f,

			Tracks = new()
			{
				Path = $"{VehicleModels}/drivable/military_zsu_57_tracks.mdl",
				Link = (20, 36),
				RoadWheels =
				[
					new( 92.24f, 57.4f, 20.47f ),
					new( 42.4f, 57.4f, 20.47f ),
					new( -9.56f, 57.4f, 20.47f ),
					new( -63.61f, 57.4f, 20.47f )
				],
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
				Path = $"{VehicleModels}/drivable/military_zsu_57_turret.mdl",
				Pieces = Parts( "military_zsu_57", ["_tower"] ),
				Dome = [(60, 60), (60, 80), (55, 96), (46, 110)],
				Floor = 68,
				// The turret's front, which reaches further than its round part, and the basket for empty cases.
				Plates =
				[
					new( new Vector3( 56, -50, 68 ), new Vector3( 73, 50, 96 ) ),
					new( new Vector3( -78, -38, 74 ), new Vector3( -59, 38, 99 ) )
				],
				Trunnion = new( 42, 0, 89.57f ),
				Muzzle = new( 229.8f, 10.72f, 84.95f ),
				OtherMuzzle = new( 229.8f, -10.72f, 84.95f ),
				Barrels = BothSides( new BBox( new Vector3( 67, 5, 79.3f ), new Vector3( 231, 16.5f, 91 ) ) ),
				// The guns with their trays, the discs that they hang on, and what holds the barrels together.
				Tilting =
				[
					.. BothSides( new BBox( new Vector3( 19.8f, 4.6f, 76.2f ), new Vector3( 95, 36, 91.6f ) ),
						new BBox( new Vector3( 25, 4, 71 ), new Vector3( 59, 8, 107 ) ) ),
					new( new Vector3( 78, -7, 82 ), new Vector3( 87, 7, 87 ) )
				]
			},

			// The driver steers with levers that nobody can see. These values only place the driver's hands.
			SteeringWheel = new( 102, 22, 46 ),
			SteeringColumn = new( 0.8f, 0, -0.6f ),
			SteeringWheelRadius = 7
		},

		MassCenter = new( 13, 0, 40 ),
		Horsepower = 520,
		WheelPower = 0.85f,
		IsDiesel = true,
		MaxRpm = 2000,
		Cylinders = 12,
		ShiftRpm = 1900,
		Gears = [6, 2.8f, 2, 1.43f, 0.9f],
		Stall = 1.2f,
		TyreRadius = 11.16f,
		AxleRatio = 6.706f * 0.7f,

		TopSpeed = 31,
		ReverseSpeed = 4.7f,
		TurningCircle = 17.3f,
		Braking = 0.4f,
		RollingResistance = 0.04f,
		DragArea = 7,

		Roof = 111,
		Driver = Seat.On( 70, 22, 30, 20 ) with { Periscope = new( 95, 21, 70 ) },

		Turret = new()
		{
			TurnSpeed = 36,
			TiltSpeed = 20,
			Pitch = new( -5, 85 ),
			// Pointing ahead, the guns have to stay above the guard of the headlight.
			FrontYaw = 28,
			FrontPitch = -3.3f,
			Recoil = 13.8f,
			ReturnTime = 0.35f,
			// The gunner sits on the left one of the turret's two seats, with the sights in front.
			Gunner = Seat.On( -3, 25.4f, 84, 67.5f ) with { IsOutside = true },
			Sight = new( 62, 22, 97 ),
			Zoom = 3,
			Main = new( "57 mm guns", "Weapon_Turrets_SPG9.Single", "vietnam_turrets_muzzleflash_dshk" )
			{
				LoadSound = "Weapon_Foley_Turrets_SPG9.Cycle",
				Capacity = 300, Load = 8, LoadTime = 2, FireRate = 4,
				Damage = 110, BlastRadius = 200, ShellSpeed = 1000, Spread = 0.001f, Kick = 4500,
				ShellModel = "models/weapons/shells/m40rr_shell.mdl", BlastFamily = "underbarrelgrenade", ShellsGlow = true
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
		OtherHeadlight = new( 109, -27, 64 ),
		Exhaust = new( new( -52, 71, 57.5f ), new( -0.3f, 1, 0.1f ) )
	};

	/// <summary>The M42 Duster: two 40 mm Bofors guns in a turret that is open on top, on the hull of an M41 tank.</summary>
	/// <remarks>
	/// <para>From Wikipedia and Inetres: its weight, engine (500 horsepower, cooled by air and running on gasoline), its two gears, top
	/// speed (45 mph), the 60% hill, its 17.3 inch clearance, how far the guns go up and down (-3 to 85 degrees) and how fast (25 degrees a
	/// second), how fast the turret turns (40), their 120 shots a minute each at 875 m/s and its 480 shells.</para>
	/// <para>Its loaders keep the hoppers of seven topped up with clips of four. Here that is 14 shots and then two seconds.</para>
	/// <para>Estimates: the engine speed, the ratios of the gears, how fast it backs up and turns, how far the barrels slide back, what a
	/// shell does, how well its thin steel holds, how far the machine gun on the turret's rim turns and how many rounds there are for
	/// it.</para>
	/// <para>Model: in the game it only stands there, as one model with its wheels and belts and another for the turret. The turret has the
	/// guns 20 degrees up and ring sights on arms beside them. Below 7 degrees, the ends of the guns' recoil cylinders go into the front of
	/// its wall. The sprocket has twelve teeth, for the model's links of 6.3 inches. It has no wreck of its own.</para>
	/// </remarks>
	static VehicleDefinition M42 => new()
	{
		Name = "tank_m42",
		Title = "M42 Duster",

		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/military_spg_m42.mdl",
			Pieces = Parts( "military_spg_m42", ["_base"] ),
			// The model faces backwards.
			Yaw = 180,

			Mass = 22500,
			// The steel is 9 to 25 mm thick.
			Health = 2500,
			BulletDamage = 0.1f,
			Wreck = [.. Charred( "military_spg_m42_base" ), .. Charred( "military_spg_m42_tower" )],

			Clearance = 17.3f,
			FrontWheel = new( 54.2f, 57, 16.78f ),
			RearWheel = new( -85.4f, 57, 16.78f ),
			WheelRadius = 16.78f,
			WheelWidth = 22.8f,

			Tracks = new()
			{
				Path = $"{VehicleModels}/drivable/military_spg_m42_tracks.mdl",
				// Each link has a pad in its middle as well.
				Link = (20, 8),
				OtherPlate = 16,
				RoadWheels =
				[
					new( 54.2f, 57, 16.78f ),
					new( 19.28f, 57, 16.78f ),
					new( -15.6f, 57, 16.78f ),
					new( -50.47f, 57, 16.78f ),
					new( -85.4f, 57, 16.78f )
				],
				RoadWheelRadius = 14.31f,
				RoadWheelWidth = 16,
				WheelsOnArms = true,
				Sprocket = new( -122.14f, 56, 35.19f ),
				SprocketRadius = 14.07f,
				SprocketTeeth = 12,
				Idler = new( 82.09f, 56.44f, 33.67f ),
				IdlerRadius = 12.9f,
				BeltWidth = 22.8f
			},

			Turret = new()
			{
				Path = $"{VehicleModels}/drivable/military_spg_m42_turret.mdl",
				Pieces = [new( $"{VehicleModels}/military_spg_m42_tower.mdl" ) { Without = OldBrowningMaterial }],
				Dome = [(50.3f, 66), (50.3f, 100)],
				Floor = 69.6f,
				// The two tall shields at the turret's front.
				Plates = BothSides( new BBox( new Vector3( 4, 10.5f, 104 ), new Vector3( 40, 26, 132.2f ) ) ),
				Trunnion = new( -7.6f, 0, 93.6f ),
				Muzzle = new( 115.35f, 5.17f, 93.98f ),
				OtherMuzzle = new( 115.35f, -5.17f, 93.98f ),
				Raised = 20.15f,
				// The guns, and what goes up and down with them: their cradle with the hoppers on top, the chutes for empty cases under the
				// back of the cradle, and the sights on arms at both sides.
				Barrels = BothSides( new BBox( new Vector3( 14.5f, 0.6f, 98.5f ), new Vector3( 109, 9.9f, 139.5f ) ) ),
				Tilting =
				[
					new( new Vector3( -27, -11.8f, 85.5f ), new Vector3( 46, 11.8f, 123.5f ) ),
					new( new Vector3( -22, -9.9f, 83.5f ), new Vector3( 20, 9.9f, 111 ) ),
					new( new Vector3( -31.5f, -8, 80 ), new Vector3( -17.5f, 8, 93.5f ) ),
					new( new Vector3( -3, -48.5f, 100 ), new Vector3( 17.5f, -9, 125 ) ),
					new( new Vector3( -5, 9, 100 ), new Vector3( 10, 43, 135 ) )
				],

				// The .50 cal on a post outside the turret's wall. The post turns, and the cradle on it goes up and down.
				Top = new()
				{
					Hatch = new( 9.8f, -57, 105.5f ),
					Radius = 7,
					LidTop = 105.5f,
					Hinge = new( 9.8f, -57, 105.5f ),
					Gun = new( new Vector3( 5.5f, -60.5f, 119.9f ), new Vector3( 15.5f, -53.5f, 124.2f ) ),
					Added = [DusterGun.Tilting()],
					Trunnion = new( 10.3f, -56.85f, 122.5f ),
					Muzzle = DusterGun.Muzzle,
					LeftHand = DusterGun.LeftHand,
					RightHand = DusterGun.RightHand,
					Ejector = DusterGun.Ejector
				}
			},

			// The driver steers with levers that nobody can see. These values only place the driver's hands.
			SteeringWheel = new( 50, 22.3f, 50 ),
			SteeringColumn = new( 0.8f, 0, -0.6f ),
			SteeringWheelRadius = 7
		},

		MassCenter = new( -8, 0, 38 ),
		Horsepower = 500,
		// The fan and the torque converter take the rest of the power.
		WheelPower = 0.7f,
		MaxRpm = 2800,
		Cylinders = 6,
		ShiftRpm = 2700,
		Gears = [4, 1],
		Stall = 2.5f,
		TyreRadius = 12.09f,
		AxleRatio = 4.48f,

		TopSpeed = 45,
		ReverseSpeed = 10,
		TurningCircle = 19,
		Braking = 0.4f,
		RollingResistance = 0.04f,
		DragArea = 7,

		Roof = 105,
		// The driver sits at the front on the left, with the commander on the right.
		Driver = Seat.On( 36, 22.3f, 38, 21 ) with { Periscope = new( 57, 22.3f, 75 ) },
		Passengers = [Seat.On( 36, -17.4f, 38, 21 )],

		Turret = new()
		{
			TurnSpeed = 40,
			TiltSpeed = 25,
			Pitch = new( -3, 85 ),
			Recoil = 8,
			ReturnTime = 0.3f,
			// The gunner sits on the left one of the turret's two seats, behind the ring sight that stands upright.
			Gunner = Seat.On( -14, 34, 88, 69.6f ) with { IsOutside = true },
			Sight = new( -8, 34.9f, 122.3f ),
			Zoom = 1,
			IsOpenSight = true,
			Main = new( "40 mm guns", "Weapon_Turrets_SPG9.Single", "vietnam_turrets_muzzleflash_dshk" )
			{
				LoadSound = "Weapon_Foley_Turrets_SPG9.Cycle",
				Capacity = 480, Load = 14, LoadTime = 2, FireRate = 4,
				Damage = 80, BlastRadius = 160, ShellSpeed = 875, Spread = 0.0015f, Kick = 1200,
				ShellModel = "models/weapons/shells/gren.mdl", BlastFamily = "underbarrelgrenade", ShellsGlow = true
			},
			// The squad leader leans over the wall to the .50 cal, which turns as far as the squad leader reaches round it.
			TopGunner = Seat.InHatch( -15, -36, 69.6f ),
			Top = Browning( 1000 ),
			TopYaw = new( -80, 25 ),
			TopPitch = new( -10, 60 ),
			TopArmLength = 15,
			TopFloor = new( new Vector3( -34, -36, 69 ), new Vector3( -10, -14, 70 ) ),
			// A loader behind each gun.
			Crew = [Seat.InHatch( -29, 13, 69.6f ), Seat.InHatch( -29, -13, 69.6f )]
		},

		Headlight = new( 94, 31.85f, 59 ),
		OtherHeadlight = new( 94, -31.85f, 59 ),
		Exhaust = new( new( -132, 40, 36 ), new( -1, 0, -0.3f ) )
	};

	/// <summary>
	/// The M107, the US Army's 175 mm self-propelled gun in Vietnam from 1966: a long gun on an open mount at the back of a light tracked
	/// hull, firing high explosive shells some 20 miles.
	/// </summary>
	/// <remarks>
	/// <para>From the AFV Database: its weight (28.2 t), engine (405 horsepower at 2300 rpm, a diesel), four gears forward, top speed (34
	/// mph), the 60% hill, the 40 in wall, the 84 in trench, its 17.4 in clearance and 24 ft turning circle, how far the gun turns (30
	/// degrees each way) and goes up and down (-2 to 65 degrees) and how fast (8 and 6 degrees a second), its two shells on board and who
	/// rides where. From the FAS: the shell (66.6 kg at 914 m/s). From Wikipedia: one shot a minute at the quickest.</para>
	/// <para>The gun's recoil is 28 to 70 in by how high it points. This has the 28 in that it keeps to at the top.</para>
	/// <para>Estimates: the ratios of the gears, reverse, what a shell does and how hard it kicks, how long the spade takes and what it
	/// leaves of that kick, and the gunsight.</para>
	/// <para>MCV has no gun this big that fires. This one has the recoilless rifle's sound, together with that of the guns that are heard
	/// far away before the game's artillery strike.</para>
	/// <para>Model: in the game it only ever stands there, as a hull with the belts and wheels in it and the gun on its mount as a model of
	/// its own, about as big as the real one, with the bottom of the belts 2 in above its origin. The mount turns about the middle of its
	/// round base. The rear road wheels are also the idlers. How the spade goes down is from the game's two models of the hull, with the
	/// spade up for driving and dug in.</para>
	/// <para>The loading tray is behind the breech in the game's level gun and swung aside in its two raised ones, by 35 and 45 degrees,
	/// and never goes up with the gun. So here the gun comes down level for its next shell.</para>
	/// </remarks>
	static VehicleDefinition M107 => new()
	{
		Name = "tank_m107",
		Title = "M107 175 mm gun",

		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/military_spg_m107.mdl",
			// The hull with its spade up.
			Pieces = Parts( "military_spg_m107", ["_base_mounted"] ),
			Yaw = 90,
			Offset = new( 0, 0, -1.97f ),

			Mass = 28200,
			// There is aluminum 13 mm thick in front of the driver, and nothing round the gun's crew.
			Health = 2500,
			BulletDamage = 0.15f,
			Wreck =
			[
				.. Enumerable.Range( 1, 18 ).Select( i => new VehicleShape.Fragment( $"{VehicleModels}/military_spg_m107_gib{i:00}.mdl" ) )
			],

			Clearance = 18.8f,
			FrontWheel = new( 23.92f, 49.7f, 22.41f ),
			RearWheel = new( -155.58f, 49.7f, 22.41f ),
			WheelRadius = 22.41f,
			WheelWidth = 21.6f,

			Tracks = new()
			{
				Path = $"{VehicleModels}/drivable/military_spg_m107_tracks.mdl",
				Link = (28, 16),
				RoadWheels =
				[
					new( 23.92f, 49.7f, 22.41f ),
					new( -20.6f, 49.7f, 22.41f ),
					new( -66.06f, 49.7f, 22.41f ),
					new( -110.12f, 49.7f, 22.41f ),
					new( -155.58f, 49.7f, 22.41f )
				],
				RoadWheelRadius = 20.36f,
				// The width with the caps on the wheels' hubs, which stand out further than the belt.
				RoadWheelWidth = 19.8f,
				Sprocket = new( 60.82f, 49.86f, 35.48f ),
				SprocketRadius = 16.94f,
				// The links are 10.21 in long, so nine go round the sprocket in a turn.
				SprocketTeeth = 9,
				BeltWidth = 21.6f
			},

			Spade = new()
			{
				Path = $"{VehicleModels}/drivable/military_spg_m107_spade.mdl",
				Moving = new( new Vector3( -251.45f, -47.13f, 28.7f ), new Vector3( -189.75f, 47.13f, 86.3f ) ),
				// The hook for a tow and its frame, the ends of the hinge, and the plate that all of these are on.
				Fixed =
				[
					new( new Vector3( -197.1f, -1.1f, 30.6f ), new Vector3( -189.7f, 1.1f, 37.4f ) ),
					new( new Vector3( -203.1f, -20.3f, 43.4f ), new Vector3( -189.7f, 20.3f, 58.9f ) ),
					.. BothSides( new BBox( new Vector3( -193, 33.9f, 29.3f ), new Vector3( -190.3f, 37.7f, 32.1f ) ) ),
					new( new Vector3( -190.4f, -47.2f, 28.7f ), new Vector3( -189.7f, 47.2f, 60 ) )
				],
				Tube = new( new Vector3( -222.26f, 37.99f, 47.69f ), new Vector3( -180.16f, 45.24f, 73.92f ) ),
				Rod = new( new Vector3( -233.32f, 39.95f, 59.06f ), new Vector3( -201.64f, 43.08f, 80.01f ) ),
				Hinge = new( -191.58f, 0, 30.79f ),
				Cylinder = new( -182.52f, 41.51f, 49.78f ),
				Pin = new( -232.44f, 41.41f, 78.63f ),
				Angle = 59.44f,
				Edge = new( -239.2f, 0, -10.97f ),
				Solids =
				[
					new( new Vector3( -247.2f, -47.2f, 48.7f ), new Vector3( -225.6f, 47.2f, 80.3f ) ),
					new( new Vector3( -233.5f, -35.7f, 32.3f ), new Vector3( -192.8f, 35.7f, 61.3f ) )
				]
			},

			Turret = new()
			{
				Path = $"{VehicleModels}/drivable/military_spg_m107_turret.mdl",
				Pieces = Parts( "military_spg_m107", ["_cannon"] ),
				// The middle of the mount's round base.
				Ring = new( -117.47f, 0, 60.03f ),
				Dome = [(47.6f, 58.8f), (47.6f, 60.03f)],
				Floor = 60.03f,
				// The trunnions are 11 in below the line of the barrel.
				Trunnion = new( -101.25f, 0, 101.1f ),
				Muzzle = new( 350.36f, 0, 112.33f ),
				Tray = new( new Vector3( -205.34f, -7.09f, 65.67f ), new Vector3( -134.51f, 15.24f, 105.37f ) ),
				TrayPin = new( -155.25f, 16.23f, 65.67f ),
				// The barrel, and what goes up and down with it: the cradle with its cylinders, and the breech.
				Barrels = [new( new Vector3( -135.59f, -12.17f, 100.21f ), new Vector3( 350.41f, 12.17f, 124.56f ) )],
				Tilting =
				[
					new( new Vector3( -205.33f, -15.74f, 68.99f ), new Vector3( 31.7f, 15.74f, 126.43f ) ),
					new( new Vector3( -98.37f, -18.63f, 96.6f ), new Vector3( -5.01f, 18.63f, 123.94f ) ),
					new( new Vector3( -193.39f, -18.7f, 65.68f ), new Vector3( -136.26f, 4.11f, 132.29f ) )
				]
			},

			// The driver steers with levers that nobody can see. These values only place the driver's hands.
			SteeringWheel = new( 0, 20.65f, 45 ),
			SteeringColumn = new( 0.8f, 0, -0.6f ),
			SteeringWheelRadius = 7
		},

		// The weight is between the engine at the front and the gun at the back.
		MassCenter = new( -55, 0, 48 ),
		Horsepower = 405,
		// The fan and the torque converter take the rest of the power.
		WheelPower = 0.7f,
		IsDiesel = true,
		MaxRpm = 2300,
		Cylinders = 8,
		IsTwoStroke = true,
		ShiftRpm = 2200,
		Gears = [5.5f, 2.8f, 1.6f, 1],
		Stall = 2.5f,
		// The sprocket takes nine of the game's links in a turn. A link is 10.21 inches long.
		TyreRadius = 14.62f,
		AxleRatio = 5.88f,

		TopSpeed = 34,
		ReverseSpeed = 8,
		TurningCircle = 24,
		Braking = 0.4f,
		// The belts have rubber pads, as the M113's do.
		RollingResistance = 0.03f,
		DragArea = 8,

		Roof = 137,
		// The driver sits at the front on the left, under the hatch with three periscopes. The engine is on the right.
		Driver = Seat.On( -0.2f, 20.65f, 34, 21 ) with { Periscope = new( 14, 20.65f, 71 ) },
		// The two loaders, on the seats at the back on the right, facing the gun.
		Passengers =
		[
			Seat.On( -142.6f, -48.15f, 72.77f, 44.7f, 29, 90 ) with { IsOutside = true },
			Seat.On( -160.6f, -48.15f, 72.77f, 44.7f, 29, 90 ) with { IsOutside = true }
		],

		Turret = new()
		{
			TurnSpeed = 8,
			TiltSpeed = 6,
			Pitch = new( -2, 65 ),
			Yaw = new( -30, 30 ),
			Recoil = 28,
			ReturnTime = 2,
			TrayAside = -45,
			// The gunner sits on the little seat on the left of the mount, by the trunnion.
			Gunner = Seat.On( -96.1f, 36.6f, 84, 72.5f ) with { IsOutside = true },
			// The telescope, out on the left where the cradle's cylinders don't fill the view.
			Sight = new( -88, 33, 114 ),
			Zoom = 4,
			IsOpenSight = true,
			Main = new( "175 mm gun", "Weapon_Turrets_M40RR.Single", "vietnam_turrets_muzzleflash_recoilless" )
			{
				Boom = "Airstrike.IncomingCannon", LoadSound = "Weapon_Foley_Turrets_M40RR.Cycle",
				Capacity = 2, LoadTime = 60,
				Damage = 600, BlastRadius = 1000, ShellSpeed = 914, Piercing = 3000, Spread = 0.0005f, Kick = 30000,
				ShellModel = "models/weapons/shells/m40rr_shell.mdl", BlastFamily = "artillery"
			},
			// The assistant gunner, standing on the platform on the right of the mount.
			Crew = [Seat.InHatch( -96.6f, -33.7f, 72.5f )]
		},

		Headlight = new( 56, 47.55f, 65.5f ),
		OtherHeadlight = new( 56, -47.55f, 65.5f ),
		// The exhaust is over the engine, at the front on the right.
		Exhaust = new( new( 20, -40, 74 ), new( 0, -0.3f, 1 ) )
	};

	/// <summary>
	/// The M56 Scorpion: a 90 mm antitank gun on tracks, light enough to drop by parachute, which the 173rd Airborne Brigade had in
	/// Vietnam. It has no armor but the shield on its gun, which keeps the blast off whoever sits behind it.
	/// </summary>
	/// <remarks>
	/// <para>From the AFV Database: its weight (7,144 kg), engine (200 horsepower at 3000 rpm, gasoline, 165 of that at the gears), two
	/// gears with a torque converter, top speed (28 mph), the 60% hill, 30 in wall and 48 in trench, 12.8 in clearance, how far the gun
	/// turns (30 degrees each way) and goes up (15 degrees), both by hand, and its 29 rounds. From Tank Encyclopedia: ten rounds a minute,
	/// the armor piercing shell at 914 m/s and the sight's 4 power (it goes to 8).</para>
	/// <para>Estimates: how fast it backs up, its gears' ratios, how fast a gunner cranks, how far its barrel slides (that was over a
	/// meter, more than the model has room for), what a shell does and how hard it kicks.</para>
	/// <para>MCV has no 90 mm gun, so this one has the recoilless rifle's sound.</para>
	/// <para>Model: the gun is a model of its own, which turns about the origin that both share. The real gun could go down to -10 degrees,
	/// but the hood of the model is in the way of anything below -7. The belts are what they were, bands of rubber with steel bars
	/// across.</para>
	/// </remarks>
	static VehicleDefinition M56 => new()
	{
		Name = "tank_m56",
		Title = "M56 Scorpion",

		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/military_m56_scorpion.mdl",
			Pieces = Parts( "military_m56_scorpion", ["_base"] ),
			Yaw = 90,
			Offset = new( 0, 0, 0.11f ),

			Mass = 7144,
			// As little health as a jeep.
			Health = 1300,
			BulletDamage = 0.4f,
			Wreck = Charred( "military_m56_scorpion_parked" ),

			Clearance = 12.8f,
			FrontWheel = new( 55.18f, 41.8f, 14.95f ),
			RearWheel = new( -45.02f, 41.8f, 14.95f ),
			WheelRadius = 14.95f,
			WheelWidth = 20,

			Tracks = new()
			{
				Path = $"{VehicleModels}/drivable/military_m56_scorpion_tracks.mdl",
				Link = (12, 0),
				Band = 712,
				RoadWheels =
				[
					new( 55.18f, 41.8f, 14.95f ),
					new( 19.98f, 41.8f, 14.95f ),
					new( -14.89f, 41.8f, 14.95f ),
					new( -45.02f, 41.8f, 14.95f )
				],
				RoadWheelRadius = 14.07f,
				RoadWheelWidth = 10.5f,
				Sprocket = new( 80.48f, 41.7f, 28.53f ),
				SprocketRadius = 10.45f,
				SprocketTeeth = 15,
				Idler = new( -72.54f, 41.6f, 15.06f ),
				IdlerRadius = 8.58f,
				BeltWidth = 20
			},

			Turret = new()
			{
				Path = $"{VehicleModels}/drivable/military_m56_scorpion_turret.mdl",
				Pieces = Parts( "military_m56_scorpion", ["_gun"] ),
				// The post that the gun turns on. The shield and the cradle turn with it.
				Ring = new( 0, 0, 48.1f ),
				Dome = [(11, 48.1f), (11, 61)],
				Plates =
				[
					new( new Vector3( 20.8f, -33.1f, 62.1f ), new Vector3( 28.9f, 33.1f, 83.6f ) ),
					new( new Vector3( -33.5f, -15.3f, 66 ), new Vector3( 11.9f, 15.3f, 83 ) )
				],
				Trunnion = new( 0, 0, 69.1f ),
				Muzzle = new( 143.3f, 0, 69.4f ),
				// The barrel where it is out of its sleeve, and what slides back with that: its rear end in the cradle, and the breech.
				Barrels = [new( new Vector3( 51, -6, 65.9f ), new Vector3( 143.5f, 6, 72.95f ) )],
				Sliding =
				[
					new( new Vector3( -38.95f, -6, 63.5f ), new Vector3( 30.85f, 6, 75.5f ) ),
					new( new Vector3( -52.4f, -12.3f, 58.4f ), new Vector3( -38.65f, 12.3f, 79 ) )
				],
				// The cradle with its cylinders, the sleeve, the shield that is bolted to the sleeve, and the sight. These reach lower at
				// the back than at the front, so the back has boxes of its own.
				Tilting =
				[
					new( new Vector3( -53, -33.4f, 61.3f ), new Vector3( 52, 33.4f, 84 ) ),
					new( new Vector3( -53, -14.5f, 58.4f ), new Vector3( -27.8f, 14.5f, 84 ) ),
					new( new Vector3( -24, -2, 60.3f ), new Vector3( -21.5f, 2, 62.8f ) )
				],
				// The bellows of the screw that lifts the gun.
				Strut = new( new Vector3( -23.5f, -1.8f, 52.6f ), new Vector3( -17.9f, 1.8f, 60.15f ) )
			},

			SteeringWheel = new( 10.7f, 23.44f, 54.9f ),
			SteeringColumn = new( 0.98f, 0, -0.17f ),
			SteeringWheelRadius = 9.8f,
			ShowsSteeringWheel = true
		},

		// The engine and the gears are at the front, and the gun is in the middle.
		MassCenter = new( 6, 0, 33 ),
		Horsepower = 200,
		// What gets to the gears, and what the gears leave of that.
		WheelPower = 0.7f,
		MaxRpm = 3000,
		Cylinders = 6,
		ShiftRpm = 2800,
		Gears = [2.8f, 1],
		Stall = 3,
		TyreRadius = 9.95f,
		AxleRatio = 6.34f,

		TopSpeed = 28,
		ReverseSpeed = 10,
		// To turn, the M56 can hold one belt still.
		TurningCircle = 13,
		Braking = 0.5f,
		// The belts are rubber bands, on tires with air in them.
		RollingResistance = 0.03f,
		DragArea = 4.5f,

		Roof = 84,
		// The driver looks out through the window in the shield.
		Driver = Seat.On( -5.2f, 24.5f, 45.5f, 24 ),
		// The commander sits on the left behind the driver, with their legs over the side, as the breech needs the room behind the gun. The
		// loader sits on the right.
		Passengers =
		[
			Seat.On( -29.5f, 42.5f, 57.4f, 38.9f, 26, 90 ) with { IsOutside = true },
			Seat.On( 10.6f, -42, 59.9f, 50 ) with { IsOutside = true }
		],

		Turret = new()
		{
			TurnSpeed = 12,
			TiltSpeed = 5,
			Pitch = new( -7, 15 ),
			Yaw = new( -30, 30 ),
			Recoil = 34,
			ReturnTime = 1,
			// The gunner sits on the right of the gun. They look over the shield, as the telescope is right in front of their eyes.
			Gunner = Seat.On( -21.5f, -21.1f, 45.9f, 24 ) with { IsOutside = true, Periscope = new( -14, -24, 88 ) },
			// The sight is in front of the hole in the shield that the telescope looks through.
			Sight = new( 30, -22.75f, 74.1f ),
			Zoom = 4,
			IsOpenSight = true,
			Main = new( "90 mm gun", "Weapon_Turrets_M40RR.Single", "vietnam_turrets_muzzleflash_recoilless" )
			{
				LoadSound = "Weapon_Foley_Turrets_M40RR.Cycle",
				Capacity = 29, LoadTime = 6,
				Damage = 215, BlastRadius = 400, ShellSpeed = 914, Piercing = 1200, Spread = 0.0005f, Kick = 13000,
				ShellModel = "models/weapons/shells/m40rr_shell.mdl", BlastFamily = "artillery"
			}
		},

		Headlight = new( 61.5f, 48.6f, 50.7f ),
		OtherHeadlight = new( 61.5f, -48.6f, 50.7f ),
		// One of the two pipes that go out to the sides ahead of the shield.
		Exhaust = new( new( 26.4f, 48.8f, 60.8f ), new( -0.26f, 0.97f, 0.1f ) )
	};

	/// <summary>The M50 Ontos: six 106 mm recoilless rifles on a small tracked hull, which the Marines had in Vietnam.</summary>
	/// <remarks>
	/// <para>From the AFV Database: its weight (8,641 kg), engine (145 horsepower at 3400 rpm, gasoline), three gears with a torque
	/// converter, top speed (30 mph), the 60% hill and 54 in trench, the 28 in wall (this one gets stuck on that), 14.6 in clearance and 18
	/// ft turning circle, how far the rifles turn (40 degrees each way) and go up and down (-10 to 20), by hand, the order that they are
	/// best fired in, its 18 shells and 1,000 rounds for the machine gun.</para>
	/// <para>The rifles do what the jeep's does. Somebody had to get out to load them, so all six are loaded together once the last is
	/// fired. The .50s on four of them, which were for finding the range, don't fire.</para>
	/// <para>Estimates: how long loading takes, how fast it backs up and the rifles are cranked round, and the ratios of its gears.</para>
	/// <para>Model: the rifles, their arms and the machine gun are in one model with the turret. The last road wheels are the idlers
	/// too.</para>
	/// </remarks>
	static VehicleDefinition Ontos => new()
	{
		Name = "tank_ontos",
		Title = "M50 Ontos",

		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/military_m50_ontos.mdl",
			Pieces = Parts( "military_m50_ontos", ["_base"] ),
			Yaw = 90,
			Offset = new( 0, 0, 0.14f ),

			Mass = 8641,
			Health = 2000,
			BulletDamage = 0.1f,
			Wreck = Charred( "military_m50_ontos" ),

			Clearance = 14.6f,
			FrontWheel = new( 63.82f, 37, 11.45f ),
			RearWheel = new( -33.02f, 37, 11.45f ),
			WheelRadius = 11.45f,
			WheelWidth = 16,

			Tracks = new()
			{
				Path = $"{VehicleModels}/drivable/military_m50_ontos_tracks.mdl",
				Link = (12, 0),
				Band = 20,
				RoadWheels = [new( 63.82f, 37, 11.45f ), new( 32.48f, 37, 11.45f ), new( 1.16f, 37, 11.45f ), new( -33.02f, 37, 11.45f )],
				RoadWheelRadius = 10.57f,
				RoadWheelWidth = 12.4f,
				Sprocket = new( 83.42f, 37, 27.1f ),
				SprocketRadius = 9.85f,
				// The bars of the game's belts are a little further apart than the real ones, whose sprocket had 15 teeth.
				SprocketTeeth = 12,
				BeltWidth = 16
			},

			Turret = new()
			{
				Path = $"{VehicleModels}/drivable/military_m50_ontos_turret.mdl",
				Pieces = Parts( "military_m50_ontos", ["_tower"] ),
				Ring = new( 0, 0, 64.8f ),
				Dome = [(18.5f, 64.8f), (16.5f, 73.9f)],
				// The shield of the machine gun.
				Plates = [new( new Vector3( 14, -14.8f, 79.9f ), new Vector3( 18, 14.8f, 97.5f ) )],
				Trunnion = new( 0, 0, 69.96f ),
				Muzzle = new( 99.7f, 0, 73.9f ),

				// The rifles are numbered 1 to 6 clockwise as seen from behind, from the lowest on the left. They fire in the order 1, 6,
				// 2, 5, 3, 4.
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
				Tilting =
				[
					.. BothSides( new BBox( new Vector3( -42, 16.8f, 59 ), new Vector3( 100.5f, 54.5f, 90 ) ) ),
					new( new Vector3( -6.5f, -16.7f, 69.5f ), new Vector3( 10, 16.7f, 78 ) ),
					new( new Vector3( -14, -6.5f, 77 ), new Vector3( 57, 6.5f, 89 ) )
				],
				BesideMuzzle = new( 55.7f, 0, 81 )
			},

			// The driver steers with levers that nobody can see. These values only place the driver's hands.
			SteeringWheel = new( 44, 12.7f, 44 ),
			SteeringColumn = new( 0.8f, 0, -0.6f ),
			SteeringWheelRadius = 7
		},

		// The engine is at the front on the right.
		MassCenter = new( 14, 0, 36 ),
		Horsepower = 145,
		WheelPower = 0.7f,
		MaxRpm = 3400,
		Cylinders = 6,
		ShiftRpm = 3200,
		// The first gear is low enough for the hill and the wall.
		Gears = [4.4f, 2, 1],
		Stall = 2.5f,
		TyreRadius = 9.36f,
		AxleRatio = 6.31f,

		TopSpeed = 30,
		ReverseSpeed = 8,
		TurningCircle = 18,
		Braking = 0.45f,
		RollingResistance = 0.03f,
		DragArea = 5,

		Roof = 88,
		// The driver sits at the front on the left, under a hatch with periscopes.
		Driver = Seat.On( 28, 12.7f, 25, 15 ) with { Periscope = new( 48, 12.7f, 66 ) },
		// The loader, by the ammunition behind the doors at the back.
		Inside = [Seat.On( -26, 12, 36, 18, yaw: 180 )],
		Hatch = new( new Vector3( -50, -22, 20 ), new Vector3( -38, 22, 60 ) ),

		Turret = new()
		{
			TurnSpeed = 14,
			TiltSpeed = 8,
			Pitch = new( -10, 20 ),
			Yaw = new( -40, 40 ),
			// Recoilless rifles throw as much out behind them as ahead.
			Recoil = 0,
			Gunner = Seat.On( -10, 0, 27, 15 ) with { Periscope = new( 20, -9, 80 ) },
			Sight = new( 21, -9, 80 ),
			Zoom = 4,
			Main = new( "106 mm recoilless rifles", "Weapon_Turrets_M40RR.Single", "vietnam_turrets_muzzleflash_recoilless" )
			{
				LoadSound = "Weapon_Foley_Turrets_M40RR.Cycle",
				Capacity = 18, Load = 6, LoadTime = 40, FireRate = 3,
				Damage = 250, BlastRadius = 384, ShellSpeed = 503, ShellsFall = false, Piercing = 1400,
				ShellModel = "models/weapons/shells/m40rr_shell.mdl", BlastFamily = "rpgrocket"
			},
			Beside = new( ".30 cal machine gun", "Weapon_M1919A6.Single", "vietnam_muzzleflash_machinegun_type4_tp" )
			{
				Capacity = 1000, Load = 250, LoadTime = 8, FireRate = 8,
				Damage = 45, Spread = 0.002f
			}
		},

		Headlight = new( 100.5f, 19.8f, 39.6f ),
		OtherHeadlight = new( 100.5f, -19.8f, 39.6f ),
		// The end of the muffler on the right.
		Exhaust = new( new( -14, -48, 42 ), new( -0.5f, -0.7f, 0.4f ) )
	};

	/// <summary>Boxes on the left, followed by their mirror images on the right.</summary>
	static BBox[] BothSides( params BBox[] left ) =>
	[
		.. left,
		.. left.Select( box => new BBox( new Vector3( box.Mins.x, -box.Maxs.y, box.Mins.z ),
				new Vector3( box.Maxs.x, -box.Mins.y, box.Maxs.z ) ) )
	];
}
