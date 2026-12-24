using Source1.Mcv;
using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

/// <summary>What the game's vehicles can tow.</summary>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>A shape of something that nobody drives, which needs a steering wheel as little as an engine.</summary>
	static VehicleDefinition Towed( string name, string title, VehicleShape shape, Vector3 massCenter, string load = null ) => new()
	{
		Name = name, Title = title, Shape = shape, MassCenter = massCenter, Load = load,
		Horsepower = 0, MaxRpm = 1, ShiftRpm = 1, Gears = [1], AxleRatio = 1, TyreRadius = shape.WheelRadius, TopSpeed = 1, ReverseSpeed = 1, TurningCircle = 1, Braking = 0, DragArea = 0,
		Driver = default, Headlight = default
	};

	/// <summary>
	/// The M149, the water buffalo: 400 gallons on two wheels. No source for its figures could be read, so what it weighs, 1,300 kg empty and half full here, is an
	/// estimate, but for the water: the 400 gallons are what it was made for.
	/// </summary>
	static VehicleDefinition WaterTrailer => Towed( "trailer_m149", "M149 Water Trailer", new()
	{
		Path = $"{VehicleModels}/drivable/military_water_tank_m149.mdl",
		Pieces = [new( $"{VehicleModels}/military_water_tank_m149_buffalo.mdl" )],
		Yaw = 180,
		Offset = new( 0, 0, 0.35f ),
		Mass = 2000,
		Health = 1200,
		Wreck = Charred( "military_water_tank_m149_buffalo" ),
		Clearance = 0,
		FrontWheel = new( 0.28f, 44.1f, 21.85f ),
		RearWheel = new( 0.28f, 44.1f, 21.85f ),
		WheelRadius = 21.82f,
		WheelWidth = 10.8f,
		SteeringWheel = new( 0, 0, -500 ), SteeringColumn = Vector3.Forward, SteeringWheelRadius = 0.1f,
		Trailer = new() { Eye = new( 155.3f, 0, 33.5f ) }
	}, new( 17, 0, 36 ), "400 gallons" );

	/// <summary>The airfield's cart for bombs, with a drawbar that steers its front wheels. What it weighs is an estimate.</summary>
	static VehicleDefinition BombCart => Towed( "trailer_bomb_cart", "Bomb Cart", new()
	{
		Path = "models/props_military/drivable/airbase_ammo_cart.mdl",
		Pieces = [new( "models/props_military/airbase_ammo_cart.mdl" )],
		Offset = new( 0, 0, 0.3f ),
		Mass = 1100,
		Health = 1200,
		Wreck = [new( "models/props_military/airbase_ammo_cart.mdl", Charred: true )],
		Clearance = 0,
		FrontWheel = new( 63.9f, 55.7f, 19.44f ),
		RearWheel = new( -63.9f, 55.7f, 19.44f ),
		WheelRadius = 19.3f,
		WheelWidth = 17,
		SteeringWheel = new( 0, 0, -500 ), SteeringColumn = Vector3.Forward, SteeringWheelRadius = 0.1f,
		Trailer = new()
		{
			Eye = new( 158.8f, 1.3f, 2.8f ),
			Path = "models/props_military/drivable/airbase_ammo_cart_drawbar.mdl",
			Drawbar = new( new Vector3( 81, -36.6f, -0.2f ), new Vector3( 163.8f, 36.8f, 40.2f ) ),
			Pivot = new( 83, 0, 37 )
		}
	}, new( 0, 0, 30 ) );

	/// <summary>The same with eight bombs on it, which are only there to be seen.</summary>
	static VehicleDefinition BombCartLoaded => BombCart with
	{
		Name = "trailer_bomb_cart_loaded",
		Title = "Bomb Cart with Bombs",
		Shape = BombCart.Shape with
		{
			Path = "models/props_military/drivable/airbase_ammo_cart_loaded.mdl",
			Pieces = [new( "models/props_military/airbase_ammo_cart_loaded.mdl" )],
			Mass = 2900,
			Health = 800,
			Trailer = BombCart.Shape.Trailer with { Path = "models/props_military/drivable/airbase_ammo_cart_loaded_drawbar.mdl" }
		},
		MassCenter = new( -6, 0, 48 )
	};

	/// <summary>The tanker's and the box truck's cab with nothing on its frame but the plate for a semi-trailer.</summary>
	static VehicleDefinition Tractor => Tanker with
	{
		Name = "truck_tractor",
		Title = "Tractor Truck",
		Shape = Tanker.Shape with
		{
			Path = $"{VehicleModels}/drivable/civil_truck_tractor.mdl",
			Pieces = Parts( "civil_truck_base", [""], 6 ),
			Mass = 5000,
			Wreck = Burnt( "civil_truck_base_gib_", 3 )
		},
		MassCenter = new( -25, 0, 34 ),
		FifthWheel = new( -98, 0, 48 )
	};

	/// <summary>The container trailer that goes with it. What it weighs is an estimate.</summary>
	static VehicleDefinition SemiTrailer => Towed( "trailer_semi", "Semi-Trailer", new()
	{
		Path = $"{VehicleModels}/drivable/civil_truck_back_c.mdl",
		Pieces = [new( $"{VehicleModels}/civil_truck_back_c.mdl" )],
		// It lies on its tractor in the model. Its own middle is further back.
		Yaw = 90,
		Offset = new( 200, 0, 1.3f ),
		Mass = 3200,
		Health = 1800,
		Wreck = Charred( "civil_truck_back_c" ),
		Clearance = 0,
		FrontWheel = new( -116, 38.5f, 20.2f ),
		RearWheel = new( -116, 38.5f, 20.2f ),
		WheelRadius = 20.18f,
		WheelWidth = 17.4f,
		SteeringWheel = new( 0, 0, -500 ), SteeringColumn = Vector3.Forward, SteeringWheelRadius = 0.1f,
		Trailer = new() { Eye = new( 102, 0, 48 ), IsSemi = true }
	}, new( -10, 0, 38 ) );

	/// <summary>
	/// The ZiS-3, the Soviet 76 mm field gun. Its weight in action (1,116 kg), -5 to 37 degrees up, 27 each way, 25 rounds a minute at the most and its shell at
	/// 680 m/s are from Wikipedia. How many shells are with it, how fast it is cranked, how far its barrel slides and what a shell does are estimates. Its legs dig
	/// in as it fires, so that hardly moves it.
	/// </summary>
	static VehicleDefinition Zis3 => Towed( "gun_zis3", "ZiS-3 76 mm Gun", new()
	{
		Path = $"{VehicleModels}/drivable/soviet_zis3.mdl",
		Pieces = [new( $"{VehicleModels}/soviet_zis3_base.mdl" )],
		// Its wheels are on the ground, and the spades on its legs in it.
		Offset = new( 0, 0, 0.54f ),
		Mass = 1116,
		Health = 1000,
		BulletDamage = 0.1f,
		Wreck = Burnt( "soviet_zis3_gib", 7 ),
		Clearance = 0.5f,
		FrontWheel = new( 0, 45.97f, 26.45f ),
		RearWheel = new( 0, 45.97f, 26.45f ),
		WheelRadius = 26.4f,
		WheelWidth = 10.5f,
		SteeringWheel = new( 0, 0, -500 ), SteeringColumn = Vector3.Forward, SteeringWheelRadius = 0.1f,
		Trailer = new()
		{
			Eye = new( -228, 0, 18 ),
			TowHeight = 28,
			FoldsPath = $"{VehicleModels}/drivable/soviet_zis3_legs.mdl",
			Folds = [ZisLeg, ZisLeg.Mirrored],
			Feet = [new( -198, 70, 0 ), new( -198, -70, 0 )]
		},
		Mounts =
		[
			new()
			{
				Path = $"{VehicleModels}/drivable/soviet_zis3_gun.mdl",
				Axis = new( 0, 0, 36 ),
				Trunnion = new( 18.05f, 0, 42.8f ),
				Muzzle = new( 184.8f, 0, 57.3f ),
				// The barrel with its brake, and the breech.
				Sliding = [new( new Vector3( -22, -6.4f, 50.9f ), new Vector3( 185.5f, 6.4f, 68.4f ) ), new( new Vector3( -48.5f, -7.7f, 48.2f ), new Vector3( -22, 7.7f, 65.8f ) )],
				Tilting = [new( new Vector3( -79, -7.8f, 40.9f ), new Vector3( 185.6f, 7.8f, 74.2f ) )],
				// The shield, the sights and what they are on.
				Turning = [new( new Vector3( -61, -53, 33 ), new Vector3( 29, 53, 97.5f ) )],
				LeftHand = new( -36, 20, 63 ),
				RightHand = new( -35, 13, 71 ),
				Shields = [new( new Vector3( -21, -52, 40 ), new Vector3( 1, 52, 97 ) )]
			}
		]
	}, new( -10, 0, 26 ), "76 mm" ) with
	{
		Mounts =
		[
			new()
			{
				TurnSpeed = 14, TiltSpeed = 9, Pitch = new( -5, 37 ), Yaw = new( -27, 27 ), Recoil = 27, ReturnTime = 0.9f,
				Gunner = Seat.InHatch( -54, 21, 0 ),
				// In the window of the shield.
				Sight = new( 3, 16.7f, 87 ),
				Zoom = 3,
				Main = new( "76 mm gun", "Weapon_Turrets_M40RR.Single", "vietnam_turrets_muzzleflash_recoilless" )
				{
					LoadSound = "Weapon_Foley_Turrets_M40RR.Cycle", Capacity = 40, LoadTime = 2.4f, Damage = 180, BlastRadius = 350, ShellSpeed = 680, Piercing = 500, Spread = 0.0006f, Kick = 250,
					ShellModel = "models/weapons/shells/m40rr_shell.mdl", BlastFamily = "artillery"
				}
			}
		]
	};

	static TrailerShape.Fold ZisLeg => new( new( new Vector3( -232, 19.9f, -8 ), new Vector3( -24.6f, 83.2f, 41 ) ), new( -26, 23, 20 ), Vector3.Up, 20 );

	/// <summary>
	/// The M114, the 155 mm howitzer. Its weight in action (5,600 kg), -2 to 63 degrees up, 25 each way, four rounds a minute at the most and its shell of 43 kg at
	/// 564 m/s are from Wikipedia. How many shells are with it, how fast it is cranked, how far its barrel slides and what a shell does are estimates.
	/// The game's has it pointing 40 degrees up. It comes down level here, about the shaft under it.
	/// </summary>
	static VehicleDefinition M114 => Towed( "gun_m114", "M114 155 mm Howitzer", new()
	{
		Path = $"{VehicleModels}/drivable/military_m114.mdl",
		Pieces = [new( $"{VehicleModels}/military_m114_howitzer.mdl" )],
		Yaw = 180,
		Offset = new( 0, 0, -3.72f ),
		Mass = 5600,
		Health = 1600,
		BulletDamage = 0.1f,
		Wreck = Charred( "military_m114_howitzer" ),
		Clearance = 0.5f,
		FrontWheel = new( -2.2f, 45.6f, 25.98f ),
		RearWheel = new( -2.2f, 45.6f, 25.98f ),
		WheelRadius = 25.98f,
		WheelWidth = 13.7f,
		SteeringWheel = new( 0, 0, -500 ), SteeringColumn = Vector3.Forward, SteeringWheelRadius = 0.1f,
		Trailer = new()
		{
			Eye = new( -172, 0, 8 ),
			TowHeight = 26,
			FoldsPath = $"{VehicleModels}/drivable/military_m114_legs.mdl",
			// The jack ahead of its wheels comes up as well.
			Folds = [HowitzerLeg, HowitzerLeg.Mirrored, new( new( new Vector3( 17, -11.5f, -4 ), new Vector3( 64.5f, 11.5f, 33.5f ) ), new( 31, 0, 26 ), Vector3.Up, 0, 10 ),
				new( new( new Vector3( 14, -13, -4 ), new Vector3( 40, 13, 0 ) ), new( 31, 0, 26 ), Vector3.Up, 0, 10 )],
			Feet = [new( -160, 83, 0 ), new( -160, -83, 0 )]
		},
		Mounts =
		[
			new()
			{
				Path = $"{VehicleModels}/drivable/military_m114_gun.mdl",
				Raised = 40,
				Axis = new( -2.2f, 0, 38 ),
				Trunnion = new( -7.9f, 0, 42.2f ),
				Muzzle = new( 122.5f, 0, 69.3f ),
				Sliding = [new( new Vector3( -20.6f, -6.2f, 63 ), new Vector3( 123, 6.2f, 75.7f ) ), new( new Vector3( -41, -11.2f, 61 ), new Vector3( -20, 8.4f, 84 ) )],
				Tilting = [new( new Vector3( -41.2f, -16, 54.2f ), new Vector3( 123.2f, 16, 84.2f ) )],
				// The shields, the sight and the wheels that point it.
				Turning = [new( new Vector3( -50, -48, 36.6f ), new Vector3( 40, 48, 80 ) )],
				LeftHand = new( -36, 23, 60 ),
				RightHand = new( -28, 23, 60 ),
				Shields = [new( new Vector3( -4.5f, 11.6f, 38.3f ), new Vector3( 6.3f, 47.4f, 77.7f ) ), new( new Vector3( -4.5f, -47.4f, 38.3f ), new Vector3( 6.3f, -11.6f, 77.7f ) )]
			}
		]
	}, new( -14, 0, 32 ), "155 mm" ) with
	{
		Mounts =
		[
			new()
			{
				TurnSpeed = 8, TiltSpeed = 6, Pitch = new( -2, 63 ), Yaw = new( -25, 25 ), Recoil = 38, ReturnTime = 1.6f,
				Gunner = Seat.InHatch( -48, 27, 0 ),
				Sight = new( 8, 24, 80 ),
				Zoom = 3,
				Main = new( "155 mm howitzer", "Weapon_Turrets_M40RR.Single", "vietnam_turrets_muzzleflash_recoilless" )
				{
					Boom = "Airstrike.IncomingCannon", LoadSound = "Weapon_Foley_Turrets_M40RR.Cycle", Capacity = 20, LoadTime = 15, Damage = 500, BlastRadius = 850, ShellSpeed = 564, Piercing = 2000,
					Spread = 0.0008f, Kick = 1500, ShellModel = "models/weapons/shells/m40rr_shell.mdl", BlastFamily = "artillery"
				}
			}
		]
	};

	static TrailerShape.Fold HowitzerLeg => new( new( new Vector3( -175, 14.4f, -19 ), new Vector3( -11, 102.5f, 40.5f ) ), new( -11, 23.7f, 20 ), Vector3.Up, 27 );

	/// <summary>
	/// The 52-K, the Soviet 85 mm antiaircraft gun, on four wheels with four legs. Its weight (4,500 kg), -3 to 82 degrees up, all the way round, 12 rounds a minute at
	/// the most and its shell of 9.2 kg at 792 m/s are from Wikipedia. How many shells are with it, how fast it is cranked, how far its barrel slides and what a
	/// shell does are estimates.
	/// </summary>
	static VehicleDefinition Flak52K => Towed( "gun_52k", "52-K 85 mm AA Gun", new()
	{
		Path = $"{VehicleModels}/drivable/soviet_52k.mdl",
		Pieces = [new( $"{VehicleModels}/soviet_52k_base_1.mdl" )],
		Yaw = 90,
		Offset = new( 0, 0, 0.32f ),
		Mass = 4500,
		Health = 1600,
		BulletDamage = 0.1f,
		Wreck = Burnt( "soviet_52k_gib", 13 ),
		Clearance = 0.5f,
		FrontWheel = new( 91.4f, 49.94f, 23.68f ),
		RearWheel = new( -91.4f, 49.94f, 23.68f ),
		WheelRadius = 23.68f,
		WheelWidth = 14.8f,
		SteeringWheel = new( 0, 0, -500 ), SteeringColumn = Vector3.Forward, SteeringWheelRadius = 0.1f,
		Trailer = new()
		{
			Eye = new( 153, 0, 41.3f ),
			TowHeight = 36,
			FoldsPath = $"{VehicleModels}/drivable/soviet_52k_legs.mdl",
			// The arms at the sides go up. The jacks at the ends are cranked up.
			Folds = [FlakLeg, FlakLeg.Mirrored, new( new( new Vector3( 100, -16, 0 ), new Vector3( 133, 16, 58 ) ), new( 116.5f, 0, 26 ), Vector3.Up, 0, 13 ),
				new( new( new Vector3( -133, -16, 0 ), new Vector3( -100, 16, 58 ) ), new( -116.5f, 0, 26 ), Vector3.Up, 0, 13 )]
		},
		Turret = new()
		{
			Path = $"{VehicleModels}/drivable/soviet_52k_gun.mdl",
			Pieces = [new( $"{VehicleModels}/soviet_52k_carriage_1.mdl" ), new( $"{VehicleModels}/soviet_52k_cannon_1.mdl" )],
			Ring = new( 0, 0, 40 ),
			Dome = [(13.5f, 39), (11, 61)],
			Trunnion = new( -34.6f, 0, 94.5f ),
			Muzzle = new( 157.6f, 0, 96.3f ),
			Barrels = [new( new Vector3( -60, -5.8f, 89.5f ), new Vector3( 158, 5.8f, 101.6f ) )],
			Tilting = [new( new Vector3( -60, -11, 77 ), new Vector3( 158, 11, 108.6f ) )]
		}
	}, new( 0, 0, 34 ), "85 mm" ) with
	{
		Turret = new()
		{
			TurnSpeed = 20, TiltSpeed = 12, Pitch = new( -3, 82 ), Recoil = 30, ReturnTime = 0.9f,
			// On the round plate that turns with it, on the right.
			Gunner = Seat.InHatch( -8, -21, 39.9f ),
			Sight = new( 12, -13, 104 ),
			Zoom = 3,
			IsOpenSight = true,
			Main = new( "85 mm gun", "Weapon_Turrets_M40RR.Single", "vietnam_turrets_muzzleflash_recoilless" )
			{
				LoadSound = "Weapon_Foley_Turrets_M40RR.Cycle", Capacity = 40, LoadTime = 5, Damage = 200, BlastRadius = 450, ShellSpeed = 792, Piercing = 900, Spread = 0.0005f, Kick = 600,
				ShellModel = "models/weapons/shells/m40rr_shell.mdl", BlastFamily = "artillery", ShellsGlow = true
			}
		}
	};

	static TrailerShape.Fold FlakLeg => new( new( new Vector3( -16.2f, 45.9f, 0 ), new Vector3( 16.4f, 121.2f, 58 ) ), new( 0, 45, 32 ), Vector3.Forward, 80 );

	/// <summary>
	/// The launcher of the S-125, the Soviet antiaircraft missile, with four of them. The missile's weight (953 kg), its warhead of 60 to 70 kg, Mach 3 and more at its
	/// fastest and that it is steered by radio are from Wikipedia. The weight of the launcher, how fast and how far it goes round and up, how fast the missile gets
	/// there, how hard it turns, how long loading takes and what the warhead does are estimates. The real one is worked from a trailer some way off. Here its
	/// gunner stands on it, and the missiles go where they look. None was used against the US in Vietnam.
	/// The game's has them pointing 25 degrees up. They come down level here.
	/// </summary>
	static VehicleDefinition S125 => Towed( "launcher_s125", "S-125 Missile Launcher", new()
	{
		Path = $"{VehicleModels}/drivable/turret_newa.mdl",
		Pieces = [new( $"{VehicleModels}/turret_newa_4.mdl" )],
		Yaw = 180,
		Mass = 9000,
		Health = 1500,
		BulletDamage = 0.1f,
		Wreck = Charred( "turret_newa_4" ),
		Clearance = 0,
		// It has no wheels.
		FrontWheel = new( 60, 60, 4 ),
		RearWheel = new( 60, 60, 4 ),
		WheelRadius = 0.1f,
		WheelWidth = 0.1f,
		SteeringWheel = new( 60, -60, 4 ), SteeringColumn = Vector3.Forward, SteeringWheelRadius = 0.1f,
		Trailer = new() { Eye = Vector3.Zero, IsFixed = true },
		Mounts =
		[
			new()
			{
				Path = $"{VehicleModels}/drivable/turret_newa_rails.mdl",
				Raised = 25,
				Axis = new( 0, 0, 8.3f ),
				Trunnion = new( 53.4f, 0, 32.2f ),
				Muzzle = new( 272.75f, 0, 49 ),
				Missiles = new()
				{
					Path = $"{VehicleModels}/drivable/s125_missile.mdl",
					// The inner ones first.
					Tips = [new( 272.75f, 21.99f, 48.96f ), new( 272.75f, -22.99f, 48.96f ), new( 272.75f, 67.18f, 48.96f ), new( 272.75f, -68.22f, 48.96f )],
					Box = new( new Vector3( -218.2f, -21.2f, -20.95f ), new Vector3( 0.1f, 21.2f, 20.95f ) ),
					Rails = [new( new Vector3( -225, -4.95f, -34 ), new Vector3( -60, 4.95f, -9.5f ) )],
					Others = [new( new Vector3( 55, -7, 54 ), new Vector3( 79.5f, 6, 68 ) )]
				},
				// The frame with the rails, which starts at the shaft.
				Tilting = [new( new Vector3( 48.5f, -90, 10 ), new Vector3( 240, 90, 72 ) )],
				Following = [new( new Vector3( 26.5f, -2.6f, 59.5f ), new Vector3( 55, 2.6f, 63.9f ) )],
				SlidingEnd = new( 73.6f, 0, 57.6f ),
				Turning = [new( new Vector3( -96, -30, 8.2f ), new Vector3( 60, 30, 69 ) )],
				LeftHand = new( 50, 30, 33 ),
				RightHand = new( 50, 18, 33 ),
				Shields = [new( new Vector3( -74.6f, -16, 31 ), new Vector3( 37, 16, 67 ) )]
			}
		]
	}, new( 0, 0, 20 ), "four missiles" ) with
	{
		Mounts =
		[
			new()
			{
				TurnSpeed = 20, TiltSpeed = 10, Pitch = new( 0, 60 ),
				Gunner = Seat.InHatch( -30, 36, 8.3f ),
				Sight = new( 60, 0, 112 ),
				Zoom = 4,
				Main = new( "S-125 missile", "Weapon_RPG7.Single", null )
				{
					LoadSound = "Weapon_Foley_Turrets_M40RR.Cycle", Capacity = 8, Load = 4, LoadTime = 40, FireRate = 0.5f, Damage = 500, BlastRadius = 900, ShellSpeed = 1020, ShellsFall = false,
					Piercing = 1500, Thrust = 250, BurnTime = 4, ShellTrail = "rpg_missile_trail", ShellModel = $"{VehicleModels}/drivable/s125_missile.mdl", BlastFamily = "artillery"
				}
			}
		]
	};
}
