using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The M42 Duster: two 40 mm Bofors guns in a turret that is open on top, on the hull of an M41 tank.</summary>
	/// <remarks>
	/// <para>Sources: Wikipedia and Inetres (weight, an air-cooled gasoline engine of 500 hp, two gears, 45 mph, a 60% hill, 17.3 in
	/// clearance, elevation from -3 to 85 degrees at 25 degrees a second, traverse at 40 a second, 120 shots a minute from each gun at 875
	/// m/s, 480 shells). Its loaders keep the hoppers of seven topped up with clips of four. Here that is 14 shots and then two
	/// seconds.</para>
	/// <para>Estimates: engine speed, gear ratios, reverse speed, turning circle, how far the barrels slide back, shell damage, how well
	/// its thin steel holds, how far the machine gun on the turret's rim turns, and its rounds.</para>
	/// <para>Model: one with its wheels and belts, and another for the turret, which has the guns 20 degrees up and ring sights on arms
	/// beside them. Below 7 degrees, the ends of the guns' recoil cylinders go into the front of its wall. The sprocket has twelve teeth,
	/// for the model's links of 6.3 in. It has no wreck of its own.</para>
	/// </remarks>
	static VehicleDefinition M42 => new()
	{
		Name = "tank_m42",
		Title = "M42 Duster",

		Shape = new()
		{
			Path = $"{DrivableModels}/military_spg_m42.mdl",
			Pieces = ModelPieces( "military_spg_m42", ["_base"] ),
			// The model faces backwards.
			Yaw = 180,

			Mass = 22500,
			// Steel of 9 to 25 mm.
			Health = 2500,
			BulletDamageScale = 0.1f,
			Wreck = [.. CharredWreck( "military_spg_m42_base" ), .. CharredWreck( "military_spg_m42_tower" )],

			GroundClearance = 17.3f,

			Tracks = new()
			{
				Path = $"{DrivableModels}/military_spg_m42_tracks.mdl",
				LinkTriangles = (20, 8),
				// The pad in the middle of each link.
				SecondPlateTriangles = 16,
				RoadWheels = WheelRow( y: 57, z: 16.78f, x: [54.2f, 19.28f, -15.6f, -50.47f, -85.4f] ),
				RoadWheelRadius = 14.31f,
				RoadWheelWidth = 16,
				AreWheelsFusedToArms = true,
				Sprocket = new( -122.14f, 56, 35.19f ),
				SprocketRadius = 14.07f,
				SprocketTeeth = 12,
				Idler = new( 82.09f, 56.44f, 33.67f ),
				IdlerRadius = 12.9f,
				BeltWidth = 22.8f
			},

			Turret = new()
			{
				Path = $"{DrivableModels}/military_spg_m42_turret.mdl",
				Pieces = [new( $"{VehicleModels}/military_spg_m42_tower.mdl" ) { ExcludedMaterial = BuiltInBrowningMaterial }],
				ModelPitch = 20.15f,
				DomeProfile = [(50.3f, 66), (50.3f, 100)],
				FloorHeight = 69.6f,
				// The two tall shields at the turret's front.
				ArmorPlates = MirrorBoxes( Box( new( 4, 10.5f, 104 ), new( 40, 26, 132.2f ) ) ),
				Trunnion = new( -7.6f, 0, 93.6f ),
				Muzzle = new( 115.35f, 5.17f, 93.98f ),
				SecondMuzzle = new( 115.35f, -5.17f, 93.98f ),
				BarrelParts = MirrorBoxes( Box( new( 14.5f, 0.6f, 98.5f ), new( 109, 9.9f, 139.5f ) ) ),
				// The cradle with the hoppers on top, the chutes for empty cases under the back of it, and the sights on arms at both
				// sides.
				ElevatingParts =
				[
					Box( new( -27, -11.8f, 85.5f ), new( 46, 11.8f, 123.5f ) ),
					Box( new( -22, -9.9f, 83.5f ), new( 20, 9.9f, 111 ) ),
					Box( new( -31.5f, -8, 80 ), new( -17.5f, 8, 93.5f ) ),
					Box( new( -3, -48.5f, 100 ), new( 17.5f, -9, 125 ) ),
					Box( new( -5, 9, 100 ), new( 10, 43, 135 ) )
				],

				// A post outside the turret's wall. The post turns, and the cradle on it goes up and down.
				RoofGun = new()
				{
					HatchCenter = new( 9.8f, -57, 105.5f ),
					RingRadius = 7,
					LidHinge = new( 9.8f, -57, 105.5f ),
					MaxLidHeight = 105.5f,
					OriginalGun = Box( new( 5.5f, -60.5f, 119.9f ), new( 15.5f, -53.5f, 124.2f ) ),
					ElevatingPieces = [M42RimBrowning.GetTiltingPiece()],
					Trunnion = new( 10.3f, -56.85f, 122.5f ),
					Muzzle = M42RimBrowning.Muzzle,
					LeftHand = M42RimBrowning.LeftHand,
					RightHand = M42RimBrowning.RightHand,
					Ejector = M42RimBrowning.Ejector
				}
			},

			SteeringWheel = new( 50, 22.3f, 50 ),
			SteeringColumn = HiddenLeverColumn,
			SteeringWheelRadius = HiddenLeverRadius
		},

		MassCenter = new( -8, 0, 38 ),
		Horsepower = 500,
		// The fan and the torque converter take the rest of the power.
		DrivetrainEfficiency = 0.7f,
		MaxRpm = 2800,
		ShiftRpm = 2700,
		Cylinders = 6,
		Gears = [4, 1],
		StallTorqueRatio = 2.5f,
		AxleRatio = 4.48f,
		DriveWheelRadius = 12.09f,

		TopSpeedMph = 45,
		ReverseSpeedMph = 10,
		TurningCircleFeet = 19,
		Braking = 0.4f,
		RollingResistance = 0.04f,
		DragArea = 7,

		RoofHeight = 105,
		Driver = Seat.On( 36, 22.3f, 38, 21 ) with { Periscope = new( 57, 22.3f, 75 ) },
		// The commander, next to the driver.
		Passengers = [Seat.On( 36, -17.4f, 38, 21 )],

		Turret = new()
		{
			TraverseSpeed = 40,
			ElevationSpeed = 25,
			PitchRange = new( -3, 85 ),
			RecoilLength = 8,
			RecoilReturnTime = 0.3f,
			// Behind the ring sight that stands upright.
			Gunner = Seat.On( -14, 34, 88, 69.6f ) with { IsOutside = true },
			Sight = new( -8, 34.9f, 122.3f ),
			Zoom = 1,
			IsOpenSight = true,
			MainGun = new( "40 mm guns", "Weapon_Turrets_SPG9.Single", "vietnam_turrets_muzzleflash_dshk" )
			{
				LoadSound = "Weapon_Foley_Turrets_SPG9.Cycle",
				Capacity = 480, RoundsPerLoad = 14, ReloadTime = 2, FireRate = 4,
				Damage = 80, BlastRadius = 160, ShellSpeed = 875, Spread = 0.0015f, RecoilImpulse = 1200,
				ShellModel = "models/weapons/shells/gren.mdl", ExplosionType = "underbarrelgrenade", ShellsGlow = true
			},
			// The squad leader leans over the wall to the .50 cal, and turns it as far as they reach.
			RoofGunner = Seat.InHatch( -15, -36, 69.6f ),
			RoofGun = BrowningMachineGun( 1000 ),
			RoofGunPitchRange = new( -10, 60 ),
			RoofGunYawRange = new( -80, 25 ),
			RoofGunnerArmLength = 15,
			RoofGunnerFloor = Box( new( -34, -36, 69 ), new( -10, -14, 70 ) ),
			// A loader behind each gun.
			Crew = [Seat.InHatch( -29, 13, 69.6f ), Seat.InHatch( -29, -13, 69.6f )]
		},

		Headlight = new( 94, 31.85f, 59 ),
		RightHeadlight = new( 94, -31.85f, 59 ),
		Exhaust = new( new( -132, 40, 36 ), new( -1, 0, -0.3f ) )
	};

	static PlacedGun M42RimBrowning => TripodBrowning.PlaceAt( 20, -56.85f, 121.6f, 1.08f );
}
