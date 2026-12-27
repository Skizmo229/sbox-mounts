using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The ZiS-3, the Soviet 76 mm field gun. Its legs dig in as it fires, so that hardly moves it.</summary>
	/// <remarks>
	/// <para>Sources: Wikipedia (1,116 kg in action, elevation from -5 to 37 degrees, 27 of traverse each way, 25 rounds a minute at the
	/// most, a shell at 680 m/s).</para>
	/// <para>Estimates: the number of shells, how fast it is cranked, how far its barrel slides, shell damage.</para>
	/// </remarks>
	static VehicleDefinition Zis3 => Unpowered with
	{
		Name = "gun_zis3",
		Title = "ZiS-3 76 mm Gun",
		Cargo = "76 mm",

		Shape = new()
		{
			Path = $"{DrivableModels}/soviet_zis3.mdl",
			Pieces = [new( $"{VehicleModels}/soviet_zis3_base.mdl" )],
			// The wheels are on the ground, and the spades on its legs are in the ground.
			Offset = new( 0, 0, 0.54f ),

			Mass = 1116,
			Health = 1000,
			BulletDamageScale = 0.1f,
			Wreck = GibWreck( "soviet_zis3_gib", 7 ),

			GroundClearance = 0.5f,
			FrontWheel = new( 0, 45.97f, 26.45f ),
			RearWheel = new( 0, 45.97f, 26.45f ),
			WheelRadius = 26.4f,
			WheelWidth = 10.5f,

			Trailer = new()
			{
				TowEye = new( -228, 0, 18 ),
				TowHeight = 28,
				LegsPath = $"{DrivableModels}/soviet_zis3_legs.mdl",
				Legs = [Zis3Leg, Zis3Leg.Mirrored],
				Feet = [new( -198, 70, 0 ), new( -198, -70, 0 )]
			},

			Mounts =
			[
				new()
				{
					Path = $"{DrivableModels}/soviet_zis3_gun.mdl",
					Pivot = new( 0, 0, 36 ),
					Trunnion = new( 18.05f, 0, 42.8f ),
					Muzzle = new( 184.8f, 0, 57.3f ),
					ElevatingParts = [Box( new( -79, -7.8f, 40.9f ), new( 185.6f, 7.8f, 74.2f ) )],
					// The barrel with its brake, and the breech.
					RecoilingParts =
					[
						Box( new( -22, -6.4f, 50.9f ), new( 185.5f, 6.4f, 68.4f ) ),
						Box( new( -48.5f, -7.7f, 48.2f ), new( -22, 7.7f, 65.8f ) )
					],
					// The shield, the sights and what they are on.
					TraversingParts = [Box( new( -61, -53, 33 ), new( 29, 53, 97.5f ) )],
					LeftHand = new( -36, 20, 63 ),
					RightHand = new( -35, 13, 71 ),
					Shields = [Box( new( -21, -52, 40 ), new( 1, 52, 97 ) )]
				}
			]
		},

		MassCenter = new( -10, 0, 26 ),

		Mounts =
		[
			new()
			{
				TraverseSpeed = 14,
				ElevationSpeed = 9,
				PitchRange = new( -5, 37 ),
				YawRange = new( -27, 27 ),
				RecoilLength = 27,
				RecoilReturnTime = 0.9f,
				Gunner = Seat.InHatch( -54, 21, 0 ),
				// In the window of the shield.
				Sight = new( 3, 16.7f, 87 ),
				Zoom = 3,
				MainGun = Cannon( "76 mm gun", capacity: 40, reloadTime: 2.4f, damage: 180 ) with
				{
					BlastRadius = 350, ShellSpeed = 680, PiercingDamage = 500, Spread = 0.0006f, RecoilImpulse = 250
				}
			}
		]
	};

	/// <summary>The left leg, which folds in while the gun is towed.</summary>
	static TrailerShape.FoldingLeg Zis3Leg => new( Box( new( -232, 19.9f, -8 ), new( -24.6f, 83.2f, 41 ) ),
		new( -26, 23, 20 ), Vector3.Up, 20 );

	/// <summary>The M114, the 155 mm howitzer.</summary>
	/// <remarks>
	/// <para>Sources: Wikipedia (5,600 kg in action, elevation from -2 to 63 degrees, 25 of traverse each way, four rounds a minute at the
	/// most, a shell of 43 kg at 564 m/s).</para>
	/// <para>Estimates: the number of shells, how fast it is cranked, how far its barrel slides, shell damage.</para>
	/// <para>Model: the howitzer points 40 degrees up. It comes down level here, about the shaft under it.</para>
	/// </remarks>
	static VehicleDefinition M114 => Unpowered with
	{
		Name = "gun_m114",
		Title = "M114 155 mm Howitzer",
		Cargo = "155 mm",

		Shape = new()
		{
			Path = $"{DrivableModels}/military_m114.mdl",
			Pieces = [new( $"{VehicleModels}/military_m114_howitzer.mdl" )],
			Yaw = 180,
			Offset = new( 0, 0, -3.72f ),

			Mass = 5600,
			Health = 1600,
			BulletDamageScale = 0.1f,
			Wreck = CharredWreck( "military_m114_howitzer" ),

			GroundClearance = 0.5f,
			FrontWheel = new( -2.2f, 45.6f, 25.98f ),
			RearWheel = new( -2.2f, 45.6f, 25.98f ),
			WheelRadius = 25.98f,
			WheelWidth = 13.7f,

			Trailer = new()
			{
				TowEye = new( -172, 0, 8 ),
				TowHeight = 26,
				LegsPath = $"{DrivableModels}/military_m114_legs.mdl",
				// The last two are the jack ahead of the wheels, which comes up as well.
				Legs =
				[
					M114Leg,
					M114Leg.Mirrored,
					new( Box( new( 17, -11.5f, -4 ), new( 64.5f, 11.5f, 33.5f ) ), new( 31, 0, 26 ), Vector3.Up, 0, 10 ),
					new( Box( new( 14, -13, -4 ), new( 40, 13, 0 ) ), new( 31, 0, 26 ), Vector3.Up, 0, 10 )
				],
				Feet = [new( -160, 83, 0 ), new( -160, -83, 0 )]
			},

			Mounts =
			[
				new()
				{
					Path = $"{DrivableModels}/military_m114_gun.mdl",
					ModelPitch = 40,
					Pivot = new( -2.2f, 0, 38 ),
					Trunnion = new( -7.9f, 0, 42.2f ),
					Muzzle = new( 122.5f, 0, 69.3f ),
					ElevatingParts = [Box( new( -41.2f, -16, 54.2f ), new( 123.2f, 16, 84.2f ) )],
					RecoilingParts =
					[
						Box( new( -20.6f, -6.2f, 63 ), new( 123, 6.2f, 75.7f ) ),
						Box( new( -41, -11.2f, 61 ), new( -20, 8.4f, 84 ) )
					],
					// The shields, the sight and the wheels that point the howitzer.
					TraversingParts = [Box( new( -50, -48, 36.6f ), new( 40, 48, 80 ) )],
					LeftHand = new( -36, 23, 60 ),
					RightHand = new( -28, 23, 60 ),
					Shields =
					[
						Box( new( -4.5f, 11.6f, 38.3f ), new( 6.3f, 47.4f, 77.7f ) ),
						Box( new( -4.5f, -47.4f, 38.3f ), new( 6.3f, -11.6f, 77.7f ) )
					]
				}
			]
		},

		MassCenter = new( -14, 0, 32 ),

		Mounts =
		[
			new()
			{
				TraverseSpeed = 8,
				ElevationSpeed = 6,
				PitchRange = new( -2, 63 ),
				YawRange = new( -25, 25 ),
				RecoilLength = 38,
				RecoilReturnTime = 1.6f,
				Gunner = Seat.InHatch( -48, 27, 0 ),
				Sight = new( 8, 24, 80 ),
				Zoom = 3,
				MainGun = Cannon( "155 mm howitzer", capacity: 20, reloadTime: 15, damage: 500 ) with
				{
					BoomSound = "Airstrike.IncomingCannon", BlastRadius = 850, ShellSpeed = 564, PiercingDamage = 2000, Spread = 0.0008f,
					RecoilImpulse = 1500
				}
			}
		]
	};

	/// <summary>The left leg, which folds in while the howitzer is towed.</summary>
	static TrailerShape.FoldingLeg M114Leg => new( Box( new( -175, 14.4f, -19 ), new( -11, 102.5f, 40.5f ) ),
		new( -11, 23.7f, 20 ), Vector3.Up, 27 );

	/// <summary>The 52-K, the Soviet 85 mm antiaircraft gun, on four wheels with four legs.</summary>
	/// <remarks>
	/// <para>Sources: Wikipedia (4,500 kg, elevation from -3 to 82 degrees, all the way round, 12 rounds a minute at the most, a shell of
	/// 9.2 kg at 792 m/s).</para>
	/// <para>Estimates: the number of shells, how fast it is cranked, how far its barrel slides, shell damage.</para>
	/// </remarks>
	static VehicleDefinition Flak52K => Unpowered with
	{
		Name = "gun_52k",
		Title = "52-K 85 mm AA Gun",
		PictureZoom = 1.65f,
		Cargo = "85 mm",

		Shape = new()
		{
			Path = $"{DrivableModels}/soviet_52k.mdl",
			Pieces = [new( $"{VehicleModels}/soviet_52k_base_1.mdl" )],
			Yaw = 90,
			Offset = new( 0, 0, 0.32f ),

			Mass = 4500,
			Health = 1600,
			BulletDamageScale = 0.1f,
			Wreck = GibWreck( "soviet_52k_gib", 13 ),

			GroundClearance = 0.5f,
			FrontWheel = new( 91.4f, 49.94f, 23.68f ),
			RearWheel = new( -91.4f, 49.94f, 23.68f ),
			WheelRadius = 23.68f,
			WheelWidth = 14.8f,

			Trailer = new()
			{
				TowEye = new( 153, 0, 41.3f ),
				TowHeight = 36,
				LegsPath = $"{DrivableModels}/soviet_52k_legs.mdl",
				// While the gun is towed, the arms at its sides are up, and the jacks at its ends are cranked up.
				Legs =
				[
					Flak52KArm,
					Flak52KArm.Mirrored,
					new( Box( new( 100, -16, 0 ), new( 133, 16, 58 ) ), new( 116.5f, 0, 26 ), Vector3.Up, 0, 13 ),
					new( Box( new( -133, -16, 0 ), new( -100, 16, 58 ) ), new( -116.5f, 0, 26 ), Vector3.Up, 0, 13 )
				]
			},

			Turret = new()
			{
				Path = $"{DrivableModels}/soviet_52k_gun.mdl",
				Pieces = [new( $"{VehicleModels}/soviet_52k_carriage_1.mdl" ), new( $"{VehicleModels}/soviet_52k_cannon_1.mdl" )],
				RingCenter = new( 0, 0, 40 ),
				DomeProfile = [(13.5f, 39), (11, 61)],
				Trunnion = new( -34.6f, 0, 94.5f ),
				Muzzle = new( 157.6f, 0, 96.3f ),
				BarrelParts = [Box( new( -60, -5.8f, 89.5f ), new( 158, 5.8f, 101.6f ) )],
				ElevatingParts = [Box( new( -60, -11, 77 ), new( 158, 11, 108.6f ) )]
			}
		},

		MassCenter = new( 0, 0, 34 ),

		Turret = new()
		{
			TraverseSpeed = 20,
			ElevationSpeed = 12,
			PitchRange = new( -3, 82 ),
			RecoilLength = 30,
			RecoilReturnTime = 0.9f,
			// On the round plate that turns with the gun.
			Gunner = Seat.InHatch( -8, -21, 39.9f ),
			Sight = new( 12, -13, 104 ),
			Zoom = 3,
			IsOpenSight = true,
			MainGun = Cannon( "85 mm gun", capacity: 40, reloadTime: 5, damage: 200 ) with
			{
				BlastRadius = 450, ShellSpeed = 792, PiercingDamage = 900, Spread = 0.0005f, RecoilImpulse = 600, ShellsGlow = true
			}
		}
	};

	/// <summary>The left arm, which goes up while the gun is towed.</summary>
	static TrailerShape.FoldingLeg Flak52KArm => new( Box( new( -16.2f, 45.9f, 0 ), new( 16.4f, 121.2f, 58 ) ),
		new( 0, 45, 32 ), Vector3.Forward, 80 );
}
