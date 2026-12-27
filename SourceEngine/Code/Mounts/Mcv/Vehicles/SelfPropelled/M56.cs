using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>
	/// The M56 Scorpion: a 90 mm antitank gun on tracks, light enough to drop by parachute, which the 173rd Airborne Brigade had in
	/// Vietnam. It has no armor but the shield on its gun, which keeps the blast off whoever sits behind it.
	/// </summary>
	/// <remarks>
	/// <para>Sources: AFV Database (7,144 kg, a gasoline engine of 200 hp at 3000 rpm, 165 of that at the gears, two gears with a torque
	/// converter, 28 mph, a 60% hill, a 30 in wall and a 48 in trench, 12.8 in clearance, 30 degrees of traverse each way and 15 of
	/// elevation, both by hand, 29 rounds); Tank Encyclopedia (ten rounds a minute, the armor piercing shell at 914 m/s, a sight of 4
	/// power, which goes to 8).</para>
	/// <para>Estimates: reverse speed, gear ratios, how fast a gunner cranks, how far the barrel slides (that was over a meter, more than
	/// the model has room for), shell damage and recoil.</para>
	/// <para>Differs: MCV has no 90 mm gun, so this one has the recoilless rifle's sound. The real gun went down to -10 degrees, but the
	/// model's hood is in the way below -7.</para>
	/// <para>Model: the gun is a model of its own, which turns about the origin that both share. The belts are bands of rubber with steel
	/// bars across, as the real ones were.</para>
	/// </remarks>
	static VehicleDefinition M56 => new()
	{
		Name = "tank_m56",
		Title = "M56 Scorpion",

		Shape = new()
		{
			Path = $"{DrivableModels}/military_m56_scorpion.mdl",
			Pieces = ModelPieces( "military_m56_scorpion", ["_base"] ),
			Yaw = 90,
			Offset = new( 0, 0, 0.11f ),

			Mass = 7144,
			Health = 1300,
			BulletDamageScale = 0.4f,
			Wreck = CharredWreck( "military_m56_scorpion_parked" ),

			GroundClearance = 12.8f,

			Tracks = new()
			{
				Path = $"{DrivableModels}/military_m56_scorpion_tracks.mdl",
				LinkTriangles = (12, 0),
				BandTriangles = 712,
				RoadWheels = WheelRow( y: 41.8f, z: 14.95f, x: [55.18f, 19.98f, -14.89f, -45.02f] ),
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
				Path = $"{DrivableModels}/military_m56_scorpion_turret.mdl",
				Pieces = ModelPieces( "military_m56_scorpion", ["_gun"] ),
				// The post that the gun turns on, with its shield and cradle.
				RingCenter = new( 0, 0, 48.1f ),
				DomeProfile = [(11, 48.1f), (11, 61)],
				ArmorPlates =
				[
					Box( new( 20.8f, -33.1f, 62.1f ), new( 28.9f, 33.1f, 83.6f ) ),
					Box( new( -33.5f, -15.3f, 66 ), new( 11.9f, 15.3f, 83 ) )
				],
				Trunnion = new( 0, 0, 69.1f ),
				Muzzle = new( 143.3f, 0, 69.4f ),
				BarrelParts = [Box( new( 51, -6, 65.9f ), new( 143.5f, 6, 72.95f ) )],
				// What slides back with the barrel: its rear end in the cradle, and the breech.
				BreechParts =
				[
					Box( new( -38.95f, -6, 63.5f ), new( 30.85f, 6, 75.5f ) ),
					Box( new( -52.4f, -12.3f, 58.4f ), new( -38.65f, 12.3f, 79 ) )
				],
				// The cradle with its cylinders, the sleeve round the barrel, the shield bolted to that, and the sight. These reach lower
				// at the back than at the front, so the back has boxes of its own.
				ElevatingParts =
				[
					Box( new( -53, -33.4f, 61.3f ), new( 52, 33.4f, 84 ) ),
					Box( new( -53, -14.5f, 58.4f ), new( -27.8f, 14.5f, 84 ) ),
					Box( new( -24, -2, 60.3f ), new( -21.5f, 2, 62.8f ) )
				],
				// The bellows of the screw that lifts the gun.
				Strut = Box( new( -23.5f, -1.8f, 52.6f ), new( -17.9f, 1.8f, 60.15f ) )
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
		DrivetrainEfficiency = 0.7f,
		MaxRpm = 3000,
		ShiftRpm = 2800,
		Cylinders = 6,
		Gears = [2.8f, 1],
		StallTorqueRatio = 3,
		AxleRatio = 6.34f,
		DriveWheelRadius = 9.95f,

		TopSpeedMph = 28,
		ReverseSpeedMph = 10,
		// It can hold one belt still.
		TurningCircleFeet = 13,
		Braking = 0.5f,
		// Rubber bands, on tires with air in them.
		RollingResistance = 0.03f,
		DragArea = 4.5f,

		RoofHeight = 84,
		// Looks out through the window in the shield.
		Driver = Seat.On( -5.2f, 24.5f, 45.5f, 24 ),
		// The commander sits behind the driver with their legs over the side, as the breech needs the room behind the gun. The loader sits
		// on the right.
		Passengers =
		[
			Seat.On( -29.5f, 42.5f, 57.4f, 38.9f, 26, 90 ) with { IsOutside = true },
			Seat.On( 10.6f, -42, 59.9f, 50 ) with { IsOutside = true }
		],

		Turret = new()
		{
			TraverseSpeed = 12,
			ElevationSpeed = 5,
			PitchRange = new( -7, 15 ),
			YawRange = new( -30, 30 ),
			RecoilLength = 34,
			RecoilReturnTime = 1,
			// Right of the gun, looking over the shield, as the telescope is right in front of their eyes.
			Gunner = Seat.On( -21.5f, -21.1f, 45.9f, 24 ) with { IsOutside = true, Periscope = new( -14, -24, 88 ) },
			// In front of the hole in the shield that the telescope looks through.
			Sight = new( 30, -22.75f, 74.1f ),
			Zoom = 4,
			IsOpenSight = true,
			MainGun = Cannon( "90 mm gun", capacity: 29, reloadTime: 6, damage: 215 ) with
			{
				BlastRadius = 400, ShellSpeed = 914, PiercingDamage = 1200, Spread = 0.0005f, RecoilImpulse = 13000
			}
		},

		Headlight = new( 61.5f, 48.6f, 50.7f ),
		RightHeadlight = new( 61.5f, -48.6f, 50.7f ),
		// One of the two pipes that go out to the sides ahead of the shield.
		Exhaust = new( new( 26.4f, 48.8f, 60.8f ), new( -0.26f, 0.97f, 0.1f ) )
	};
}
