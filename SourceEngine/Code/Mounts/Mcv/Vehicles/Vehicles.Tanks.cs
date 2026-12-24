using Source1.Mcv;
using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

/// <summary>The tanks.</summary>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The T-55, a tank.</summary>
	/// <remarks>
	/// <para>From the Russian data for it: its weight, engine (581 horsepower at 2000 rpm), top speed, cross-country speed, the hill that
	/// it climbs (32 degrees), its 43 shells and 3500 rounds, how far the gun goes up and down, how fast its turret turns (15 degrees a
	/// second), and its final drive of 6.706.</para>
	/// <para>The gears themselves weren't in anything that could be read. The ones here go with the rest: with them, the tank's 13 teeth
	/// and links of 137 mm, 2000 rpm in the fifth are the 50 km/h that it is known for.</para>
	/// <para>Estimates: how fast the gun goes up and down, and 7 shells a minute.</para>
	/// <para>Model: in the game the tank only ever stands there, as one model with belts and all and another for the turret. There is
	/// nothing inside to see.</para>
	/// </remarks>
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
			// The game has no health for a tank. With this much, five rockets of an RPG-7 destroy it, or two shells of a T-55.
			Health = 3500,
			BulletDamage = 0,
			Wreck =
			[
				new( $"{VehicleModels}/military_tank_t55_gib01.mdl" ),
				new( $"{VehicleModels}/military_tank_t55_gib08.mdl" ),
				.. new[] { 2, 3, 4, 5, 6, 7, 9, 11 }
					.Select( i => new VehicleShape.Fragment( $"{VehicleModels}/military_tank_t55_gib{i:00}.mdl" ) )
			],

			Clearance = 16.7f,
			FrontWheel = new( 81.24f, 57.4f, 20.47f ),
			RearWheel = new( -78.32f, 57.4f, 20.47f ),
			WheelRadius = 20.47f,
			WheelWidth = 22.8f,

			Tracks = new()
			{
				Path = $"{VehicleModels}/drivable/military_tank_t55_tracks.mdl",
				Link = (20, 36),
				RoadWheels =
				[
					new( 81.24f, 57.4f, 20.47f ),
					new( 31.4f, 57.4f, 20.47f ),
					new( -5.83f, 57.4f, 20.47f ),
					new( -42.49f, 57.4f, 20.47f ),
					new( -78.32f, 57.4f, 20.47f )
				],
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

				Pieces =
				[
					new( $"{VehicleModels}/military_tank_t55_tower.mdl" )
					{
						// The machine gun on the turret's roof. Another one goes in its mount.
						Omitted =
						[
							new( new Vector3( -17.3f, -25.6f, 105.6f ), new Vector3( -7.5f, -18.8f, 114.4f ) ),
							new( new Vector3( -9, -24.9f, 105.9f ), new Vector3( 38, -20.5f, 115 ) ),
							new( new Vector3( -5, -25, 111.4f ), new Vector3( 1.3f, -19.5f, 112.4f ) ),
							new( new Vector3( -8, -19.9f, 106.4f ), new Vector3( 1.8f, -9.2f, 113.6f ) )
						]
					}
				],

				// What is solid starts at the deck, so that nothing gets through between the hull and the turret.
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

			// The driver steers with levers that nobody can see. These values only place the driver's hands.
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
		// The T-55 has no torque converter. This is how much harder a diesel pulls when it turns slowly, and it gets the tank up the hill
		// that it should climb.
		Stall = 1.2f,
		TyreRadius = 11.16f,
		// The final drive, with the gears that bring the engine's speed up before the gearbox.
		AxleRatio = 6.706f * 0.7f,

		TopSpeed = 31,
		ReverseSpeed = 4.7f,
		// The tank turns about the track that stands still.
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
			// Pointing back, the gun has to stay above two fuel drums.
			RearYaw = 155,
			RearPitch = 6,
			Gunner = Seat.On( 10, 22, 38, 20 ) with { Periscope = new( 13, 25.5f, 106 ) },
			Sight = new( 63, 14.6f, 81 ),
			Zoom = 3.5f,
			// The blast is that of the artillery in the game, whose shells are as big.
			Main = new( "100 mm gun", "Weapon_Turrets_M40RR.Single", "vietnam_turrets_muzzleflash_recoilless" )
			{
				LoadSound = "Weapon_Foley_Turrets_M40RR.Cycle",
				Capacity = 43, LoadTime = 8.6f,
				Damage = 250, BlastRadius = 450, ShellSpeed = 900, Piercing = 1400, Spread = 0.0005f, Kick = 22000,
				ShellModel = "models/weapons/shells/m40rr_shell.mdl", BlastFamily = "artillery"
			},
			Beside = new( "7.62 mm machine gun", "Weapon_PK.Single", "vietnam_turrets_muzzleflash_dshk" )
			{
				Capacity = 3500, Load = 250, LoadTime = 8,
				Damage = 45, Spread = 0.002f
			},
			// The gunner on the roof stands high enough to see over the gun, and far enough back for its grips.
			TopGunner = Seat.InHatch( -28, -23.4f, 62 ),
			Top = new( "12.7 mm machine gun", "Weapon_Turrets_DSHK.Single", "vietnam_turrets_muzzleflash_dshk" )
			{
				Capacity = 300, Load = 50, LoadTime = 5, FireRate = 8,
				Damage = 55, Spread = 0.0025f
			}
		},

		Passengers = [Seat.OnRoof( -92, 66, 64 ), Seat.OnRoof( -92, -66, 65.3f ), Seat.OnRoof( -52, -66, 65.3f )],

		// Both headlights are to the right of the middle.
		Headlight = new( 99, -10.9f, 60.6f ),
		OtherHeadlight = new( 99, -19.8f, 60.6f ),
		Exhaust = new( new( -63, 71, 56 ), new( -0.3f, 1, 0.1f ) )
	};

	/// <summary>The PT-76B, the amphibious light tank, with the 12.7 mm machine gun on its roof that some had.</summary>
	/// <remarks>
	/// <para>From Wikipedia and the Federation of American Scientists: its weight, engine (240 horsepower at 1800 rpm), four gears, top
	/// speed on land (44 km/h) and in the water (10.2 km/h), its 40 shells and 1000 rounds, how far the gun goes up and down (-4 to 30
	/// degrees), and the two water jets that it swims and steers with. It shuts one of those to turn where it is.</para>
	/// <para>Estimates: the ratios of the gears, how fast it backs up, how fast the turret and the gun turn, the gunsight and what its
	/// shells do.</para>
	/// <para>Model: in the game the tank only stands there, as one model for the hull and the wheels, one for the turret and one for both
	/// belts. Each belt is one strip with its links as teeth on it. The sprocket counts as ten teeth for those links, as the game's belts
	/// go round it. The model is about a fifteenth bigger than the real one, and floats as deep as that would. It has no wreck.</para>
	/// </remarks>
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
			// The steel is 5 to 20 mm thick.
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

				RoadWheels =
				[
					new( 52.37f, 55.98f, 14.87f ),
					new( 19.3f, 55.98f, 14.87f ),
					new( -13.93f, 55.98f, 14.87f ),
					new( -47.06f, 55.98f, 14.87f ),
					new( -78.51f, 55.98f, 14.87f ),
					new( -111, 55.98f, 14.87f )
				],

				RoadWheelRadius = 14.29f,
				RoadWheelWidth = 7.4f,
				Sprocket = new( -140.5f, 55.94f, 21.05f ),
				SprocketRadius = 12.32f,
				SprocketTeeth = 10,
				Idler = new( 82.74f, 55.97f, 22.22f ),
				IdlerRadius = 8.88f,
				BeltWidth = 16.6f
			},

			// The hull is a boat's, and wide out over the tracks above them.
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

				// The jets come out of the back. They draw the water in from underneath.
				Nozzles = [new( -164, 34.6f, 48 ), new( -164, -34.6f, 48 )],
				Intake = new( -120, 0, 16 ),
				Skims = false,
				ModelScale = 1.07f
			},

			Turret = new()
			{
				Path = $"{VehicleModels}/drivable/military_tank_pt76_turret.mdl",

				Pieces =
				[
					new( $"{VehicleModels}/military_tank_pt76_tower.mdl" )
					{
						// The machine gun on the turret's roof. Another one goes in its mount, as on the T-55.
						Omitted =
						[
							new( new Vector3( 4.3f, -15.3f, 91.4f ), new Vector3( 14.1f, -8.5f, 100.6f ) ),
							new( new Vector3( 12.6f, -14.4f, 91.8f ), new Vector3( 62, -9.9f, 102 ) ),
							new( new Vector3( 16.6f, -14.8f, 97.3f ), new Vector3( 23.3f, -8.7f, 98.5f ) ),
							new( new Vector3( 13.5f, -9.6f, 92.2f ), new Vector3( 23.6f, 2, 99.7f ) )
						]
					}
				],

				Ring = new( -0.95f, 0, 63.7f ),
				Dome = [(46.5f, 63.7f), (41.4f, 72), (35, 80), (32, 86), (22, 90)],
				Trunnion = new( 32, 0, 74.25f ),
				Muzzle = new( 151.9f, 0, 74.2f ),
				// The barrel slides back in the mantlet. The mantlet goes up and down with the barrel, and so do the gunsight and the
				// machine gun in the mantlet.
				Barrels = [new( new Vector3( 38, -6, 68.5f ), new Vector3( 153, 6, 80 ) )],
				Tilting = [new( new Vector3( 33.5f, -10.5f, 67.5f ), new Vector3( 48.5f, 16, 81.5f ) )],
				BesideMuzzle = new( 47.8f, -9, 75.7f ),

				// The machine gun on the roof, on a bracket ahead of the loader's half of the hatch. Whoever stands in the hatch turns it.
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

			// The driver steers with levers that nobody can see. These values only place the driver's hands.
			SteeringWheel = new( 74, 1.3f, 45 ),
			SteeringColumn = new( 0.8f, 0, -0.6f ),
			SteeringWheelRadius = 7
		},

		// With the weight here, it floats level.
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

		// In the water, nearly all of the engine's power goes to the jets.
		Jets = new()
		{
			Engines = 1,
			Flow = 4,
			PumpShare = 0.9f,
			Deflection = 30,
			Astern = 0.5f,
			Draft = 3.2f,
			Turning = "Where it is, one jet pushing ahead and the other astern"
		},

		// The tank turns about the track that stands still.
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
			// Pointing back, the gun has to stay above the boxes over the exhaust.
			RearYaw = 140,
			RearPitch = 1,
			// The commander aims the gun, under the cupola on the left.
			Gunner = Seat.On( -4, 14, 42, 22 ) with { Periscope = new( -1.7f, 11.5f, 93 ) },
			Sight = new( 44, 12.5f, 75.7f ),
			Zoom = 4,
			Main = new( "76 mm gun", "Weapon_Turrets_M40RR.Single", "vietnam_turrets_muzzleflash_recoilless" )
			{
				LoadSound = "Weapon_Foley_Turrets_M40RR.Cycle",
				Capacity = 40, LoadTime = 8,
				Damage = 180, BlastRadius = 350, ShellSpeed = 680, Piercing = 500, Spread = 0.0006f, Kick = 6300,
				ShellModel = "models/weapons/shells/m40rr_shell.mdl", BlastFamily = "artillery"
			},
			Beside = new( "7.62 mm machine gun", "Weapon_PK.Single", "vietnam_turrets_muzzleflash_dshk" )
			{
				Capacity = 1000, Load = 250, LoadTime = 8,
				Damage = 45, Spread = 0.002f
			},
			TopGunner = Seat.InHatch( -8.5f, -12, 53 ),
			Top = new( "12.7 mm machine gun", "Weapon_Turrets_DSHK.Single", "vietnam_turrets_muzzleflash_dshk" )
			{
				Capacity = 300, Load = 50, LoadTime = 5, FireRate = 8,
				Damage = 55, Spread = 0.0025f
			}
		},

		// Infantry rode on the engine deck, in the water too.
		Passengers =
		[
			Seat.OnRoof( -65, 56, 62.3f ),
			Seat.OnRoof( -65, -56, 62.3f ),
			Seat.OnRoof( -95, 56, 62.3f ),
			Seat.OnRoof( -95, -56, 62.3f )
		],

		Headlight = new( 96.3f, -34, 59.6f ),
		OtherHeadlight = new( 96.3f, 30, 59.6f ),
		Exhaust = new( new( -139.6f, 38.9f, 66 ), new( -1, 0, 0.3f ) )
	};

	/// <summary>The M551 Sheridan, the light tank of the armored cavalry in Vietnam from 1969.</summary>
	/// <remarks>
	/// <para>From Wikipedia and the AFV Database: its weight (15.2 t), engine (300 horsepower at 2800 rpm), four gears forward, top speed
	/// (43 mph), the 60% hill, the 33 in wall, its 19 in clearance, how far the gun goes up and down (-8 to 19.5 degrees) and how fast (4
	/// degrees a second), how fast the turret turns (36 degrees a second), its 20 shells and the 3000 rounds of its 7.62 and 1000 of its
	/// .50 cal. From Inetres: 9 mph in reverse. The trench is 7 ft by Inetres and 8 ft by the AFV Database.</para>
	/// <para>Estimates: the ratios of the gears, how tight it turns, how fast its shells fly and what they do, four shots a minute (which
	/// Wikipedia's text has, but no table), the gunsight and its health.</para>
	/// <para>Left out: the missiles that it could fire, and the canister round, a load of thousands of darts that crews in Vietnam liked
	/// best. Its shells here are high explosive anti-tank ones, which burst. The real one swam with a screen put up round it. The game's
	/// hasn't got that, so it doesn't swim here.</para>
	/// <para>Model: in the game it only ever stands there, as a hull with the wheels in it, a model of both belts and one of the turret,
	/// all about 8% bigger than the real one. Each road wheel is one piece with its arm. The turret turns about the hull's origin, as in
	/// the game's own test map, on a ring 76 in across like the real one's. The exhaust is at the back in the middle, where a crewman's
	/// account puts it. It has no wreck of its own.</para>
	/// </remarks>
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
			// The hull is aluminum, which heavy machine guns get through, and the turret is steel.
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
				// Each link has a pin, a plate and a pad. Where a belt goes round the wheels, some plates are no longer than the pins.
				Link = (20, 8),
				RoadWheels =
				[
					new( 73.32f, 52.7f, 17.16f ),
					new( 35.3f, 52.7f, 17.16f ),
					new( -3.79f, 52.7f, 17.16f ),
					new( -40.48f, 52.7f, 17.16f ),
					new( -78.95f, 52.7f, 17.16f )
				],
				RoadWheelRadius = 15.29f,
				// The width of only the wheel. Its arm is on the inside.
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
				Pieces = [new( $"{VehicleModels}/military_m551_tower.mdl" ) { Without = OldBrowningMaterial }],
				Ring = new( 0, 0, 68.9f ),
				Dome = [(54, 69), (59, 77), (60, 84), (52, 90), (46, 96), (34, 98)],
				Trunnion = new( 56, 0, 81.15f ),
				Muzzle = new( 128.4f, 0, 81.15f ),
				// The barrel slides back through the shield. The shield goes up and down with the barrel, and so do the machine gun, the
				// sight and the searchlight on the shield.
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

			// The driver steers with a T-bar that nobody can see. These values only place the driver's hands.
			SteeringWheel = new( 60, 0, 40 ),
			SteeringColumn = new( 0.8f, 0, -0.6f ),
			SteeringWheelRadius = 7
		},

		MassCenter = new( -12, 0, 40 ),
		Horsepower = 300,
		// 255 of the horsepower are net, and the cross drive takes some of those.
		WheelPower = 0.7f,
		IsDiesel = true,
		MaxRpm = 2800,
		Cylinders = 6,
		IsTwoStroke = true,
		ShiftRpm = 2700,
		// The first gear is low enough for the 60% hill.
		Gears = [5, 2.6f, 1.55f, 1],
		// The Sheridan has a torque converter.
		Stall = 2.5f,
		// The sprocket takes nine of the game's links in a turn. A link is 6.29 inches long.
		TyreRadius = 9.01f,
		AxleRatio = 3.49f,

		TopSpeed = 43,
		ReverseSpeed = 9,
		TurningCircle = 18,
		Braking = 0.4f,
		// The road wheels are light and have rubber on them, as the M113's do.
		RollingResistance = 0.03f,
		DragArea = 6,

		// The top of the cupola. The aerials stand much higher.
		Roof = 108,
		Driver = Seat.On( 56, 0, 34, 21 ) with { Periscope = new( 76, 0, 67.5f ) },

		Turret = new()
		{
			TurnSpeed = 36,
			TiltSpeed = 4,
			Pitch = new( -8, 19.5f ),
			// The gun has to stay above the driver's hatch in front, and above the deck over the engine at the back.
			FrontYaw = 12,
			FrontPitch = -5,
			RearYaw = 158,
			RearPitch = -5,
			Recoil = 10,
			// The gunner sits on the right, ahead of the commander.
			Gunner = Seat.On( 24, -20, 40, 21 ) with { Periscope = new( 30, -22, 98 ) },
			Sight = new( 73, -2.6f, 92.5f ),
			Zoom = 4,
			// The blast is that of the artillery in the game, whose shells are nearer to this size.
			Main = new( "152 mm gun", "Weapon_Turrets_M40RR.Single", "vietnam_turrets_muzzleflash_recoilless" )
			{
				LoadSound = "Weapon_Foley_Turrets_M40RR.Cycle",
				Capacity = 20, LoadTime = 15,
				Damage = 300, BlastRadius = 500, ShellSpeed = 680, Piercing = 1400, Spread = 0.0008f, Kick = 22000,
				ShellModel = "models/weapons/shells/m40rr_shell.mdl", BlastFamily = "artillery"
			},
			Beside = M60( 3000 ) with { Title = "7.62 mm machine gun", Casings = null, Spread = 0.002f },
			TopGunner = Seat.InHatch( -17, -21.4f, 70 ),
			Top = Browning( 1000 ),
			// The loader, standing in the hatch on the left.
			Crew = [Seat.InHatch( -17, 14, 60 )]
		},

		// Troops rode on the deck over the engine.
		Passengers =
		[
			Seat.OnRoof( -100, 55, 68.6f ),
			Seat.OnRoof( -100, -55, 68.6f ),
			Seat.OnRoof( -118, 50, 69.4f ),
			Seat.OnRoof( -118, -50, 69.4f )
		],

		Headlight = new( 65, 45.7f, 64.6f ),
		OtherHeadlight = new( 65, -45.7f, 64.6f ),
		Exhaust = new( new( -128, 0, 60 ), new( -1, 0, 0.3f ) )
	};

	/// <summary>
	/// The M60, the US main battle tank, with a 105 mm gun and the commander's own .50 in a small turret on top. Few M60s but the ones that
	/// laid bridges went to Vietnam; the game has it all the same.
	/// </summary>
	/// <remarks>
	/// <para>From the AFV Database: its weight (46.3 t), engine (750 horsepower at 2400 rpm, a diesel, 643 of that net), two gears with a
	/// torque converter, top speed (30 mph), the 60% hill, 36 in wall and 102 in trench, how fast its turret and gun move (24 and 4 degrees
	/// a second), how far the gun goes up and down (-9 to 19 degrees), its 57 shells, 5,950 rounds for the machine gun next to the gun and
	/// 900 for the .50, and how far that one goes up and down (-10 to 54 degrees).</para>
	/// <para>Estimates: how fast it backs up, its gears' ratios, how long a shell takes to load, how fast it flies and what it does.</para>
	/// <para>It turns on the spot.</para>
	/// <para>Model: all of the hatches are shut, so the crew see through periscopes. The rollers that the belts run back over stand
	/// still.</para>
	/// </remarks>
	static VehicleDefinition M60Tank => new()
	{
		Name = "tank_m60",
		Title = "M60 Tank",

		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/military_tank_m60.mdl",
			Pieces = [new( $"{VehicleModels}/military_tank_m60.mdl" )],
			Offset = new( 0, 0, 0.4f ),

			Mass = 46300,
			// The steel in front is up to 14 cm thick.
			Health = 4000,
			BulletDamage = 0,
			Wreck = Burnt( "military_tank_m60_gib", 8 ),

			Clearance = 17,
			FrontWheel = new( 60.29f, 57.1f, 17.52f ),
			RearWheel = new( -116.99f, 57.1f, 17.52f ),
			WheelRadius = 17.52f,
			WheelWidth = 27.2f,

			Tracks = new()
			{
				Path = $"{VehicleModels}/drivable/military_tank_m60_tracks.mdl",
				Piece = new( $"{VehicleModels}/military_tank_m60_track_l.mdl" ),
				OtherPiece = new( $"{VehicleModels}/military_tank_m60_track_r.mdl" ),
				WheelsInBody = true,
				// What counts as the plate here is the guide in the middle of each link. The pins are in two rows.
				Link = (20, 28),

				RoadWheels =
				[
					new( 60.29f, 57.1f, 17.52f ),
					new( 24.59f, 57.1f, 17.52f ),
					new( -11.19f, 57.1f, 17.52f ),
					new( -46.36f, 57.1f, 17.52f ),
					new( -81.69f, 57.1f, 17.52f ),
					new( -116.99f, 57.1f, 17.52f )
				],

				RoadWheelRadius = 13.75f,
				RoadWheelWidth = 21,
				Sprocket = new( -146.2f, 57.1f, 39.75f ),
				SprocketRadius = 13.75f,
				SprocketTeeth = 11,
				Idler = new( 87.85f, 57.1f, 37.12f ),
				IdlerRadius = 13.75f,
				BeltWidth = 27.2f
			},

			Turret = new()
			{
				Path = $"{VehicleModels}/drivable/military_tank_m60_turret.mdl",
				Pieces = [new( $"{VehicleModels}/military_tank_m60_tower.mdl" )],
				Ring = new( 0, 0, 66.6f ),
				Dome = [(50, 66.7f), (52, 78), (50, 90), (42, 100), (30, 106)],
				Trunnion = new( 44, -1.75f, 81.6f ),
				Muzzle = new( 218, -1.75f, 81.7f ),
				Barrels = [new( new Vector3( 72.8f, -11.7f, 75.7f ), new Vector3( 218.3f, 8.4f, 88.7f ) )],
				// The shield that goes up and down with the barrel, and the searchlight on the shield.
				Tilting = [new( new Vector3( 32, -26, 68 ), new Vector3( 88.3f, 23, 108.6f ) )],
				BesideMuzzle = new( 60.5f, 10.5f, 88 ),

				Top = new()
				{
					Hatch = new( -25.3f, -21.9f, 106 ),
					Radius = 36,
					// The lid of the hatch stays shut.
					LidTop = 0,
					Hinge = new( -40, -21.9f, 122 ),
					Gun = new( new Vector3( -11.4f, -35.5f, 110.6f ), new Vector3( 37, -6.8f, 125.7f ) ),
					Trunnion = new( -3, -21.9f, 118.6f ),
					Muzzle = new( 36.8f, -21.95f, 118.6f ),
					LeftHand = new( -16, -19, 112 ),
					RightHand = new( -16, -25, 112 ),
					Ejector = new( 2, -26, 118 )
				}
			},

			// The driver steers with a T-bar that nobody can see. These values only place the driver's hands.
			SteeringWheel = new( 68, 0, 42 ),
			SteeringColumn = new( 0.8f, 0, -0.6f ),
			SteeringWheelRadius = 7
		},

		MassCenter = new( -24, 0, 48 ),
		Horsepower = 750,
		// 643 of the horsepower are net, and the cross drive takes some of those.
		WheelPower = 0.7f,
		IsDiesel = true,
		MaxRpm = 2400,
		Cylinders = 12,
		ShiftRpm = 2250,
		Gears = [3, 1],
		Stall = 3,
		TyreRadius = 12.15f,
		AxleRatio = 5.78f,

		TopSpeed = 30,
		ReverseSpeed = 10,
		TurningCircle = 20,
		Braking = 0.45f,
		RollingResistance = 0.035f,
		DragArea = 8,

		// The top of the cupola. The aerial stands much higher.
		Roof = 126,
		Driver = Seat.On( 50, 0, 25, 19 ) with { Periscope = new( 68, 0, 69 ) },

		Turret = new()
		{
			TurnSpeed = 24,
			TiltSpeed = 4,
			Pitch = new( -9, 19 ),
			// Pointing back, the gun has to stay above the deck over the engine.
			RearYaw = 125,
			RearPitch = 1,
			Recoil = 13,
			// The gunner sits on the right, ahead of the commander.
			Gunner = Seat.On( 14, -20, 50, 32 ) with { Periscope = new( 34, -21, 109 ) },
			Sight = new( 74, -18, 87 ),
			Zoom = 6,
			Main = new( "105 mm gun", "Weapon_Turrets_M40RR.Single", "vietnam_turrets_muzzleflash_recoilless" )
			{
				LoadSound = "Weapon_Foley_Turrets_M40RR.Cycle",
				Capacity = 57, LoadTime = 7,
				Damage = 260, BlastRadius = 450, ShellSpeed = 1170, Piercing = 1700, Spread = 0.0005f, Kick = 24000,
				ShellModel = "models/weapons/shells/m40rr_shell.mdl", BlastFamily = "artillery"
			},
			Beside = M60( 5950 ) with { Title = "7.62 mm machine gun", Casings = null, Load = 250, Spread = 0.002f },
			TopGunner = Seat.On( -28, -22, 68, 48 ) with { Periscope = new( -12, -22, 131 ) },
			Top = Browning( 900 ) with { Casings = null },
			TopPitch = new( -10, 54 )
		},

		// Troops rode on the deck over the engine, out of the way of the turret.
		Passengers =
		[
			Seat.On( -118, 34, 76.3f, 65.7f, 29, 90 ) with { IsOutside = true },
			Seat.On( -118, -34, 76.3f, 65.7f, 29, -90 ) with { IsOutside = true },
			Seat.On( -140, 34, 76.3f, 65.7f, 29, 90 ) with { IsOutside = true },
			Seat.On( -140, -34, 76.3f, 65.7f, 29, -90 ) with { IsOutside = true }
		],

		Headlight = new( 84, 26.9f, 61 ),
		// The exhaust comes out through the grilles at the back.
		Exhaust = new( new( -159, 0, 58 ), Vector3.Backward )
	};

	/// <summary>
	/// The M60 with a searchlight over its gun and a .50 out in the open on a lower cupola. The commander stands in the hatch behind that.
	/// The searchlight doesn't shine.
	/// </summary>
	/// <remarks>The first 300 M60s had their .50 like this, on a post instead of in a small turret of its own (AFV Database).</remarks>
	static VehicleDefinition M60Searchlight => M60Tank with
	{
		Name = "tank_m60_mg",
		Title = "M60 Tank with Searchlight",

		Shape = M60Tank.Shape with
		{
			Path = $"{VehicleModels}/drivable/military_tank_m60_mg.mdl",
			Tracks = M60Tank.Shape.Tracks with { Path = $"{VehicleModels}/drivable/military_tank_m60_mg_tracks.mdl" },

			Turret = M60Tank.Shape.Turret with
			{
				Path = $"{VehicleModels}/drivable/military_tank_m60_mg_turret.mdl",
				Pieces =
				[
					new( $"{VehicleModels}/military_tank_m60_tower_mg.mdl" ) { Without = OldBrowningMaterial },
					new( $"{VehicleModels}/military_tank_m60_tower_mg_glass.mdl", Solid: false )
				],

				Top = new()
				{
					Hatch = new( -27.9f, -21.7f, 104.6f ),
					Radius = 36,
					LidTop = 126.6f,
					LidBottom = 119,
					LidRadius = 9,
					Hinge = new( -40.4f, -21.9f, 122 ),
					Gun = new( new Vector3( -22, -26, 127.4f ), new Vector3( 60, -17, 134 ) ),
					Added = [M60Gun.Tilting()],
					Trunnion = M60Gun.Place,
					Muzzle = M60Gun.Muzzle,
					LeftHand = M60Gun.LeftHand,
					RightHand = M60Gun.RightHand,
					Ejector = M60Gun.Ejector
				}
			}
		},

		Turret = M60Tank.Turret with { TopGunner = Seat.InHatch( -31, -21.7f, 80 ), Top = Browning( 900 ), TopPitch = new( -8, 50 ) }
	};

	/// <summary>The game's M60 with a flamethrower for a gun. Its flame reaches as far as the M132's.</summary>
	/// <remarks>The real ones were M48s, the M67A2 of the Marines, with 365 gallons that lasted about a minute (AFV Database).</remarks>
	static VehicleDefinition M60Flame => M60Tank with
	{
		Name = "tank_m60_flame",
		Title = "M60 Flamethrower Tank",

		Shape = M60Tank.Shape with
		{
			Path = $"{VehicleModels}/drivable/military_tank_m60_flame.mdl",
			Tracks = M60Tank.Shape.Tracks with { Path = $"{VehicleModels}/drivable/military_tank_m60_flame_tracks.mdl" },
			Turret = M60Tank.Shape.Turret with
			{
				Path = $"{VehicleModels}/drivable/military_tank_m60_flame_turret.mdl",
				Pieces = [new( $"{VehicleModels}/military_tank_m60_tower_zippo.mdl" )],
				Muzzle = new( 186.3f, -1.75f, 81.8f ),
				Barrels = [new( new Vector3( 60.5f, -11.7f, 75.7f ), new Vector3( 186.6f, 8.4f, 88.7f ) )]
			}
		},

		Turret = M60Tank.Turret with { Recoil = 0, Main = FlameGun( 365, 6, 2000 ) }
	};
}
