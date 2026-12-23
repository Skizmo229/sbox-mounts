using Source1.Mcv;
using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

/// <summary>What runs on tracks.</summary>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>
	/// The first M113, with the gasoline engine. Its weight, power, speed and turning circle are from R. P. Hunnicutt's data for it as the AFV Database
	/// has them, and how fast it gets to 20 miles per hour (12 seconds) and stops from there (40 feet) from the army's, as the Federation of American
	/// Scientists has them. None of those say what gears it had or how fast it backs up. The gears here get it to 20 in the 12 seconds, and up the 60%
	/// hill that they say it climbs.
	/// The game's has the shields that crews in Vietnam added, and nothing inside to see. The whole cupola turns with its gun, for which it has 2000 rounds,
	/// 100 of them ready to fire. How far that goes up and down is from the AFV Database too, and how fast it turns by hand is an estimate. Its troops ride on the roof, as most of them did there, or in
	/// the hold, which had room for eleven.
	/// It swims, pushed by its tracks, at 5.8 km/h (Wikipedia and the Federation of American Scientists). How low it floats isn't in either. Here it
	/// floats as deep as the real one would for its weight, the game's being a seventh bigger all round. The vane that was put up at its front first
	/// isn't on the model.
	/// </summary>
	static VehicleDefinition M113 => new()
	{
		Name = "apc_m113",
		Title = "M113 APC",
		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/military_m113.mdl",
			Pieces = Parts( "military_m113", ["_body_part1"] ),
			Yaw = -90,
			Offset = new( 0, 0, 0.5f ),
			// Without its crew and what they carry.
			Mass = 9212,
			// As for the other armored one.
			Health = 2500,
			BulletDamage = 0.1f,
			Wreck = [.. Enumerable.Range( 1, 10 ).Select( i => new VehicleShape.Fragment( $"{VehicleModels}/military_m113_body_gib{i:00}.mdl" ) )],
			Clearance = 16,
			FrontWheel = new( 64.95f, 51.8f, 15.1f ),
			RearWheel = new( -57.2f, 51.8f, 15.1f ),
			WheelRadius = 15.1f,
			WheelWidth = 17.4f,
			Tracks = new()
			{
				Path = $"{VehicleModels}/drivable/military_m113_tracks.mdl",
				Piece = new( $"{VehicleModels}/military_m113_wheel.mdl" ),
				RoadWheels = [new( 64.95f, 51.8f, 15.1f ), new( 34, 51.8f, 15.1f ), new( 4.15f, 51.8f, 15.1f ), new( -26.45f, 51.8f, 15.1f ), new( -57.2f, 51.8f, 15.1f )],
				RoadWheelRadius = 13.2f,
				Sprocket = new( 94.15f, 51.8f, 24.15f ),
				SprocketRadius = 12.95f,
				SprocketTeeth = 10,
				Idler = new( -84.65f, 51.8f, 25.35f ),
				IdlerRadius = 9.55f,
				BeltWidth = 17.4f
			},
			// Its underside, out to the sides above the tracks. Where the water would be, the tracks are what push it along.
			Hull = new()
			{
				Sections =
				[
					new( -103.2f, 25.5f, 51.8f, 80 ), new( -87.2f, 14.5f, 59.2f, 35.8f ), new( -71.2f, 10.2f, 59.2f, 25.8f ), new( -55.2f, 7.5f, 59.2f, 22.8f ),
					new( -39.2f, 7.5f, 59.2f, 21.8f ), new( -23.2f, 7.5f, 59.2f, 22.7f ), new( -7.2f, 7.5f, 59.2f, 22.7f ), new( 8.8f, 7.5f, 59.2f, 22.7f ),
					new( 24.8f, 7.5f, 59.2f, 22.7f ), new( 40.8f, 7.5f, 59.2f, 22.7f ), new( 56.8f, 7.5f, 59.2f, 22.8f ), new( 72.8f, 7.5f, 59.2f, 23.6f ),
					new( 88.8f, 8.9f, 59.2f, 31.7f ), new( 104.8f, 16.4f, 59.2f, 39.3f )
				],
				Nozzles = [new( -84, 51.8f, 20 ), new( -84, -51.8f, 20 )],
				Intake = new( 0, 0, 10 ),
				Skims = false,
				ModelScale = 1.14f
			},
			Mounts =
			[
				new()
				{
					Path = $"{VehicleModels}/drivable/military_m113_gun.mdl",
					Piece = new( $"{VehicleModels}/military_m113_body_part2.mdl" ) { Without = OldBrowning },
					Added = [CarrierGun.Tilting()],
					Axis = new( 2.85f, 0, 85 ),
					Trunnion = new( 27.85f, 0, 107.6f ),
					Muzzle = CarrierGun.Muzzle,
					Tilting = [new( new Vector3( 16.5f, -8, 105.5f ), new Vector3( 94, 4, 117 ) )],
					Turning = [new( new Vector3( -31, -22, 80 ), new Vector3( 95, 22, 120 ) )],
					LeftHand = CarrierGun.LeftHand,
					RightHand = CarrierGun.RightHand,
					Ejector = CarrierGun.Ejector,
					// The shields, and the hatch that stands open behind them.
					Shields = [new( new Vector3( 31.3f, -19, 88 ), new Vector3( 35.4f, 19, 115 ) ), new( new Vector3( 15.7f, 15.1f, 88 ), new Vector3( 31.7f, 19, 115 ) ),
						new( new Vector3( 15.7f, -19, 88 ), new Vector3( 31.7f, -15.1f, 115 ) ), new( new Vector3( -20.3f, -13, 91.8f ), new Vector3( -14, 13, 117 ) )]
				}
			],
			// It has levers, which nobody can see.
			SteeringWheel = new( 68, 34, 58 ),
			SteeringColumn = new( 0.8f, 0, -0.6f ),
			SteeringWheelRadius = 7
		},
		MassCenter = new( 6, 0, 38 ),
		Horsepower = 215,
		// The fan, the gears and the turning sprockets took about half of it.
		WheelPower = 0.45f,
		MaxRpm = 4000,
		Cylinders = 8,
		ShiftRpm = 3800,
		Gears = [5.3f, 2.8f, 1.6f, 1],
		Stall = 2.5f,
		// Its sprocket has ten teeth for links of six inches.
		TyreRadius = 9.55f,
		AxleRatio = 5.68f,
		TopSpeed = 40,
		ReverseSpeed = 7,
		// Tracks are poor paddles. About a sixth of the power ends up pushing water. To turn, one pushes harder than the other.
		WaterSpeed = 3.6f,
		Jets = new() { Engines = 1, Flow = 1.5f, PumpShare = 0.16f, Deflection = 30, Astern = 0.8f, Draft = 3.2f, Kind = "pushed by its tracks" },
		TurningCircle = 26,
		Braking = 0.33f,
		RollingResistance = 0.029f,
		DragArea = 4.4f,
		Roof = 92,
		// With the hatch shut, they see through the periscopes ahead of it.
		Driver = Seat.On( 46, 34, 41, 24 ) with { Periscope = new( 64, 34, 94 ) },
		Mounts = [new() { TurnSpeed = 75, Pitch = new( -21, 58 ), Gunner = Seat.InHatch( 3, 0, 61 ), Main = Browning( 2000 ) }],
		Passengers = [Seat.OnRoof( 3, 51, 83.3f ), Seat.OnRoof( 3, -51, 83.3f ), Seat.OnRoof( -16, 51, 83.3f ), Seat.OnRoof( -44, -51, 83.3f ),
			Seat.OnRoof( -64, 51, 83.3f ), Seat.OnRoof( -65, -51, 83.3f ), Seat.OnRoof( -85, 51, 83.3f ), Seat.OnRoof( -86, -51, 83.3f )],
		Inside = [.. Seat.Rows( 5, 19, Seat.On( -10, 40, 38, 21, yaw: -90 ) ), Seat.On( -20, 0, 38, 21, yaw: 180 )],
		// All of the ramp. It doesn't open.
		Hatch = new( new Vector3( -112, -35, 30 ), new Vector3( -98, 35, 88 ) ),
		Headlight = new( 80, 54, 80 ),
		Exhaust = new( new( 61, -53.7f, 89.8f ), Vector3.Up )
	};

	/// <summary>
	/// The PT-76B, the amphibious light tank, with the 12.7 mm machine gun on its roof that some had. Its weight, engine (240 horsepower at 1800 rpm),
	/// four gears, top speed on land (44 km/h) and in the water (10.2 km/h), its 40 shells and 1000 rounds, how far the gun goes up and down (-4 to 30
	/// degrees), and the two water jets that it swims and steers with, by shutting one of them to turn where it is, are from Wikipedia and the Federation of
	/// American Scientists. The ratios of the gears, how fast it backs up, how fast the turret and the gun turn, the gunsight and what its shells do are
	/// estimates. Its sprocket counts as ten teeth for the links of its belts, as the game's go round it.
	/// The game's only stands there, as one model for the hull and the wheels, one for the turret and one for both belts, each of those one strip with its
	/// links as teeth on it. It is about a fifteenth bigger than the real one, and floats as deep as that would. It has no wreck.
	/// </summary>
	static VehicleDefinition Pt76 => new()
	{
		Name = "tank_pt76",
		Title = "PT-76 Amphibious Tank",
		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/military_tank_pt76.mdl",
			Pieces = Parts( "military_tank_pt76", ["_base"] ),
			Yaw = -90,
			Mass = 14600,
			// Its steel is 5 to 20 mm thick.
			Health = 2000,
			BulletDamage = 0.1f,
			Clearance = 16,
			FrontWheel = new( 52.37f, 55.98f, 14.87f ),
			RearWheel = new( -111, 55.98f, 14.87f ),
			WheelRadius = 14.87f,
			WheelWidth = 16.6f,
			Tracks = new()
			{
				Path = $"{VehicleModels}/drivable/military_tank_pt76_tracks.mdl",
				Piece = new( $"{VehicleModels}/military_tank_pt76_track.mdl" ),
				WheelsInBody = true,
				RoadWheels = [new( 52.37f, 55.98f, 14.87f ), new( 19.3f, 55.98f, 14.87f ), new( -13.93f, 55.98f, 14.87f ), new( -47.06f, 55.98f, 14.87f ),
					new( -78.51f, 55.98f, 14.87f ), new( -111, 55.98f, 14.87f )],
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
					new( -160.2f, 27.4f, 36.7f, 37.8f ), new( -144.2f, 16.8f, 53.6f, 28.2f ), new( -128.2f, 16, 58.9f, 25.4f ), new( -112.2f, 16, 61.2f, 26.8f ),
					new( -96.2f, 16, 61.2f, 26.7f ), new( -80.2f, 16, 61.2f, 26.7f ), new( -64.2f, 16, 61.2f, 26.7f ), new( -48.2f, 16, 61.2f, 26.6f ),
					new( -32.2f, 16.1f, 61.2f, 26.5f ), new( -16.2f, 16.1f, 61.2f, 26.3f ), new( -0.2f, 16.1f, 61, 26.1f ), new( 15.8f, 16.1f, 59.1f, 25.1f ),
					new( 31.8f, 16.1f, 56.8f, 23.6f ), new( 47.8f, 16.1f, 54.4f, 21.9f ), new( 63.8f, 16.1f, 52.2f, 20.4f ), new( 79.8f, 16.7f, 50, 23.9f ),
					new( 95.8f, 24.7f, 47.9f, 38.2f ), new( 111.8f, 40.2f, 45.4f, 50.6f )
				],
				// Out of the back. They draw the water in from underneath.
				Nozzles = [new( -164, 34.6f, 48 ), new( -164, -34.6f, 48 )],
				Intake = new( -120, 0, 16 ),
				Skims = false,
				ModelScale = 1.07f
			},
			Turret = new()
			{
				Path = $"{VehicleModels}/drivable/military_tank_pt76_turret.mdl",
				Pieces = [new( $"{VehicleModels}/military_tank_pt76_tower.mdl" )
				{
					// As on the T-55.
					Omitted = [new( new Vector3( 4.3f, -15.3f, 91.4f ), new Vector3( 14.1f, -8.5f, 100.6f ) ), new( new Vector3( 12.6f, -14.4f, 91.8f ), new Vector3( 62, -9.9f, 102 ) ),
						new( new Vector3( 16.6f, -14.8f, 97.3f ), new Vector3( 23.3f, -8.7f, 98.5f ) ), new( new Vector3( 13.5f, -9.6f, 92.2f ), new Vector3( 23.6f, 2, 99.7f ) )]
				}],
				Ring = new( -0.95f, 0, 63.7f ),
				Dome = [(46.5f, 63.7f), (41.4f, 72), (35, 80), (32, 86), (22, 90)],
				Trunnion = new( 32, 0, 74.25f ),
				Muzzle = new( 151.9f, 0, 74.2f ),
				// The barrel slides back in the mantlet, which goes up and down with it, and so do the gunsight and the machine gun in that.
				Barrels = [new( new Vector3( 38, -6, 68.5f ), new Vector3( 153, 6, 80 ) )],
				Tilting = [new( new Vector3( 33.5f, -10.5f, 67.5f ), new Vector3( 48.5f, 16, 81.5f ) )],
				BesideMuzzle = new( 47.8f, -9, 75.7f ),
				// On a bracket ahead of the loader's half of the hatch. Whoever stands there turns it.
				Top = new()
				{
					Hatch = new( -8.5f, -12, 90 ),
					Radius = 0.5f,
					LidTop = 90,
					Hinge = new( -8.5f, -12, 90 ),
					Gun = new( new Vector3( 3, -18, 90.5f ), new Vector3( 62, 2.5f, 107 ) ),
					Added = [Pt76Gun.Tilting()],
					Trunnion = new( 5.4f, -12, 97.4f ),
					Muzzle = Pt76Gun.Muzzle,
					LeftHand = Pt76Gun.LeftHand,
					RightHand = Pt76Gun.RightHand,
					Ejector = Pt76Gun.Ejector
				}
			},
			// It has levers, which nobody can see.
			SteeringWheel = new( 74, 1.3f, 45 ),
			SteeringColumn = new( 0.8f, 0, -0.6f ),
			SteeringWheelRadius = 7
		},
		// Where it floats level.
		MassCenter = new( -30, 0, 36 ),
		Horsepower = 240,
		WheelPower = 0.6f,
		IsDiesel = true,
		MaxRpm = 1800,
		Cylinders = 6,
		ShiftRpm = 1700,
		Gears = [6.2f, 3.1f, 1.75f, 1],
		Stall = 1.2f,
		TyreRadius = 10.24f,
		AxleRatio = 4.02f,
		TopSpeed = 27,
		ReverseSpeed = 4.5f,
		WaterSpeed = 6.3f,
		// In the water, nearly all of its power goes to the jets.
		Jets = new()
		{
			Engines = 1, Flow = 4, PumpShare = 0.9f, Deflection = 30, Astern = 0.5f, Draft = 3.2f,
			Turning = "Where it is, one jet pushing ahead and the other astern"
		},
		// It goes round the track that stands still.
		TurningCircle = 17.8f,
		Braking = 0.4f,
		RollingResistance = 0.04f,
		DragArea = 6,
		Roof = 90,
		Driver = Seat.On( 56, 1.3f, 30, 19 ) with { Periscope = new( 75.6f, 1.2f, 64 ) },
		Turret = new()
		{
			TurnSpeed = 18,
			TiltSpeed = 4,
			Pitch = new( -4, 30 ),
			// The boxes over its exhaust.
			RearYaw = 140,
			RearPitch = 1,
			// The commander aims it, under the cupola on the left.
			Gunner = Seat.On( -4, 14, 42, 22 ) with { Periscope = new( -1.7f, 11.5f, 93 ) },
			Sight = new( 44, 12.5f, 75.7f ),
			Zoom = 4,
			Main = new( "76 mm gun", "Weapon_Turrets_M40RR.Single", "vietnam_turrets_muzzleflash_recoilless" )
			{
				LoadSound = "Weapon_Foley_Turrets_M40RR.Cycle", Capacity = 40, LoadTime = 8, Damage = 180, BlastRadius = 350, ShellSpeed = 680, Piercing = 500,
				Spread = 0.0006f, Kick = 6300, ShellModel = "models/weapons/shells/m40rr_shell.mdl", BlastFamily = "artillery"
			},
			Beside = new( "7.62 mm machine gun", "Weapon_PK.Single", "vietnam_turrets_muzzleflash_dshk" ) { Capacity = 1000, Load = 250, LoadTime = 8, Damage = 45, Spread = 0.002f },
			TopGunner = Seat.InHatch( -8.5f, -12, 53 ),
			Top = new( "12.7 mm machine gun", "Weapon_Turrets_DSHK.Single", "vietnam_turrets_muzzleflash_dshk" ) { Capacity = 300, Load = 50, LoadTime = 5, FireRate = 8, Damage = 55, Spread = 0.0025f }
		},
		// Infantry rode on the engine deck, in the water too.
		Passengers = [Seat.OnRoof( -65, 56, 62.3f ), Seat.OnRoof( -65, -56, 62.3f ), Seat.OnRoof( -95, 56, 62.3f ), Seat.OnRoof( -95, -56, 62.3f )],
		Headlight = new( 96.3f, -34, 59.6f ),
		OtherHeadlight = new( 96.3f, 30, 59.6f ),
		Exhaust = new( new( -139.6f, 38.9f, 66 ), new( -1, 0, 0.3f ) )
	};

	/// <summary>
	/// The T-55. Its weight, engine (581 horsepower at 2000 rpm), top speed, cross-country speed, the hill that it climbs (32 degrees), its 43 shells and
	/// 3500 rounds, how far the gun goes up and down and how fast its turret turns (15 degrees a second) are from the Russian data for it, and so is its final
	/// drive of 6.706. The gears themselves weren't in anything that could be read. These go with the rest: with them, its 13 teeth and links of 137 mm,
	/// 2000 rpm in the fifth are the 50 km/h that it is known for. How fast the gun goes up and down, and 7 shells a minute, are estimates.
	/// The game's only ever stands there, as one model with belts and all and another for the turret. There is nothing inside to see.
	/// </summary>
	static VehicleDefinition T55 => new()
	{
		Name = "tank_t55",
		Title = "T-55 Tank",
		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/military_tank_t55.mdl",
			Pieces = Parts( "military_tank_t55", ["_base"] ),
			Yaw = -90,
			Offset = new( 0, 0, 0.85f ),
			Mass = 36000,
			// The game has no health for a tank. With this, five rockets of an RPG-7 do it, or two shells of its own.
			Health = 3500,
			BulletDamage = 0,
			Wreck = [new( $"{VehicleModels}/military_tank_t55_gib01.mdl" ), new( $"{VehicleModels}/military_tank_t55_gib08.mdl" ),
				.. new[] { 2, 3, 4, 5, 6, 7, 9, 11 }.Select( i => new VehicleShape.Fragment( $"{VehicleModels}/military_tank_t55_gib{i:00}.mdl" ) )],
			Clearance = 16.7f,
			FrontWheel = new( 81.24f, 57.4f, 20.47f ),
			RearWheel = new( -78.32f, 57.4f, 20.47f ),
			WheelRadius = 20.47f,
			WheelWidth = 22.8f,
			Tracks = new()
			{
				Path = $"{VehicleModels}/drivable/military_tank_t55_tracks.mdl",
				Link = (20, 36),
				RoadWheels = [new( 81.24f, 57.4f, 20.47f ), new( 31.4f, 57.4f, 20.47f ), new( -5.83f, 57.4f, 20.47f ), new( -42.49f, 57.4f, 20.47f ), new( -78.32f, 57.4f, 20.47f )],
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
				Path = $"{VehicleModels}/drivable/military_tank_t55_turret.mdl",
				Pieces = [new( $"{VehicleModels}/military_tank_t55_tower.mdl" )
				{
					// The machine gun on its roof, in whose mount another goes.
					Omitted = [new( new Vector3( -17.3f, -25.6f, 105.6f ), new Vector3( -7.5f, -18.8f, 114.4f ) ), new( new Vector3( -9, -24.9f, 105.9f ), new Vector3( 38, -20.5f, 115 ) ),
						new( new Vector3( -5, -25, 111.4f ), new Vector3( 1.3f, -19.5f, 112.4f ) ), new( new Vector3( -8, -19.9f, 106.4f ), new Vector3( 1.8f, -9.2f, 113.6f ) )]
				}],
				// From the deck up, so that nothing gets through between the two.
				Dome = [(57, 53), (57, 64), (54, 78), (40, 92), (28, 98)],
				Trunnion = new( 44, -1.85f, 78.6f ),
				Muzzle = new( 235.6f, -1.85f, 78.6f ),
				Collar = 67,
				BesideMuzzle = new( 61, -18.5f, 77.2f ),
				Beside = [new( null, new( 52, -18.5f, 77.1f ), Vector3.Forward, 3, 12 )],
				Top = new()
				{
					Hatch = new( -21.9f, -23.4f, 97.8f ),
					Radius = 21,
					LidTop = 101.6f,
					Hinge = new( -33.2f, -22, 99.8f ),
					Gun = new( new Vector3( -22, -40, 102.8f ), new Vector3( 42, -8, 121 ) ),
					Added = [T55Gun.Tilting()],
					Trunnion = new( -6.1f, -22.7f, 111.2f ),
					Muzzle = T55Gun.Muzzle,
					LeftHand = T55Gun.LeftHand,
					RightHand = T55Gun.RightHand,
					Ejector = T55Gun.Ejector
				}
			},
			// It has levers, which nobody can see.
			SteeringWheel = new( 88, 25, 46 ),
			SteeringColumn = new( 0.8f, 0, -0.6f ),
			SteeringWheelRadius = 7
		},
		MassCenter = new( 1, 0, 38 ),
		Horsepower = 581,
		WheelPower = 0.85f,
		IsDiesel = true,
		MaxRpm = 2000,
		Cylinders = 12,
		ShiftRpm = 1900,
		Gears = [6, 2.8f, 2, 1.43f, 0.9f],
		// No torque converter. This is how much harder a diesel pulls when it turns slowly, and it gets this one up the hill that it should climb.
		Stall = 1.2f,
		TyreRadius = 11.16f,
		// With the gears that bring the engine's speed up before the gearbox.
		AxleRatio = 6.706f * 0.7f,
		TopSpeed = 31,
		ReverseSpeed = 4.7f,
		// It goes round the track that stands still.
		TurningCircle = 17.3f,
		Braking = 0.4f,
		RollingResistance = 0.04f,
		DragArea = 6.5f,
		Roof = 100,
		Driver = Seat.On( 56, 25, 30, 20 ) with { Periscope = new( 84, 25, 72 ) },
		Turret = new()
		{
			TurnSpeed = 15,
			TiltSpeed = 4.5f,
			Pitch = new( -5, 18 ),
			// Two fuel drums.
			RearYaw = 155,
			RearPitch = 6,
			Gunner = Seat.On( 10, 22, 38, 20 ) with { Periscope = new( 13, 25.5f, 106 ) },
			Sight = new( 63, 14.6f, 81 ),
			Zoom = 3.5f,
			// The blast of the artillery in the game, whose shells are as big.
			Main = new( "100 mm gun", "Weapon_Turrets_M40RR.Single", "vietnam_turrets_muzzleflash_recoilless" )
			{
				LoadSound = "Weapon_Foley_Turrets_M40RR.Cycle", Capacity = 43, LoadTime = 8.6f, Damage = 250, BlastRadius = 450, ShellSpeed = 900, Piercing = 1400,
				Spread = 0.0005f, Kick = 22000, ShellModel = "models/weapons/shells/m40rr_shell.mdl", BlastFamily = "artillery"
			},
			Beside = new( "7.62 mm machine gun", "Weapon_PK.Single", "vietnam_turrets_muzzleflash_dshk" ) { Capacity = 3500, Load = 250, LoadTime = 8, Damage = 45, Spread = 0.002f },
			// High enough to see over the gun, and far enough back for its grips.
			TopGunner = Seat.InHatch( -28, -23.4f, 62 ),
			Top = new( "12.7 mm machine gun", "Weapon_Turrets_DSHK.Single", "vietnam_turrets_muzzleflash_dshk" ) { Capacity = 300, Load = 50, LoadTime = 5, FireRate = 8, Damage = 55, Spread = 0.0025f }
		},
		Passengers = [Seat.OnRoof( -92, 66, 64 ), Seat.OnRoof( -92, -66, 65.3f ), Seat.OnRoof( -52, -66, 65.3f )],
		// Both are to the right of the middle.
		Headlight = new( 99, -10.9f, 60.6f ),
		OtherHeadlight = new( 99, -19.8f, 60.6f ),
		Exhaust = new( new( -63, 71, 56 ), new( -0.3f, 1, 0.1f ) )
	};

	/// <summary>
	/// The ZSU-57-2, two anti-aircraft guns on the hull of a T-54 with one road wheel less. Its weight, engine (520 horsepower at 2000 rpm), top speed, the 30
	/// degree hill, the 0.8 m wall and the 2.7 m trench, how far the guns go up and down (-5 to 85), how fast the turret turns them (36 and 20 degrees a second),
	/// their 240 shots a minute, 300 shells at 1000 m/s, the clips of four and how far the barrels slide back are from Wikipedia. Firing for long, its loaders
	/// keep up with 100 to 140 shots a minute. Two seconds for the next clips make that 120. The gears are the T-55's, which go with the same top speed,
	/// engine speed and tracks. What a shell does, its gunsight and how well its thin steel holds are estimates. In the game it only stands there, with the
	/// turret turning about the same point as the hull, seats for the gunner and the commander, and the shells in their racks.
	/// </summary>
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
			// Its steel is 8 to 15 mm thick, about what the M113's aluminium is as good as.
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
				RoadWheels = [new( 92.24f, 57.4f, 20.47f ), new( 42.4f, 57.4f, 20.47f ), new( -9.56f, 57.4f, 20.47f ), new( -63.61f, 57.4f, 20.47f )],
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
				// Its front, which reaches further than the round part, and the basket for empty cases.
				Plates = [new( new Vector3( 56, -50, 68 ), new Vector3( 73, 50, 96 ) ), new( new Vector3( -78, -38, 74 ), new Vector3( -59, 38, 99 ) )],
				Trunnion = new( 42, 0, 89.57f ),
				Muzzle = new( 229.8f, 10.72f, 84.95f ),
				OtherMuzzle = new( 229.8f, -10.72f, 84.95f ),
				Barrels = BothSides( new BBox( new Vector3( 67, 5, 79.3f ), new Vector3( 231, 16.5f, 91 ) ) ),
				// The guns with their trays, the discs that they hang on, and what holds the barrels together.
				Tilting = [.. BothSides( new BBox( new Vector3( 19.8f, 4.6f, 76.2f ), new Vector3( 95, 36, 91.6f ) ), new BBox( new Vector3( 25, 4, 71 ), new Vector3( 59, 8, 107 ) ) ),
					new( new Vector3( 78, -7, 82 ), new Vector3( 87, 7, 87 ) )]
			},
			// It has levers, which nobody can see.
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
			// The guard of its headlight.
			FrontYaw = 28,
			FrontPitch = -3.3f,
			Recoil = 13.8f,
			ReturnTime = 0.35f,
			// On the left one of its two seats, with the sights in front of them.
			Gunner = Seat.On( -3, 25.4f, 84, 67.5f ) with { IsOutside = true },
			Sight = new( 62, 22, 97 ),
			Zoom = 3,
			Main = new( "57 mm guns", "Weapon_Turrets_SPG9.Single", "vietnam_turrets_muzzleflash_dshk" )
			{
				LoadSound = "Weapon_Foley_Turrets_SPG9.Cycle", Capacity = 300, Load = 8, LoadTime = 2, FireRate = 4, Damage = 110, BlastRadius = 200, ShellSpeed = 1000,
				Spread = 0.001f, Kick = 4500, ShellModel = "models/weapons/shells/m40rr_shell.mdl", BlastFamily = "underbarrelgrenade", ShellsGlow = true
			},
			// The commander, a loader beside each gun, and whoever sets the sights.
			Crew = [Seat.On( -3, -25.4f, 84, 67.5f ) with { IsOutside = true }, Seat.InHatch( 25, 35.5f, 67.5f ) with { Yaw = -30 },
				Seat.InHatch( 25, -35.5f, 67.5f ) with { Yaw = 30 }, Seat.InHatch( -27, 22, 67.5f )]
		},
		Headlight = new( 103, 57.3f, 62.7f ),
		OtherHeadlight = new( 109, -27, 64 ),
		Exhaust = new( new( -52, 71, 57.5f ), new( -0.3f, 1, 0.1f ) )
	};

	/// <summary>
	/// The M42 Duster, two 40 mm Bofors guns in a turret that is open on top, on the hull of an M41 tank. Its weight, engine (500 horsepower, cooled by air
	/// and running on gasoline), its two gears, top speed (45 mph), the 60% hill, its 17.3 inch clearance, how far the guns go up and down (-3 to 85
	/// degrees) and how fast (25 degrees a second), how fast the turret turns (40), their 120 shots a minute each at 875 m/s and its 480 shells are from
	/// Wikipedia and Inetres. Its loaders keep the hoppers of seven topped up with clips of four; here that is 14 shots and then two seconds. The engine
	/// speed, the ratios of the gears, how fast it backs up and turns, how far the barrels slide back, what a shell does and how well its thin steel holds
	/// are estimates. Its sprocket has twelve teeth, for the model's links of 6.3 inches.
	/// The game's only stands there, as one model with its wheels and belts and another for the turret, which has the guns 20 degrees up and ring sights
	/// on arms beside them. Below 7 degrees, the ends of the guns' recoil cylinders go into the front of its wall. How far the machine gun on its rim turns
	/// and how many rounds there are for it are estimates. It has no wreck of its own.
	/// </summary>
	static VehicleDefinition M42 => new()
	{
		Name = "tank_m42",
		Title = "M42 Duster",
		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/military_spg_m42.mdl",
			Pieces = Parts( "military_spg_m42", ["_base"] ),
			// Its model faces backwards.
			Yaw = 180,
			Mass = 22500,
			// Its steel is 9 to 25 mm thick.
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
				RoadWheels = [new( 54.2f, 57, 16.78f ), new( 19.28f, 57, 16.78f ), new( -15.6f, 57, 16.78f ), new( -50.47f, 57, 16.78f ), new( -85.4f, 57, 16.78f )],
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
				Pieces = [new( $"{VehicleModels}/military_spg_m42_tower.mdl" ) { Without = OldBrowning }],
				Dome = [(50.3f, 66), (50.3f, 100)],
				Floor = 69.6f,
				// The two tall shields at its front.
				Plates = BothSides( new BBox( new Vector3( 4, 10.5f, 104 ), new Vector3( 40, 26, 132.2f ) ) ),
				Trunnion = new( -7.6f, 0, 93.6f ),
				Muzzle = new( 115.35f, 5.17f, 93.98f ),
				OtherMuzzle = new( 115.35f, -5.17f, 93.98f ),
				Raised = 20.15f,
				// The guns, and what goes up and down with them: their cradle with the hoppers on top, the chutes for empty cases under its back, and the
				// sights on arms at both sides.
				Barrels = BothSides( new BBox( new Vector3( 14.5f, 0.6f, 98.5f ), new Vector3( 109, 9.9f, 139.5f ) ) ),
				Tilting = [new( new Vector3( -27, -11.8f, 85.5f ), new Vector3( 46, 11.8f, 123.5f ) ), new( new Vector3( -22, -9.9f, 83.5f ), new Vector3( 20, 9.9f, 111 ) ),
					new( new Vector3( -31.5f, -8, 80 ), new Vector3( -17.5f, 8, 93.5f ) ), new( new Vector3( -3, -48.5f, 100 ), new Vector3( 17.5f, -9, 125 ) ),
					new( new Vector3( -5, 9, 100 ), new Vector3( 10, 43, 135 ) )],
				// The .50 cal on a post outside its wall. The post turns and the cradle on it goes up and down.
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
			// It has levers, which nobody can see.
			SteeringWheel = new( 50, 22.3f, 50 ),
			SteeringColumn = new( 0.8f, 0, -0.6f ),
			SteeringWheelRadius = 7
		},
		MassCenter = new( -8, 0, 38 ),
		Horsepower = 500,
		// Its fan, and the torque converter of its gears.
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
		// At the front on the left, with the commander on the right.
		Driver = Seat.On( 36, 22.3f, 38, 21 ) with { Periscope = new( 57, 22.3f, 75 ) },
		Passengers = [Seat.On( 36, -17.4f, 38, 21 )],
		Turret = new()
		{
			TurnSpeed = 40,
			TiltSpeed = 25,
			Pitch = new( -3, 85 ),
			Recoil = 8,
			ReturnTime = 0.3f,
			// On the left one of its two seats, behind the ring sight that stands upright.
			Gunner = Seat.On( -14, 34, 88, 69.6f ) with { IsOutside = true },
			Sight = new( -8, 34.9f, 122.3f ),
			Zoom = 1,
			IsOpenSight = true,
			Main = new( "40 mm guns", "Weapon_Turrets_SPG9.Single", "vietnam_turrets_muzzleflash_dshk" )
			{
				LoadSound = "Weapon_Foley_Turrets_SPG9.Cycle", Capacity = 480, Load = 14, LoadTime = 2, FireRate = 4, Damage = 80, BlastRadius = 160, ShellSpeed = 875,
				Spread = 0.0015f, Kick = 1200, ShellModel = "models/weapons/shells/gren.mdl", BlastFamily = "underbarrelgrenade", ShellsGlow = true
			},
			// The squad leader, who leans over the wall to the .50 cal. It turns as far as they reach round it.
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
	/// The M551 Sheridan, the light tank of the armored cavalry in Vietnam from 1969. Its weight (15.2 t), engine (300 horsepower at 2800 rpm), four gears
	/// forward, top speed (43 mph), the 60% hill, the 33 in wall, its 19 in clearance, how far the gun goes up and down (-8 to 19.5 degrees) and how fast (4
	/// degrees a second), how fast the turret turns (36 degrees a second), its 20 shells and the 3000 rounds of its 7.62 and 1000 of its .50 cal are from
	/// Wikipedia and the AFV Database, and 9 mph in reverse from Inetres. The trench is 7 ft by Inetres and 8 ft by the AFV Database. The ratios of the gears,
	/// how tight it turns, how fast its shells fly and what they do, four shots a minute (which Wikipedia's text has, but no table), the gunsight and its
	/// health are estimates.
	/// It could fire missiles, which are left out, and the canister round, a load of thousands of darts that crews in Vietnam liked best, which is too: its
	/// shells here are high explosive anti-tank ones, which burst. It swam with a screen put up round it, which the game's hasn't got, so it doesn't here.
	/// The game's only ever stands there, as a hull with the wheels in it, a model of both belts and one of the turret, all about 8% bigger than the real one.
	/// Each road wheel is one piece with its arm. The turret turns about the hull's origin, as in the game's own test map, on a ring 76 in across like the
	/// real one's. Its exhaust is at the back in the middle, where a crewman's account puts it. It has no wreck of its own.
	/// </summary>
	static VehicleDefinition M551 => new()
	{
		Name = "tank_m551",
		Title = "M551 Sheridan",
		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/military_m551.mdl",
			Pieces = Parts( "military_m551", ["_body"] ),
			Yaw = 90,
			Mass = 15200,
			// An aluminium hull, which heavy machine guns get through, and a steel turret.
			Health = 2500,
			BulletDamage = 0.15f,
			Wreck = [.. Charred( "military_m551_body" ), .. Charred( "military_m551_tower" ), .. Charred( "military_m551_tracks" )],
			Clearance = 19.4f,
			FrontWheel = new( 73.32f, 52.7f, 17.16f ),
			RearWheel = new( -78.95f, 52.7f, 17.16f ),
			WheelRadius = 17.16f,
			WheelWidth = 18.9f,
			Tracks = new()
			{
				Path = $"{VehicleModels}/drivable/military_m551_tracks.mdl",
				Piece = new( $"{VehicleModels}/military_m551_tracks.mdl" ),
				WheelsInBody = true,
				// A pin, a plate and a pad. Going round the wheels, some plates are no longer than the pins.
				Link = (20, 8),
				RoadWheels = [new( 73.32f, 52.7f, 17.16f ), new( 35.3f, 52.7f, 17.16f ), new( -3.79f, 52.7f, 17.16f ), new( -40.48f, 52.7f, 17.16f ),
					new( -78.95f, 52.7f, 17.16f )],
				RoadWheelRadius = 15.29f,
				// Only the wheel. Its arm is on the inside.
				RoadWheelWidth = 11.4f,
				WheelsOnArms = true,
				Sprocket = new( -113.87f, 47.55f, 30.61f ),
				SprocketRadius = 10,
				SprocketTeeth = 9,
				Idler = new( 113.92f, 48.45f, 30.69f ),
				IdlerRadius = 7.88f,
				BeltWidth = 19.4f
			},
			Turret = new()
			{
				Path = $"{VehicleModels}/drivable/military_m551_turret.mdl",
				Pieces = [new( $"{VehicleModels}/military_m551_tower.mdl" ) { Without = OldBrowning }],
				Ring = new( 0, 0, 68.9f ),
				Dome = [(54, 69), (59, 77), (60, 84), (52, 90), (46, 96), (34, 98)],
				Trunnion = new( 56, 0, 81.15f ),
				Muzzle = new( 128.4f, 0, 81.15f ),
				// The barrel slides back through the shield, which goes up and down with it, and so do the machine gun, the sight and the searchlight on it.
				Barrels = [new( new Vector3( 64, -7, 74 ), new Vector3( 129.5f, 7, 88 ) )],
				Tilting = [new( new Vector3( 44, -24, 70 ), new Vector3( 90, 27, 109 ) )],
				BesideMuzzle = new( 75.4f, -13.4f, 84.9f ),
				// The commander's cupola, with the .50 cal on a bracket at its front.
				Top = new()
				{
					Hatch = new( -19.6f, -21.4f, 101.5f ),
					Radius = 33.5f,
					LidTop = 108,
					LidRadius = 10,
					Hinge = new( -35.4f, -21.4f, 102 ),
					Gun = new( new Vector3( -1, -26, 116 ), new Vector3( 82, -17, 127.5f ) ),
					Added = [SheridanGun.Tilting()],
					Trunnion = new( 11.2f, -21.4f, 120 ),
					Muzzle = SheridanGun.Muzzle,
					LeftHand = SheridanGun.LeftHand,
					RightHand = SheridanGun.RightHand,
					Ejector = SheridanGun.Ejector
				}
			},
			// It has a T-bar, which nobody can see.
			SteeringWheel = new( 60, 0, 40 ),
			SteeringColumn = new( 0.8f, 0, -0.6f ),
			SteeringWheelRadius = 7
		},
		MassCenter = new( -12, 0, 40 ),
		Horsepower = 300,
		// 255 of them net, and the cross drive takes some.
		WheelPower = 0.7f,
		IsDiesel = true,
		MaxRpm = 2800,
		Cylinders = 6,
		IsTwoStroke = true,
		ShiftRpm = 2700,
		// Low enough for the 60% hill.
		Gears = [5, 2.6f, 1.55f, 1],
		// It has a torque converter.
		Stall = 2.5f,
		// Its sprocket takes nine of the game's links of 6.29 in a turn.
		TyreRadius = 9.01f,
		AxleRatio = 3.49f,
		TopSpeed = 43,
		ReverseSpeed = 9,
		TurningCircle = 18,
		Braking = 0.4f,
		// Light road wheels with rubber on them, as the M113's.
		RollingResistance = 0.03f,
		DragArea = 6,
		// The top of the cupola. Its aerials stand much higher.
		Roof = 108,
		Driver = Seat.On( 56, 0, 34, 21 ) with { Periscope = new( 76, 0, 67.5f ) },
		Turret = new()
		{
			TurnSpeed = 36,
			TiltSpeed = 4,
			Pitch = new( -8, 19.5f ),
			// The driver's hatch, and the deck over the engine.
			FrontYaw = 12,
			FrontPitch = -5,
			RearYaw = 158,
			RearPitch = -5,
			Recoil = 10,
			// On the right, ahead of the commander.
			Gunner = Seat.On( 24, -20, 40, 21 ) with { Periscope = new( 30, -22, 98 ) },
			Sight = new( 73, -2.6f, 92.5f ),
			Zoom = 4,
			// The blast of the artillery in the game, whose shells are nearer its size.
			Main = new( "152 mm gun", "Weapon_Turrets_M40RR.Single", "vietnam_turrets_muzzleflash_recoilless" )
			{
				LoadSound = "Weapon_Foley_Turrets_M40RR.Cycle", Capacity = 20, LoadTime = 15, Damage = 300, BlastRadius = 500, ShellSpeed = 680, Piercing = 1400,
				Spread = 0.0008f, Kick = 22000, ShellModel = "models/weapons/shells/m40rr_shell.mdl", BlastFamily = "artillery"
			},
			Beside = M60( 3000 ) with { Title = "7.62 mm machine gun", Casings = null, Spread = 0.002f },
			TopGunner = Seat.InHatch( -17, -21.4f, 70 ),
			Top = Browning( 1000 ),
			// The loader, standing in the hatch on the left.
			Crew = [Seat.InHatch( -17, 14, 60 )]
		},
		// Troops rode on the deck over the engine.
		Passengers = [Seat.OnRoof( -100, 55, 68.6f ), Seat.OnRoof( -100, -55, 68.6f ), Seat.OnRoof( -118, 50, 69.4f ), Seat.OnRoof( -118, -50, 69.4f )],
		Headlight = new( 65, 45.7f, 64.6f ),
		OtherHeadlight = new( 65, -45.7f, 64.6f ),
		Exhaust = new( new( -128, 0, 60 ), new( -1, 0, 0.3f ) )
	};

	/// <summary>
	/// The M107, the US Army's 175 mm self-propelled gun in Vietnam from 1966: a long gun on an open mount at the back of a light tracked hull, firing high
	/// explosive shells some 20 miles. Its weight (28.2 t), engine (405 horsepower at 2300 rpm, a diesel), four gears forward, top speed (34 mph), the 60% hill,
	/// the 40 in wall, the 84 in trench, its 17.4 in clearance and 24 ft turning circle, how far the gun turns (30 degrees each way) and goes up and down (-2 to
	/// 65 degrees) and how fast (8 and 6 degrees a second), its two shells on board and who rides where are from the AFV Database. The shell (66.6 kg at 914 m/s)
	/// is from the FAS, and one shot a minute at the quickest from Wikipedia. The gun's recoil is 28 to 70 in by how high it points; this has the 28 in that it
	/// keeps to at the top. The ratios of the gears, reverse, what a shell does and how hard it kicks, and the gunsight are estimates. MCV has no sound for so big
	/// a gun, so it has the recoilless rifle's.
	/// Its spade at the back, which it let down into the ground to fire, stays up here, as the game's has it for driving. Its rear road wheels were also its
	/// idlers; here they stay sprung road wheels, and a point just behind the last one stands in for the idler that the belt goes round.
	/// The game's only ever stands there, as a hull with the belts and wheels in it and the gun on its mount as a model of its own, about as big as the real
	/// one, with the bottom of the belts 2 in above its origin. The mount turns about the middle of its round base. The loading tray behind the breech swings
	/// aside in the game's models of the gun raised; here it goes up and down with the gun.
	/// </summary>
	static VehicleDefinition M107 => new()
	{
		Name = "tank_m107",
		Title = "M107 175 mm gun",
		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/military_spg_m107.mdl",
			// The one with its spade up.
			Pieces = Parts( "military_spg_m107", ["_base_mounted"] ),
			Yaw = 90,
			Offset = new( 0, 0, -1.97f ),
			Mass = 28200,
			// Aluminium 13 mm thick in front of the driver, and nothing round the gun's crew.
			Health = 2500,
			BulletDamage = 0.15f,
			Wreck = [.. Enumerable.Range( 1, 18 ).Select( i => new VehicleShape.Fragment( $"{VehicleModels}/military_spg_m107_gib{i:00}.mdl" ) )],
			Clearance = 18.8f,
			FrontWheel = new( 23.92f, 49.7f, 22.41f ),
			RearWheel = new( -155.58f, 49.7f, 22.41f ),
			WheelRadius = 22.41f,
			WheelWidth = 21.6f,
			Tracks = new()
			{
				Path = $"{VehicleModels}/drivable/military_spg_m107_tracks.mdl",
				Link = (28, 16),
				RoadWheels = [new( 23.92f, 49.7f, 22.41f ), new( -20.6f, 49.7f, 22.41f ), new( -66.06f, 49.7f, 22.41f ), new( -110.12f, 49.7f, 22.41f ),
					new( -155.58f, 49.7f, 22.41f )],
				RoadWheelRadius = 20.36f,
				// With the caps on their hubs, which stand out further than the belt.
				RoadWheelWidth = 19.8f,
				Sprocket = new( 60.82f, 49.86f, 35.48f ),
				SprocketRadius = 16.94f,
				// Its links are 10.21 in long, so nine go round it in a turn.
				SprocketTeeth = 9,
				// Where the belt ends behind the last road wheel, which it goes round.
				Idler = new( -177.6f, 49.7f, 22.41f ),
				IdlerRadius = 1,
				BeltWidth = 21.6f
			},
			Turret = new()
			{
				Path = $"{VehicleModels}/drivable/military_spg_m107_turret.mdl",
				Pieces = Parts( "military_spg_m107", ["_cannon"] ),
				// The middle of the mount's round base.
				Ring = new( -117.47f, 0, 60.03f ),
				Dome = [(47.6f, 58.8f), (47.6f, 60.03f)],
				Floor = 60.03f,
				// Its trunnions are 11 in below the line of the barrel.
				Trunnion = new( -101.25f, 0, 101.1f ),
				Muzzle = new( 350.36f, 0, 112.33f ),
				// The barrel, and what goes up and down with it: the cradle with its cylinders, the breech, and the loading tray and rammer behind that.
				Barrels = [new( new Vector3( -135.59f, -12.17f, 100.21f ), new Vector3( 350.41f, 12.17f, 124.56f ) )],
				Tilting = [new( new Vector3( -205.33f, -15.74f, 68.99f ), new Vector3( 31.7f, 15.74f, 126.43f ) ), new( new Vector3( -98.37f, -18.63f, 96.6f ), new Vector3( -5.01f, 18.63f, 123.94f ) ),
					new( new Vector3( -193.39f, -18.7f, 65.68f ), new Vector3( -136.26f, 4.11f, 132.29f ) )]
			},
			// It has levers, which nobody can see.
			SteeringWheel = new( 0, 20.65f, 45 ),
			SteeringColumn = new( 0.8f, 0, -0.6f ),
			SteeringWheelRadius = 7
		},
		// Between its engine at the front and its gun at the back.
		MassCenter = new( -55, 0, 48 ),
		Horsepower = 405,
		// Its fan, and the torque converter of its gears.
		WheelPower = 0.7f,
		IsDiesel = true,
		MaxRpm = 2300,
		Cylinders = 8,
		IsTwoStroke = true,
		ShiftRpm = 2200,
		Gears = [5.5f, 2.8f, 1.6f, 1],
		Stall = 2.5f,
		// Its sprocket takes nine of the game's links of 10.21 in a turn.
		TyreRadius = 14.62f,
		AxleRatio = 5.88f,
		TopSpeed = 34,
		ReverseSpeed = 8,
		TurningCircle = 24,
		Braking = 0.4f,
		// Its belts have rubber pads, as the M113's.
		RollingResistance = 0.03f,
		DragArea = 8,
		Roof = 137,
		// At the front on the left, under the hatch with three periscopes; the engine is on the right.
		Driver = Seat.On( -0.2f, 20.65f, 34, 21 ) with { Periscope = new( 14, 20.65f, 71 ) },
		// The two loaders, on the seats at the back on the right, facing the gun.
		Passengers = [Seat.On( -142.6f, -48.15f, 72.77f, 44.7f, 29, 90 ) with { IsOutside = true }, Seat.On( -160.6f, -48.15f, 72.77f, 44.7f, 29, 90 ) with { IsOutside = true }],
		Turret = new()
		{
			TurnSpeed = 8,
			TiltSpeed = 6,
			Pitch = new( -2, 65 ),
			Yaw = new( -30, 30 ),
			Recoil = 28,
			ReturnTime = 2,
			// On the little seat on the left of the mount, by the trunnion.
			Gunner = Seat.On( -96.1f, 36.6f, 84, 72.5f ) with { IsOutside = true },
			// Its telescope, out on the left where the cradle's cylinders don't fill the view.
			Sight = new( -88, 33, 114 ),
			Zoom = 4,
			IsOpenSight = true,
			Main = new( "175 mm gun", "Weapon_Turrets_M40RR.Single", "vietnam_turrets_muzzleflash_recoilless" )
			{
				LoadSound = "Weapon_Foley_Turrets_M40RR.Cycle", Capacity = 2, LoadTime = 60, Damage = 600, BlastRadius = 1000, ShellSpeed = 914, Piercing = 3000,
				Spread = 0.0005f, Kick = 30000, ShellModel = "models/weapons/shells/m40rr_shell.mdl", BlastFamily = "artillery"
			},
			// The assistant gunner, standing on the platform on the right of the mount.
			Crew = [Seat.InHatch( -96.6f, -33.7f, 72.5f )]
		},
		Headlight = new( 56, 47.55f, 65.5f ),
		OtherHeadlight = new( 56, -47.55f, 65.5f ),
		// Over the engine, at the front on the right.
		Exhaust = new( new( 20, -40, 74 ), new( 0, -0.3f, 1 ) )
	};

	/// <summary>The same on the right as on the left.</summary>
	static BBox[] BothSides( params BBox[] left ) =>
		[.. left, .. left.Select( box => new BBox( new Vector3( box.Mins.x, -box.Maxs.y, box.Mins.z ), new Vector3( box.Maxs.x, -box.Mins.y, box.Maxs.z ) ) )];
}
