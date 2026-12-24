using Source1.Mcv;
using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

/// <summary>The armored carriers, one on wheels and two on tracks, in all of their versions.</summary>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The BTR-152V, a wheeled armored carrier, which is built on the truck before the ZiL-157.</summary>
	/// <remarks>
	/// <para>Its figures come from the same kinds of sources as those of the trucks: reprints of handbooks and road tests.</para>
	/// <para>Its armor stops rifles at any range, but a machine gun can wear it down here. Its own machine gun goes from 6 degrees down to
	/// 24 up and 45 to either side, and has 1250 rounds. It does as much harm as the game's PK.</para>
	/// </remarks>
	static VehicleDefinition Btr152 => new()
	{
		Name = "apc_btr152",
		Title = "BTR-152",

		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/vc_soviet_apc.mdl",
			Pieces = Parts( "vc_soviet_apc", ["_base", "_rubber"] ),
			Offset = new( 0, 0, -1.5f ),

			Mass = 7050,
			// The game's BTR-152 can't be destroyed, so its health and how little bullets do to it are made up for this mount.
			Health = 2500,
			BulletDamage = 0.1f,
			Wreck = Charred( "vc_soviet_apc_base" ),

			Clearance = 15,
			FrontWheel = new( 100.1f, 32.5f, 19.5f ),
			RearWheel = new( -56.25f, 32.5f, 20.05f ),
			Tandem = 48.7f,
			WheelRadius = 19.75f,
			WheelWidth = 12.3f,

			Mounts =
			[
				new()
				{
					Path = $"{VehicleModels}/drivable/vc_soviet_apc_gun.mdl",
					Axis = new( 21.4f, -0.5f, 80 ),
					Trunnion = new( 23, 1.25f, 82.9f ),
					Muzzle = new( 56.5f, 1.25f, 86.85f ),
					Tilting = [new( new Vector3( 12.5f, -2, 81.7f ), new Vector3( 57, 12.3f, 90 ) )],
					Turning = [new( new Vector3( 20, -2, 79.9f ), new Vector3( 23, 1, 82.3f ) )],
					LeftHand = new( 13.1f, 3.3f, 85.4f ),
					RightHand = new( 13.1f, -0.75f, 85.4f ),
					Ejector = new( 25, -0.5f, 85 )
				}
			],

			SteeringWheel = new( 46.75f, 20.43f, 54.74f ),
			SteeringColumn = new( 0.818f, -0.042f, -0.574f ),
			SteeringWheelRadius = 7.49f
		},

		MassCenter = new( 9, 0, 36 ),
		Horsepower = 110,
		WheelPower = 0.75f,
		MaxRpm = 3000,
		Cylinders = 6,
		ShiftRpm = 2800,
		Gears = [6.24f, 3.32f, 1.898f, 1, 0.81f],
		LowRange = 2.44f / 1.24f,
		AxleRatio = 7.6f * 1.24f,
		TyreRadius = 19.9f,

		TopSpeed = 40,
		ReverseSpeed = 6,
		TurningCircle = 72,
		Braking = 0.55f,
		DragArea = 4,
		WheelMass = 115,

		Driver = Seat.On( 33.5f, 21, 38.5f, 25.4f ),

		Mounts =
		[
			new()
			{
				Pitch = new( -6, 24 ),
				Yaw = new( -45, 45 ),
				Gunner = Seat.InHatch( -2, 1.25f, 36.5f ),
				Main = new( "7.62 mm machine gun", "Weapon_PK.Single", "vietnam_turrets_muzzleflash_dshk" )
				{
					Casings = "vietnam_weaponeffect_shelleject_side_mg_m60",
					Capacity = 1250, Load = 250, LoadTime = 8,
					Damage = 45, Spread = 0.0025f
				}
			}
		],

		Passengers = [Seat.On( 33.5f, -21.5f, 38.5f, 25.4f ), .. Seat.Rows( 4, 19.5f, Seat.On( -26.5f, 19.5f, 46.6f, 36.5f, 18, -90 ) )],

		Headlight = new( 107, 31.5f, 53 ),
		// The end of the muffler, under the hull.
		Exhaust = new( new( -34.9f, -11.8f, 26.6f ), Vector3.Backward )
	};

	/// <summary>
	/// The BTR-152 with a canvas over its troops. The place at the machine gun is under the canvas too, so nobody can use the gun. The
	/// canvas weighs 30 kg, an estimate.
	/// </summary>
	static VehicleDefinition Btr152Covered => Btr152 with
	{
		Name = "apc_btr152_covered",
		Title = "BTR-152 with Canvas",
		Shape = Btr152.Shape with
		{
			Path = $"{VehicleModels}/drivable/vc_soviet_apc_covered.mdl",
			Pieces = Parts( "vc_soviet_apc", ["_base", "_rubber"], canvas: "_accessory2" ),
			Mass = 7080,
			Mounts = []
		},
		MassCenter = new( 9, 0, 36 ),
		Mounts = []
	};

	/// <summary>The BTR-152 with the same canvas and branches all over it. The branches weigh 50 kg, an estimate.</summary>
	static VehicleDefinition Btr152Camouflaged => Btr152Covered with
	{
		Name = "apc_btr152_camo",
		PictureZoom = 1.32f,
		Title = "BTR-152 Camouflaged",
		Shape = Btr152Covered.Shape with
		{
			Path = $"{VehicleModels}/drivable/vc_soviet_apc_camo.mdl",
			Pieces = Parts( "vc_soviet_apc", ["_base", "_rubber"], canvas: "_accessory1" ),
			Mass = 7130
		},
		MassCenter = new( 9, 0, 36.5f )
	};

	/// <summary>
	/// The first M113, a tracked armored personnel carrier, with the gasoline engine. Its troops ride on the roof, as most of them did in
	/// Vietnam, or in the hold, which had room for eleven.
	/// </summary>
	/// <remarks>
	/// <para>From R. P. Hunnicutt's data for it, as the AFV Database has them: its weight, power, speed and turning circle. From the army's
	/// data, as the Federation of American Scientists has them: how fast it gets to 20 miles per hour (12 seconds) and stops from there (40
	/// feet).</para>
	/// <para>None of those say what gears it had or how fast it backs up. The gears here get it to 20 in the 12 seconds, and up the 60%
	/// hill that the sources say it climbs.</para>
	/// <para>Its gun has 2000 rounds, 100 of them ready to fire, and the whole cupola turns with it. How far the gun goes up and down is
	/// from the AFV Database too. How fast it turns by hand is an estimate.</para>
	/// <para>It swims, pushed by its tracks, at 5.8 km/h (Wikipedia and the Federation of American Scientists). How low it floats isn't in
	/// either.</para>
	/// <para>Model: it has the shields that crews in Vietnam added, and nothing inside to see. It is a seventh bigger all round than the
	/// real one, and floats as deep as the real one would for its weight. The vane that was put up at its front before it swam isn't on the
	/// model.</para>
	/// </remarks>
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

			// The weight without the crew and what they carry.
			Mass = 9212,
			// These two are the same as the BTR-152's.
			Health = 2500,
			BulletDamage = 0.1f,
			Wreck =
			[
				.. Enumerable.Range( 1, 10 ).Select( i => new VehicleShape.Fragment( $"{VehicleModels}/military_m113_body_gib{i:00}.mdl" ) )
			],

			Clearance = 16,
			FrontWheel = new( 64.95f, 51.8f, 15.1f ),
			RearWheel = new( -57.2f, 51.8f, 15.1f ),
			WheelRadius = 15.1f,
			WheelWidth = 17.4f,

			Tracks = new()
			{
				Path = $"{VehicleModels}/drivable/military_m113_tracks.mdl",
				Piece = new( $"{VehicleModels}/military_m113_wheel.mdl" ),
				RoadWheels =
				[
					new( 64.95f, 51.8f, 15.1f ),
					new( 34, 51.8f, 15.1f ),
					new( 4.15f, 51.8f, 15.1f ),
					new( -26.45f, 51.8f, 15.1f ),
					new( -57.2f, 51.8f, 15.1f )
				],
				RoadWheelRadius = 13.2f,
				Sprocket = new( 94.15f, 51.8f, 24.15f ),
				SprocketRadius = 12.95f,
				SprocketTeeth = 10,
				Idler = new( -84.65f, 51.8f, 25.35f ),
				IdlerRadius = 9.55f,
				BeltWidth = 17.4f
			},

			// The underside, out to the sides above the tracks. In the water the tracks push it along, so its "nozzles" are at the tracks.
			Hull = new()
			{
				Sections =
				[
					new( -103.2f, 25.5f, 51.8f, 80 ),
					new( -87.2f, 14.5f, 59.2f, 35.8f ),
					new( -71.2f, 10.2f, 59.2f, 25.8f ),
					new( -55.2f, 7.5f, 59.2f, 22.8f ),
					new( -39.2f, 7.5f, 59.2f, 21.8f ),
					new( -23.2f, 7.5f, 59.2f, 22.7f ),
					new( -7.2f, 7.5f, 59.2f, 22.7f ),
					new( 8.8f, 7.5f, 59.2f, 22.7f ),
					new( 24.8f, 7.5f, 59.2f, 22.7f ),
					new( 40.8f, 7.5f, 59.2f, 22.7f ),
					new( 56.8f, 7.5f, 59.2f, 22.8f ),
					new( 72.8f, 7.5f, 59.2f, 23.6f ),
					new( 88.8f, 8.9f, 59.2f, 31.7f ),
					new( 104.8f, 16.4f, 59.2f, 39.3f )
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
					Piece = new( $"{VehicleModels}/military_m113_body_part2.mdl" ) { Without = OldBrowningMaterial },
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
					Shields =
					[
						new( new Vector3( 31.3f, -19, 88 ), new Vector3( 35.4f, 19, 115 ) ),
						new( new Vector3( 15.7f, 15.1f, 88 ), new Vector3( 31.7f, 19, 115 ) ),
						new( new Vector3( 15.7f, -19, 88 ), new Vector3( 31.7f, -15.1f, 115 ) ),
						new( new Vector3( -20.3f, -13, 91.8f ), new Vector3( -14, 13, 117 ) )
					]
				}
			],

			// The driver steers with levers that nobody can see. These values only place the driver's hands.
			SteeringWheel = new( 68, 34, 58 ),
			SteeringColumn = new( 0.8f, 0, -0.6f ),
			SteeringWheelRadius = 7
		},

		MassCenter = new( 6, 0, 38 ),
		Horsepower = 215,
		// The fan, the gears and the turning sprockets took about half of the power.
		WheelPower = 0.45f,
		MaxRpm = 4000,
		Cylinders = 8,
		ShiftRpm = 3800,
		Gears = [5.3f, 2.8f, 1.6f, 1],
		Stall = 2.5f,
		// The sprocket has ten teeth for links of six inches.
		TyreRadius = 9.55f,
		AxleRatio = 5.68f,

		TopSpeed = 40,
		ReverseSpeed = 7,
		// Tracks don't push water well: about a sixth of the power ends up doing that. To turn, one track pushes harder than the other.
		WaterSpeed = 3.6f,

		Jets = new()
		{
			Engines = 1,
			Flow = 1.5f,
			PumpShare = 0.16f,
			Deflection = 30,
			Astern = 0.8f,
			Draft = 3.2f,
			Kind = "pushed by its tracks"
		},

		TurningCircle = 26,
		Braking = 0.33f,
		RollingResistance = 0.029f,
		DragArea = 4.4f,

		Roof = 92,
		// With the hatch shut, the driver sees through the periscopes ahead of it.
		Driver = Seat.On( 46, 34, 41, 24 ) with { Periscope = new( 64, 34, 94 ) },

		Mounts = [new() { TurnSpeed = 75, Pitch = new( -21, 58 ), Gunner = Seat.InHatch( 3, 0, 61 ), Main = Browning( 2000 ) }],

		Passengers =
		[
			Seat.OnRoof( 3, 51, 83.3f ),
			Seat.OnRoof( 3, -51, 83.3f ),
			Seat.OnRoof( -16, 51, 83.3f ),
			Seat.OnRoof( -44, -51, 83.3f ),
			Seat.OnRoof( -64, 51, 83.3f ),
			Seat.OnRoof( -65, -51, 83.3f ),
			Seat.OnRoof( -85, 51, 83.3f ),
			Seat.OnRoof( -86, -51, 83.3f )
		],

		Inside = [.. Seat.Rows( 5, 19, Seat.On( -10, 40, 38, 21, yaw: -90 ) ), Seat.On( -20, 0, 38, 21, yaw: 180 )],
		// The hatch is all of the ramp, which doesn't open.
		Hatch = new( new Vector3( -112, -35, 30 ), new Vector3( -98, 35, 88 ) ),

		Headlight = new( 80, 54, 80 ),
		Exhaust = new( new( 61, -53.7f, 89.8f ), Vector3.Up )
	};

	/// <summary>
	/// The M113 with the 106 mm recoilless rifle on the right of its roof, as the game has it, and its cupola with the .50. The rifle's
	/// gunner sits on the roof next to it.
	/// </summary>
	/// <remarks>
	/// <para>The rifle and its mounting are the same as the jeep's, and so is what they do. But the cupola's shields and the roof ahead of
	/// the rifle are in its way.</para>
	/// <para>Estimates: what this M113 weighs more, and that it carries twelve shells.</para>
	/// </remarks>
	static VehicleDefinition M113Recoilless => M113 with
	{
		Name = "apc_m113_m40",
		Title = "M113 APC with M40",

		Shape = M113.Shape with
		{
			Path = $"{VehicleModels}/drivable/military_m113_m40.mdl",
			Pieces = Parts( "military_m113", ["_body_part1_m40"] ),
			Mass = 9640,
			Tracks = M113.Shape.Tracks with { Path = $"{VehicleModels}/drivable/military_m113_m40_tracks.mdl" },
			// The rifle and the wheel that points it up and down. The mounting stays in the body.
			Omitted =
			[
				new( new Vector3( -72.5f, -47.1f, 98.85f ), new Vector3( 71, -27.9f, 115.75f ) ),
				new( new Vector3( -41.5f, -37.5f, 93.65f ), new Vector3( -30.4f, -32.2f, 104.25f ) )
			],

			Mounts =
			[
				M113.Shape.Mounts[0] with { Path = $"{VehicleModels}/drivable/military_m113_m40_gun.mdl" },
				new()
				{
					Path = $"{VehicleModels}/drivable/military_m113_m40_rifle.mdl",
					Added = [CarrierRifle.Tilting()],
					Axis = new( -26.53f, -39.43f, 90.75f ),
					Trunnion = CarrierRifle.Place,
					Muzzle = CarrierRifle.Muzzle,
					BesideMuzzle = new( -2.53f, -39.43f, 108.35f ),
					Tilting = [new( new Vector3( -71.5f, -46.9f, 98.95f ), new Vector3( 70.5f, -27.9f, 115.25f ) )],
					// What turns the rifle, and the arm that it is on. The drum under those stands still.
					Turning =
					[
						new( new Vector3( -41.5f, -45.9f, 90.75f ), new Vector3( -20.5f, -30.9f, 104.75f ) ),
						new( new Vector3( -37.5f, -43.9f, 84.45f ), new Vector3( -29, -35.9f, 100.75f ) )
					],
					LeftHand = CarrierRifle.LeftHand,
					RightHand = CarrierRifle.RightHand
				}
			]
		},

		MassCenter = new( 5, -1, 40 ),

		Mounts =
		[
			M113.Mounts[0],
			M38Recoilless.Mounts[0] with
			{
				Name = "Rifle",
				// The rifle turns from the side of the shields to where its breech gets to them.
				Yaw = new( -95, 12 ),
				FrontYaw = 40,
				FrontPitch = -9,
				Gunner = Seat.OnFloor( -44, -24, 83.8f, 0 ) with { IsOutside = true },
				Sight = new( -25.53f, -33.68f, 112.05f ),
				Main = M38Recoilless.Mounts[0].Main with { Capacity = 12 }
			}
		],

		// Nobody rides on the side that the rifle is on.
		Passengers =
		[
			Seat.OnRoof( 3, 51, 83.3f ),
			Seat.OnRoof( -16, 51, 83.3f ),
			Seat.OnRoof( -64, 51, 83.3f ),
			Seat.OnRoof( -85, 51, 83.3f )
		]
	};

	/// <summary>
	/// The M132: the M113 with a flamethrower in a small turret instead of its cupola, and its fuel where the troops would be.
	/// </summary>
	/// <remarks>
	/// <para>From the AFV Database: its weight (10,598 kg), top speed (38 mph, and 3.5 in the water), 200 gallons that last for 32 seconds,
	/// that the flame gun goes from 8 degrees down to 55 up and all the way round by hand, the machine gun next to it with 2,000 rounds,
	/// and its crew of two.</para>
	/// <para>The AFV Database says that its flame reached 200 m. Here it reaches 50, which is four times as far as the game's own
	/// flamethrower, as the maps aren't big enough for more.</para>
	/// <para>Estimate: how fast its gunner cranks the turret.</para>
	/// </remarks>
	static VehicleDefinition M132 => M113 with
	{
		Name = "apc_m132",
		Title = "M132 Flamethrower",

		Shape = M113.Shape with
		{
			Path = $"{VehicleModels}/drivable/military_m132.mdl",
			Mass = 10598,
			Tracks = M113.Shape.Tracks with { Path = $"{VehicleModels}/drivable/military_m132_tracks.mdl" },
			Mounts = [],

			Turret = new()
			{
				Path = $"{VehicleModels}/drivable/military_m132_turret.mdl",
				Pieces = [new( $"{VehicleModels}/military_m132_tower.mdl" )],
				Ring = new( 0, 0, 87.3f ),
				Dome = [(21.7f, 87.3f), (21.6f, 97), (9, 104)],
				Trunnion = new( 5.7f, 0, 100.5f ),
				Muzzle = new( 63, 6.77f, 99.1f ),
				BesideMuzzle = new( 55.8f, -6.66f, 99.1f ),
				Tilting =
				[
					new( new Vector3( 14, -12.8f, 94.8f ), new Vector3( 63.2f, -1, 105.2f ) ),
					new( new Vector3( 14, 1, 94.8f ), new Vector3( 63.2f, 12.8f, 105.2f ) ),
					new( new Vector3( 2.4f, -14.7f, 98.3f ), new Vector3( 8.9f, 14.7f, 102.8f ) )
				]
			}
		},

		MassCenter = new( 2, 0, 41 ),
		// The M132 got nearly as fast as the lighter M113 with the same engine.
		WheelPower = 0.56f,

		TopSpeed = 38,
		WaterSpeed = 3.5f,

		Roof = 105,

		Mounts = [],

		Turret = new()
		{
			TurnSpeed = 40,
			TiltSpeed = 30,
			Pitch = new( -8, 55 ),
			Recoil = 0,
			// The gunner sits under the dome, looking out through the periscope on it.
			Gunner = Seat.On( 0, 0, 58, 40 ) with { Periscope = new( 4, 0, 108 ) },
			Sight = new( 5, 0, 108 ),
			Zoom = 2,
			Main = FlameGun( 200, 6.25f, 2000 ),
			Beside = M60( 2000 ) with { Title = "7.62 mm machine gun", Casings = null, Load = 250, Spread = 0.002f }
		},

		// Nobody rides along on the M132.
		Passengers = [],
		Inside = [],
		Hatch = default
	};

	/// <summary>The Type 63, or YW531, the Chinese armored personnel carrier that the North Vietnamese had.</summary>
	/// <remarks>
	/// <para>From Wikipedia: its weight (12.6 t), engine (260 horsepower, a diesel), five gears and one back, 65 km/h, two of a crew and
	/// ten or more in the back, the 12.7 mm machine gun out in the open, and that it swims, pushed by its tracks. The real gun turns all
	/// the way round. Here it stops at 80 degrees to either side.</para>
	/// <para>Estimates, as Wikipedia says none of them: how fast its engine turns, the ratios of its gears, how fast it backs up and swims,
	/// its turning circle and how much there is for the gun.</para>
	/// <para>Model: its gunner's hatch is shut, so here the hatch's lid lies on the roof behind it. The gun is the game's own from a
	/// tripod, on the pivot of the plainer one that the model was made with. The board that was put up at its front to swim isn't on the
	/// model.</para>
	/// </remarks>
	static VehicleDefinition Type63 => new()
	{
		Name = "apc_type63",
		Title = "Type 63 APC",

		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/military_type63.mdl",
			Pieces =
			[
				new( $"{VehicleModels}/military_type63_body.mdl" ),
				new( $"{VehicleModels}/military_type63_body.mdl", -90, false, new( -36, 0, 5.65f ) )
				{
					Only = [new( new Vector3( -85.2f, -17.5f, 78.9f ), new Vector3( -50, 17.5f, 83.2f ) )]
				}
			],
			Yaw = -90,
			Offset = new( 0, 0, 5.65f ),

			Mass = 12600,
			// The steel is 14 mm thick at most.
			Health = 2300,
			BulletDamage = 0.1f,
			Wreck = Burnt( "military_type63_body_gib", 8 ),

			Clearance = 15,
			FrontWheel = new( 59.8f, 53.4f, 16.85f ),
			RearWheel = new( -56.7f, 53.4f, 16.85f ),
			WheelRadius = 16.85f,
			WheelWidth = 18.4f,

			// The hatch's lid, and the gun but for its pivot and cradle.
			Omitted =
			[
				new( new Vector3( -48.8f, -17.3f, 78.9f ), new Vector3( -14.3f, 17.3f, 83.2f ) ),
				new( new Vector3( -24, -9, 81.2f ), new Vector3( 35, 3.9f, 100 ) ),
				new( new Vector3( -24, 1.5f, 83 ), new Vector3( -19.5f, 4.6f, 92 ) ),
				new( new Vector3( -14, 3.9f, 84 ), new Vector3( -3, 15.3f, 92.6f ) ),
				new( new Vector3( -17.5f, -3.2f, 88.6f ), new Vector3( -13.8f, 4.9f, 92.2f ) )
			],

			Tracks = new()
			{
				Path = $"{VehicleModels}/drivable/military_type63_tracks.mdl",
				Piece = new( $"{VehicleModels}/military_type63_track.mdl" ),
				WheelsInBody = true,
				RoadWheels =
				[
					new( 59.8f, 53.4f, 16.85f ),
					new( 21.5f, 53.4f, 16.85f ),
					new( -17.25f, 53.4f, 16.85f ),
					new( -56.7f, 53.4f, 16.85f )
				],
				RoadWheelRadius = 15.7f,
				RoadWheelWidth = 10,
				Sprocket = new( 91.9f, 53.4f, 25.4f ),
				SprocketRadius = 13.1f,
				SprocketTeeth = 9,
				Idler = new( -93.68f, 54, 24.72f ),
				IdlerRadius = 10.5f,
				BeltWidth = 18.4f
			},

			// The hull is a tub between the tracks with wide sides over them, as deep on the whole as this.
			Hull = new()
			{
				Sections =
				[
					new( -106, 28, 57.8f, 49 ),
					new( -94, 20, 57.8f, 40 ),
					new( -84, 16, 57.8f, 34 ),
					new( -40, 16, 57.8f, 33.5f ),
					new( 0, 16, 57.8f, 33.5f ),
					new( 40, 17, 57.8f, 34 ),
					new( 76, 18, 57.8f, 34.5f ),
					new( 90, 19, 57.8f, 37 ),
					new( 104, 30, 57.8f, 45 ),
					new( 116, 45, 57.8f, 57 )
				],

				Nozzles = [new( -88, 53.4f, 22 ), new( -88, -53.4f, 22 )],
				Intake = new( 0, 0, 12 ),
				Skims = false,
				ModelScale = 1.06f
			},

			Mounts =
			[
				new()
				{
					Path = $"{VehicleModels}/drivable/military_type63_gun.mdl",
					Added = [Type63Gun.Tilting()],
					Axis = new( -12.65f, 0.37f, 84 ),
					Trunnion = new( -15, 0.68f, 90.35f ),
					Muzzle = Type63Gun.Muzzle,
					Tilting = [],
					Turning = [new( new Vector3( -16.4f, -3.3f, 83.7f ), new Vector3( -10, 4.7f, 91.9f ) )],
					LeftHand = Type63Gun.LeftHand,
					RightHand = Type63Gun.RightHand,
					Ejector = Type63Gun.Ejector
				}
			],

			// The driver steers with levers that nobody can see. These values only place the driver's hands.
			SteeringWheel = new( 62, 34, 56 ),
			SteeringColumn = new( 0.8f, 0, -0.6f ),
			SteeringWheelRadius = 7
		},

		MassCenter = new( 4, 0, 40 ),
		Horsepower = 260,
		WheelPower = 0.7f,
		IsDiesel = true,
		MaxRpm = 2000,
		Cylinders = 8,
		ShiftRpm = 1900,
		// The first gear is low enough for a 60% hill.
		Gears = [10.5f, 5.2f, 3, 1.7f, 1],
		TyreRadius = 10.6f,
		AxleRatio = 3.15f,

		TopSpeed = 40,
		ReverseSpeed = 5,
		WaterSpeed = 3.7f,

		Jets = new()
		{
			Engines = 1,
			Flow = 1.8f,
			PumpShare = 0.16f,
			Deflection = 30,
			Astern = 0.8f,
			Draft = 4,
			Kind = "pushed by its tracks"
		},

		TurningCircle = 24,
		Braking = 0.4f,
		RollingResistance = 0.035f,
		DragArea = 5,

		Roof = 83,
		// With the hatch shut, the driver sees through the periscopes ahead of it.
		Driver = Seat.On( 46, 34, 38, 20 ) with { Periscope = new( 70, 34, 80 ) },

		Mounts =
		[
			new()
			{
				Pitch = new( -8, 60 ),
				Yaw = new( -80, 80 ),
				Gunner = Seat.InHatch( -33, 0.4f, 40 ),
				ArmLength = 15,
				Floor = new( new Vector3( -39, -8, 39.7f ), new Vector3( -27, 8, 40.2f ) ),
				Main = new( "12.7 mm machine gun", "Weapon_Turrets_DSHK.Single", "vietnam_turrets_muzzleflash_dshk" )
				{
					Capacity = 500, Load = 50, LoadTime = 5, FireRate = 8,
					Damage = 55, Spread = 0.0025f
				}
			}
		],

		Passengers =
		[
			Seat.OnRoof( -54, 42, 79.3f ),
			Seat.OnRoof( -54, -42, 79.3f ),
			Seat.OnRoof( -82, 42, 79.3f ),
			Seat.OnRoof( -82, -42, 79.3f )
		],
		Inside = [.. Seat.Rows( 5, 12.5f, Seat.On( -42, 34, 36, 18, yaw: -90 ) )],
		// The hatch is the door, which doesn't open.
		Hatch = new( new Vector3( -112, -22, 20 ), new Vector3( -98, 22, 72 ) ),

		Headlight = new( 79, 52.8f, 75.8f ),
		// The exhaust comes out of the grille high on the right of the hull.
		Exhaust = new( new( -12, -52, 64 ), new( 0, -1, 0.2f ) )
	};
}
