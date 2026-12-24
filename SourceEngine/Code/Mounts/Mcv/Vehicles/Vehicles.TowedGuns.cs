using Source1.Mcv;
using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

/// <summary>The guns that the game's vehicles can tow, and a missile launcher, which only stands where it is put.</summary>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The ZiS-3, the Soviet 76 mm field gun. Its legs dig in as it fires, so that hardly moves it.</summary>
	/// <remarks>
	/// <para>From Wikipedia: its weight in action (1,116 kg), -5 to 37 degrees up, 27 each way, 25 rounds a minute at the most and its
	/// shell at 680 m/s.</para>
	/// <para>Estimates: how many shells are with it, how fast it is cranked, how far its barrel slides and what a shell does.</para>
	/// </remarks>
	static VehicleDefinition Zis3 => Towed( "gun_zis3", "ZiS-3 76 mm Gun", new()
	{
		Path = $"{VehicleModels}/drivable/soviet_zis3.mdl",
		Pieces = [new( $"{VehicleModels}/soviet_zis3_base.mdl" )],
		// The gun's wheels are on the ground, and the spades on its legs are in the ground.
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

		SteeringWheel = new( 0, 0, -500 ),
		SteeringColumn = Vector3.Forward,
		SteeringWheelRadius = 0.1f,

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
				Sliding =
				[
					new( new Vector3( -22, -6.4f, 50.9f ), new Vector3( 185.5f, 6.4f, 68.4f ) ),
					new( new Vector3( -48.5f, -7.7f, 48.2f ), new Vector3( -22, 7.7f, 65.8f ) )
				],
				Tilting = [new( new Vector3( -79, -7.8f, 40.9f ), new Vector3( 185.6f, 7.8f, 74.2f ) )],
				// The shield, the sights and what the sights are on.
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
				TurnSpeed = 14,
				TiltSpeed = 9,
				Pitch = new( -5, 37 ),
				Yaw = new( -27, 27 ),
				Recoil = 27,
				ReturnTime = 0.9f,
				Gunner = Seat.InHatch( -54, 21, 0 ),
				// The sight is in the window of the shield.
				Sight = new( 3, 16.7f, 87 ),
				Zoom = 3,
				Main = new( "76 mm gun", "Weapon_Turrets_M40RR.Single", "vietnam_turrets_muzzleflash_recoilless" )
				{
					LoadSound = "Weapon_Foley_Turrets_M40RR.Cycle",
					Capacity = 40, LoadTime = 2.4f,
					Damage = 180, BlastRadius = 350, ShellSpeed = 680, Piercing = 500, Spread = 0.0006f, Kick = 250,
					ShellModel = "models/weapons/shells/m40rr_shell.mdl", BlastFamily = "artillery"
				}
			}
		]
	};

	/// <summary>The left leg of the ZiS-3, which folds in while the gun is towed.</summary>
	static TrailerShape.Fold ZisLeg => new( new( new Vector3( -232, 19.9f, -8 ), new Vector3( -24.6f, 83.2f, 41 ) ),
		new( -26, 23, 20 ), Vector3.Up, 20 );

	/// <summary>The M114, the 155 mm howitzer.</summary>
	/// <remarks>
	/// <para>From Wikipedia: its weight in action (5,600 kg), -2 to 63 degrees up, 25 each way, four rounds a minute at the most and its
	/// shell of 43 kg at 564 m/s.</para>
	/// <para>Estimates: how many shells are with it, how fast it is cranked, how far its barrel slides and what a shell does.</para>
	/// <para>Model: the howitzer points 40 degrees up. It comes down level here, about the shaft under it.</para>
	/// </remarks>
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

		SteeringWheel = new( 0, 0, -500 ),
		SteeringColumn = Vector3.Forward,
		SteeringWheelRadius = 0.1f,

		Trailer = new()
		{
			Eye = new( -172, 0, 8 ),
			TowHeight = 26,
			FoldsPath = $"{VehicleModels}/drivable/military_m114_legs.mdl",
			// The last two are the jack ahead of the wheels, which comes up as well.
			Folds =
			[
				HowitzerLeg,
				HowitzerLeg.Mirrored,
				new( new( new Vector3( 17, -11.5f, -4 ), new Vector3( 64.5f, 11.5f, 33.5f ) ), new( 31, 0, 26 ), Vector3.Up, 0, 10 ),
				new( new( new Vector3( 14, -13, -4 ), new Vector3( 40, 13, 0 ) ), new( 31, 0, 26 ), Vector3.Up, 0, 10 )
			],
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
				Sliding =
				[
					new( new Vector3( -20.6f, -6.2f, 63 ), new Vector3( 123, 6.2f, 75.7f ) ),
					new( new Vector3( -41, -11.2f, 61 ), new Vector3( -20, 8.4f, 84 ) )
				],
				Tilting = [new( new Vector3( -41.2f, -16, 54.2f ), new Vector3( 123.2f, 16, 84.2f ) )],
				// The shields, the sight and the wheels that point the howitzer.
				Turning = [new( new Vector3( -50, -48, 36.6f ), new Vector3( 40, 48, 80 ) )],
				LeftHand = new( -36, 23, 60 ),
				RightHand = new( -28, 23, 60 ),
				Shields =
				[
					new( new Vector3( -4.5f, 11.6f, 38.3f ), new Vector3( 6.3f, 47.4f, 77.7f ) ),
					new( new Vector3( -4.5f, -47.4f, 38.3f ), new Vector3( 6.3f, -11.6f, 77.7f ) )
				]
			}
		]
	}, new( -14, 0, 32 ), "155 mm" ) with
	{
		Mounts =
		[
			new()
			{
				TurnSpeed = 8,
				TiltSpeed = 6,
				Pitch = new( -2, 63 ),
				Yaw = new( -25, 25 ),
				Recoil = 38,
				ReturnTime = 1.6f,
				Gunner = Seat.InHatch( -48, 27, 0 ),
				Sight = new( 8, 24, 80 ),
				Zoom = 3,
				Main = new( "155 mm howitzer", "Weapon_Turrets_M40RR.Single", "vietnam_turrets_muzzleflash_recoilless" )
				{
					Boom = "Airstrike.IncomingCannon", LoadSound = "Weapon_Foley_Turrets_M40RR.Cycle",
					Capacity = 20, LoadTime = 15,
					Damage = 500, BlastRadius = 850, ShellSpeed = 564, Piercing = 2000, Spread = 0.0008f, Kick = 1500,
					ShellModel = "models/weapons/shells/m40rr_shell.mdl", BlastFamily = "artillery"
				}
			}
		]
	};

	/// <summary>The left leg of the M114, which folds in while the howitzer is towed.</summary>
	static TrailerShape.Fold HowitzerLeg => new( new( new Vector3( -175, 14.4f, -19 ), new Vector3( -11, 102.5f, 40.5f ) ),
		new( -11, 23.7f, 20 ), Vector3.Up, 27 );

	/// <summary>The 52-K, the Soviet 85 mm antiaircraft gun, on four wheels with four legs.</summary>
	/// <remarks>
	/// <para>From Wikipedia: its weight (4,500 kg), -3 to 82 degrees up, all the way round, 12 rounds a minute at the most and its shell of
	/// 9.2 kg at 792 m/s.</para>
	/// <para>Estimates: how many shells are with it, how fast it is cranked, how far its barrel slides and what a shell does.</para>
	/// </remarks>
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

		SteeringWheel = new( 0, 0, -500 ),
		SteeringColumn = Vector3.Forward,
		SteeringWheelRadius = 0.1f,

		Trailer = new()
		{
			Eye = new( 153, 0, 41.3f ),
			TowHeight = 36,
			FoldsPath = $"{VehicleModels}/drivable/soviet_52k_legs.mdl",
			// While the gun is towed, the arms at its sides are up, and the jacks at its ends are cranked up.
			Folds =
			[
				FlakLeg,
				FlakLeg.Mirrored,
				new( new( new Vector3( 100, -16, 0 ), new Vector3( 133, 16, 58 ) ), new( 116.5f, 0, 26 ), Vector3.Up, 0, 13 ),
				new( new( new Vector3( -133, -16, 0 ), new Vector3( -100, 16, 58 ) ), new( -116.5f, 0, 26 ), Vector3.Up, 0, 13 )
			]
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
		PictureZoom = 1.65f,
		Turret = new()
		{
			TurnSpeed = 20,
			TiltSpeed = 12,
			Pitch = new( -3, 82 ),
			Recoil = 30,
			ReturnTime = 0.9f,
			// The gunner stands on the right, on the round plate that turns with the gun.
			Gunner = Seat.InHatch( -8, -21, 39.9f ),
			Sight = new( 12, -13, 104 ),
			Zoom = 3,
			IsOpenSight = true,
			Main = new( "85 mm gun", "Weapon_Turrets_M40RR.Single", "vietnam_turrets_muzzleflash_recoilless" )
			{
				LoadSound = "Weapon_Foley_Turrets_M40RR.Cycle",
				Capacity = 40, LoadTime = 5,
				Damage = 200, BlastRadius = 450, ShellSpeed = 792, Piercing = 900, Spread = 0.0005f, Kick = 600,
				ShellModel = "models/weapons/shells/m40rr_shell.mdl", BlastFamily = "artillery", ShellsGlow = true
			}
		}
	};

	/// <summary>The left arm of the 52-K, which goes up while the gun is towed.</summary>
	static TrailerShape.Fold FlakLeg => new( new( new Vector3( -16.2f, 45.9f, 0 ), new Vector3( 16.4f, 121.2f, 58 ) ),
		new( 0, 45, 32 ), Vector3.Forward, 80 );

	/// <summary>
	/// The launcher of the S-125, the Soviet antiaircraft missile, with four of them. The real one is worked from a trailer some way off.
	/// Here its gunner stands on it, and the missiles go where the gunner looks. None was used against the US in Vietnam.
	/// </summary>
	/// <remarks>
	/// <para>From Wikipedia: the missile's weight (953 kg), its warhead of 60 to 70 kg, Mach 3 and more at its fastest, and that it is
	/// steered by radio.</para>
	/// <para>Estimates: the weight of the launcher, how fast and how far it goes round and up, how fast the missile gets to its speed, how
	/// hard it turns, how long loading takes and what the warhead does.</para>
	/// <para>Model: the missiles point 25 degrees up. They come down level here.</para>
	/// </remarks>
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
		// The launcher has no wheels, so these are too small to matter.
		FrontWheel = new( 60, 60, 4 ),
		RearWheel = new( 60, 60, 4 ),
		WheelRadius = 0.1f,
		WheelWidth = 0.1f,

		SteeringWheel = new( 60, -60, 4 ),
		SteeringColumn = Vector3.Forward,
		SteeringWheelRadius = 0.1f,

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
					// The two inner missiles leave first.
					Tips =
					[
						new( 272.75f, 21.99f, 48.96f ),
						new( 272.75f, -22.99f, 48.96f ),
						new( 272.75f, 67.18f, 48.96f ),
						new( 272.75f, -68.22f, 48.96f )
					],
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
				TurnSpeed = 20,
				TiltSpeed = 10,
				Pitch = new( 0, 60 ),
				Gunner = Seat.InHatch( -30, 36, 8.3f ),
				Sight = new( 60, 0, 112 ),
				Zoom = 4,
				Main = new( "S-125 missile", "Weapon_RPG7.Single", null )
				{
					LoadSound = "Weapon_Foley_Turrets_M40RR.Cycle",
					Capacity = 8, Load = 4, LoadTime = 40, FireRate = 0.5f,
					Damage = 500, BlastRadius = 900, ShellSpeed = 1020, ShellsFall = false, Piercing = 1500, Thrust = 250, BurnTime = 4,
					ShellTrail = "rpg_missile_trail", ShellModel = $"{VehicleModels}/drivable/s125_missile.mdl", BlastFamily = "artillery"
				}
			}
		]
	};
}
