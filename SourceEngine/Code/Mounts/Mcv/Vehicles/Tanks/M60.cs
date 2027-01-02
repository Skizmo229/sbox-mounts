using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>
	/// The M60, the US main battle tank, with a 105 mm gun and the commander's own .50 in a small turret on top. Few M60s but the ones that
	/// laid bridges went to Vietnam; the game has it all the same.
	/// </summary>
	/// <remarks>
	/// <para>Sources: AFV Database (46.3 t, a diesel of 750 hp at 2400 rpm, 643 of that net, two gears with a torque converter, 30 mph, a
	/// 60% hill, a 36 in wall and a 102 in trench, 24 degrees of traverse and 4 of elevation a second, elevation from -9 to 19 degrees, 57
	/// shells, 5,950 rounds for the machine gun next to the gun and 900 for the .50, which goes from -10 to 54 degrees). It turns on the
	/// spot.</para>
	/// <para>Estimates: reverse speed, gear ratios, loading time, shell speed and damage.</para>
	/// <para>Model: all of the hatches are shut, so the crew see through periscopes. The rollers that the belts run back over stand
	/// still.</para>
	/// </remarks>
	static VehicleDefinition M60Tank => new()
	{
		Name = "tank_m60",
		Title = "M60 Tank",

		Shape = new()
		{
			Path = $"{DrivableModels}/military_tank_m60.mdl",
			Pieces = [new( $"{VehicleModels}/military_tank_m60.mdl" )],
			Offset = new( 0, 0, 0.4f ),

			Mass = 46300,
			// Steel of up to 14 cm in front.
			Health = 4000,
			BulletDamageScale = 0,
			Wreck = GibWreck( "military_tank_m60_gib", 8 ),

			GroundClearance = 17,

			Tracks = new()
			{
				Path = $"{DrivableModels}/military_tank_m60_tracks.mdl",
				Piece = new( $"{VehicleModels}/military_tank_m60_track_l.mdl" ),
				RightBeltPiece = new( $"{VehicleModels}/military_tank_m60_track_r.mdl" ),
				WheelsInBody = true,
				// The plate here is the guide in the middle of each link. The pins are in two rows.
				LinkTriangles = (20, 28),
				RoadWheels = WheelRow( y: 57.1f, z: 17.52f, x: [60.29f, 24.59f, -11.19f, -46.36f, -81.69f, -116.99f] ),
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
				Path = $"{DrivableModels}/military_tank_m60_turret.mdl",
				Pieces = [new( $"{VehicleModels}/military_tank_m60_tower.mdl" )],
				RingCenter = new( 0, 0, 66.6f ),
				DomeProfile = [(50, 66.7f), (52, 78), (50, 90), (42, 100), (30, 106)],
				Trunnion = new( 44, -1.75f, 81.6f ),
				Muzzle = new( 218, -1.75f, 81.7f ),
				BarrelParts = [Box( new( 72.8f, -11.7f, 75.7f ), new( 218.3f, 8.4f, 88.7f ) )],
				// The shield, and the searchlight on it.
				ElevatingParts = [Box( new( 32, -26, 68 ), new( 88.3f, 23, 108.6f ) )],
				CoaxialMuzzle = new( 60.5f, 10.5f, 88 ),

				RoofGun = new()
				{
					HatchCenter = new( -25.3f, -21.9f, 106 ),
					// The cupola itself turns too.
					RingRadius = 38,
					PartRadius = 30,
					LidHinge = new( -40, -21.9f, 122 ),
					// The lid stays shut.
					MaxLidHeight = 0,
					OriginalGun = Box( new( -11.4f, -35.5f, 110.6f ), new( 37, -6.8f, 125.7f ) ),
					Cover = Box( new( -11.4f, -34.3f, 111.8f ), new( 4.6f, -6.8f, 124.8f ) ),
					Trunnion = new( -3, -21.9f, 118.6f ),
					Muzzle = new( 36.8f, -21.95f, 118.6f ),
					LeftHand = new( -16, -19, 112 ),
					RightHand = new( -16, -25, 112 ),
					Ejector = new( 2, -26, 118 )
				}
			},

			// A T-bar, which nobody can see. This only places the driver's hands.
			SteeringWheel = new( 68, 0, 42 ),
			SteeringColumn = HiddenLeverColumn,
			SteeringWheelRadius = HiddenLeverRadius
		},

		MassCenter = new( -24, 0, 48 ),
		Horsepower = 750,
		// 643 hp are net, and the cross drive takes some of those.
		DrivetrainEfficiency = 0.7f,
		MaxRpm = 2400,
		ShiftRpm = 2250,
		Cylinders = 12,
		IsDiesel = true,
		Gears = [3, 1],
		StallTorqueRatio = 3,
		AxleRatio = 5.78f,
		DriveWheelRadius = 12.15f,

		TopSpeedMph = 30,
		ReverseSpeedMph = 10,
		TurningCircleFeet = 20,
		Braking = 0.45f,
		RollingResistance = 0.035f,
		DragArea = 8,

		// The top of the cupola. The aerial stands much higher.
		RoofHeight = 126,
		Driver = Seat.On( 50, 0, 25, 19 ) with { Periscope = new( 68, 0, 69 ) },
		// Troops rode on the engine deck, out of the way of the turret.
		Passengers = [.. Seat.Rows( 2, 22, Seat.On( -118, 34, 76.3f, 65.7f, 29, 90 ) with { IsOutside = true } )],

		Turret = new()
		{
			TraverseSpeed = 24,
			ElevationSpeed = 4,
			PitchRange = new( -9, 19 ),
			// Over the engine deck.
			RearSectorYaw = 125,
			RearMinPitch = 1,
			RecoilLength = 13,
			Gunner = Seat.On( 14, -20, 50, 32 ) with { Periscope = new( 34, -21, 109 ) },
			Sight = new( 74, -18, 87 ),
			Zoom = 6,
			MainGun = Cannon( "105 mm gun", capacity: 57, reloadTime: 7, damage: 260 ) with
			{
				BlastRadius = 450, ShellSpeed = 1170, PiercingDamage = 1700, Spread = 0.0005f, RecoilImpulse = 24000
			},
			CoaxialGun = M60MachineGun( 5950 ) with { Title = "7.62 mm machine gun", Casings = null, RoundsPerLoad = 250, Spread = 0.002f },
			RoofGunner = Seat.On( -28, -22, 68, 48 ) with { Periscope = new( -12, -22, 131 ) },
			RoofGun = BrowningMachineGun( 900 ) with { Casings = null },
			RoofGunPitchRange = new( -10, 54 )
		},

		Headlight = new( 84, 26.9f, 61 ),
		// Through the grilles at the back.
		Exhaust = new( new( -159, 0, 58 ), Vector3.Backward )
	};

	/// <summary>
	/// The M60 with a searchlight over its gun and a .50 out in the open on a lower cupola. The commander stands in the hatch behind that.
	/// The searchlight doesn't shine.
	/// </summary>
	/// <remarks>
	/// Sources: AFV Database (the first 300 M60s had their .50 like this, on a post instead of in a small turret of its own).
	/// </remarks>
	static VehicleDefinition M60Searchlight => M60Tank with
	{
		Name = "tank_m60_mg",
		Title = "M60 Tank with Searchlight",

		Shape = M60Tank.Shape with
		{
			Path = $"{DrivableModels}/military_tank_m60_mg.mdl",
			Tracks = M60Tank.Shape.Tracks with { Path = $"{DrivableModels}/military_tank_m60_mg_tracks.mdl" },

			Turret = M60Tank.Shape.Turret with
			{
				Path = $"{DrivableModels}/military_tank_m60_mg_turret.mdl",
				Pieces =
				[
					new( $"{VehicleModels}/military_tank_m60_tower_mg.mdl" ) { ExcludedMaterial = BuiltInBrowningMaterial },
					new( $"{VehicleModels}/military_tank_m60_tower_mg_glass.mdl", IsSolid: false )
				],

				RoofGun = new()
				{
					HatchCenter = new( -27.9f, -21.7f, 104.6f ),
					RingRadius = 36,
					PartRadius = 30,
					LidHinge = new( -40.4f, -21.9f, 122 ),
					MaxLidHeight = 126.6f,
					MinLidHeight = 119,
					LidRadius = 9,
					OriginalGun = Box( new( -22, -26, 127.4f ), new( 60, -17, 134 ) ),
					ElevatingPieces = [M60CupolaBrowning.GetTiltingPiece()],
					// The fork that holds the gun, on an arm that is bolted to the front of the cupola. The arm is the post of the jeep's gun,
					// laid flat. The game's own gun is smaller and sits on the cupola, where this one would be in its gunner's chest.
					TraversingPieces =
					[
						M60CupolaBrowning.GetTurningPiece(),
						new( $"{M38ModelPrefix}_machinegun.mdl", IsSolid: false, Position: new( -18.3f, -22.2f, 104.6f ),
							Orientation: new( 90, 0, 0 ), Scale: new( 0.65f, 0.65f, 0.3f ) )
						{
							ExcludedMaterial = BuiltInBrowningMaterial,
							IncludedBoxes = [Box( new( -11.5f, -26, 119 ), new( 6, -18, 128.5f ) )]
						}
					],
					Trunnion = M60CupolaBrowning.Position,
					Muzzle = M60CupolaBrowning.Muzzle,
					LeftHand = M60CupolaBrowning.LeftHand,
					RightHand = M60CupolaBrowning.RightHand,
					Ejector = M60CupolaBrowning.Ejector
				}
			}
		},

		Turret = M60Tank.Turret with
		{
			RoofGunner = Seat.InHatch( -31, -21.7f, 80 ),
			RoofGun = BrowningMachineGun( 900 ),
			RoofGunPitchRange = new( -8, 50 )
		}
	};

	static PlacedGun M60CupolaBrowning => TripodBrowning.PlaceAt( 4, -21.6f, 125, 1.08f );

	/// <summary>The game's M60 with a flamethrower for a gun. Its flame reaches as far as the M132's.</summary>
	/// <remarks>
	/// Sources: AFV Database (the real ones were M48s, the M67A2 of the Marines, with 365 gallons that lasted about a minute).
	/// </remarks>
	static VehicleDefinition M60Flame => M60Tank with
	{
		Name = "tank_m60_flame",
		Title = "M60 Flamethrower Tank",

		Shape = M60Tank.Shape with
		{
			Path = $"{DrivableModels}/military_tank_m60_flame.mdl",
			Tracks = M60Tank.Shape.Tracks with { Path = $"{DrivableModels}/military_tank_m60_flame_tracks.mdl" },

			Turret = M60Tank.Shape.Turret with
			{
				Path = $"{DrivableModels}/military_tank_m60_flame_turret.mdl",
				Pieces =
				[
					new( $"{VehicleModels}/military_tank_m60_tower_zippo.mdl" ),
					// This one's canvas has a hole behind the plate around its .50, which shows when the gun goes up. So the whole canvas of the
					// M60 is behind that, flatter and a little lower.
					new( $"{VehicleModels}/military_tank_m60_tower.mdl", IsSolid: false, Position: new( -3.14f, -1.23f, -12.3f ),
						Scale: new( 0.72f, 0.94f, 1.1f ) )
					{
						IncludedBoxes = [Box( new( -11.4f, -33.6f, 110.2f ), new( 0.3f, -7.5f, 124.7f ) )]
					}
				],
				Muzzle = new( 186.3f, -1.75f, 81.8f ),
				BarrelParts = [Box( new( 60.5f, -11.7f, 75.7f ), new( 186.6f, 8.4f, 88.7f ) )],
				// The .50 of this one sticks out of a curved plate, which slides around the front of the cupola as the gun goes up.
				RoofGun = M60Tank.Shape.Turret.RoofGun with
				{
					OriginalGun = Box( new( -11.4f, -35.5f, 110.2f ), new( 37, -6.8f, 125.7f ) ),
					Cover = Box( new( -11.4f, -34.3f, 110.2f ), new( 2.2f, -6.8f, 124.8f ) ),
					Trunnion = new( -9.7f, -23.3f, 115.7f ),
					Muzzle = new( 36.8f, -23.3f, 115.7f )
				}
			}
		},

		Turret = M60Tank.Turret with { RecoilLength = 0, MainGun = FlameGun( 365, 6, 2000 ) }
	};
}
