using Source1.Mcv;
using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

/// <summary>The patrol boat, the SEAL boat and the cargo ship.</summary>
/// <remarks>
/// The vehicle that the Sandbox game drives has four wheels, so a boat has some too: tiny ones inside its hull, which nobody sees.
/// </remarks>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The PBR, the navy's river patrol boat. This is the second kind.</summary>
	/// <remarks>
	/// <para>From the Museum of the American G.I., which has one: its weight with everything aboard (8.9 short tons), its draft of 2 feet,
	/// two diesels of 216 horsepower and 28.5 knots. From the marker at the one in Hackensack: its two jets moved 10,000 gallons a minute
	/// each.</para>
	/// <para>Everybody who writes about the PBR says that it turns in its own length and stops from full speed within a few boat lengths.
	/// The share of the engines' power that the jets make something of, and how far the jets turn, are what it takes for that.</para>
	/// <para>Its guns, two in the tub and one at the stern, are those of the real one. Estimates: how far they go up, down and round, and
	/// how many rounds are aboard.</para>
	/// <para>Model: it is 37 feet long at the waterline's height, where the real one has 32. With the real weight it floats as deep as that
	/// one did.</para>
	/// </remarks>
	static VehicleDefinition Pbr => new()
	{
		Name = "boat_pbr",
		Title = "PBR Patrol Boat",

		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/us_patrol_boat_river.mdl",
			Pieces = [new( PatrolBoatModel ) { Without = OldBrowningMaterial }],
			Yaw = 180,
			// This puts the keel on the ground.
			Offset = new( 0, 0, 28.65f ),

			Mass = 8074,
			// The game has no health for this boat. The real hull was only plastic, with some steel round the crew, but the boat stayed
			// afloat with holes in it.
			Health = 2000,
			BulletDamage = 0.25f,
			Wreck = Charred( "us_patrol_boat_river" ),

			Clearance = 0,
			FrontWheel = new( 60, 20, 30 ),
			RearWheel = new( -60, 20, 30 ),
			WheelRadius = 2,
			WheelWidth = 2,

			Hull = new()
			{
				Sections =
				[
					new( -164, 4.65f, 64, 13.65f ),
					new( -120, 3.65f, 64, 13.15f ),
					new( -76, 2.65f, 66, 14.15f ),
					new( -32, 2.65f, 67, 16.15f ),
					new( 12, 2.15f, 68, 19.15f ),
					new( 56, 1.65f, 68, 23.65f ),
					new( 100, 1.15f, 66, 29.65f ),
					new( 144, 1.15f, 60, 34.65f ),
					new( 180, 4.65f, 53, 41.65f ),
					new( 204, 14.65f, 42, 51.65f ),
					new( 224, 32.65f, 31, 61.65f ),
					new( 242, 53.65f, 17, 67.65f )
				],

				Nozzles = [new( -180, 30.1f, 20.15f ), new( -180, -30.1f, 20.15f )],
				Intake = new( -120, 0, 8.65f )
			},

			Mounts =
			[
				// The two guns in the tub, with a plate in front and a rest for the gunner's back.
				new()
				{
					Path = $"{VehicleModels}/drivable/us_patrol_boat_river_tub.mdl",
					Axis = new( 154.5f, 0, 80 ),
					Trunnion = new( 166, 0.1f, 89.2f ),
					Added = [PatrolTubLeft.Tilting(), PatrolTubRight.Tilting()],
					Muzzle = PatrolTubLeft.Muzzle,
					OtherMuzzle = PatrolTubRight.Muzzle,
					Tilting = [new( new Vector3( 140, -34, 87.8f ), new Vector3( 236, 34, 102 ) )],
					Turning =
					[
						new( new Vector3( 128, -18.5f, 65 ), new Vector3( 141, 18.5f, 88 ) ),
						new( new Vector3( 132, -16.5f, 71 ), new Vector3( 178, 16.5f, 77 ) ),
						new( new Vector3( 181, -12, 73 ), new Vector3( 190, 12, 92 ) ),
						new( new Vector3( 165, -23.5f, 76 ), new Vector3( 182, 23.5f, 91 ) )
					],
					// The gunner holds the inner grip of each gun.
					LeftHand = PatrolTubLeft.RightHand,
					RightHand = PatrolTubRight.LeftHand,
					Ejector = PatrolTubRight.Ejector,
					Shields = [new( new Vector3( 181.9f, -11.2f, 73.5f ), new Vector3( 189.3f, 11.2f, 91.9f ) )]
				},
				// The gun on three legs at the stern, behind two plates.
				new()
				{
					Path = $"{VehicleModels}/drivable/us_patrol_boat_river_stern.mdl",
					Facing = 180,
					Axis = PatrolSternAxis,
					Trunnion = new( -162.6f, 0.35f, 94 ),
					Added = [PatrolStern.Tilting( 180, PatrolSternAxis )],
					Muzzle = PatrolStern.Muzzle,
					Tilting =
					[
						new( new Vector3( -242.5f, -4.8f, 93.05f ), new Vector3( -147, 4.05f, 104 ) ),
						new( new Vector3( -171, 2, 100.2f ), new Vector3( -168, 9, 102.5f ) )
					],
					Turning = [new( new Vector3( -179, -21, 77 ), new Vector3( -158, 21, 112 ) )],
					LeftHand = PatrolStern.LeftHand,
					RightHand = PatrolStern.RightHand,
					Ejector = PatrolStern.Ejector,
					Shields =
					[
						new( new Vector3( -154.4f, 3.5f, 77.4f ), new Vector3( -147.4f, 20.5f, 111.8f ) ),
						new( new Vector3( -154.4f, -20.5f, 77.4f ), new Vector3( -147.4f, -3.5f, 111.8f ) )
					]
				}
			],

			SteeringWheel = new( 25, 32.8f, 80.2f ),
			SteeringColumn = new( 1, 0, 0 ),
			SteeringWheelRadius = 9.1f
		},

		MassCenter = new( -28, 0, 48.65f ),
		Horsepower = 432,
		MaxRpm = 2800,
		Cylinders = 6,
		IsTwoStroke = true,
		ShiftRpm = 2800,
		IsDiesel = true,
		Jets = new() { Engines = 2, Flow = 1.262f, PumpShare = 0.79f, Deflection = 32, Draft = 2 },

		TopSpeed = 32.8f,
		ReverseSpeed = 8,
		DragArea = 9,

		// A boat doesn't use these, but they have to be set.
		Gears = [1],
		AxleRatio = 1,
		TyreRadius = 2,
		TurningCircle = 32,
		Braking = 0,

		Roof = 137,
		IsOpen = true,
		Driver = Standing( 6, 32.8f, 47.2f ),

		Mounts =
		[
			// Further back than this, the guns have to fire over the cabin.
			new()
			{
				Name = "Bow guns",
				TurnSpeed = 75,
				Pitch = new( -15, 55 ),
				RearYaw = 130,
				RearPitch = 30,
				Gunner = Standing( 135.5f, 0, 38 ) with { Exit = new( 112, 0, 79 ) },
				Main = Browning( 2000 ) with { Title = "Twin .50 cal", FireRate = 16, Load = 200 }
			},
			// This gun stops before it points at the cabin.
			new()
			{
				Name = "Stern gun",
				Pitch = new( -20, 60 ),
				Yaw = new( 60, 300 ),
				Gunner = Standing( -191.6f, 0.35f, 40.7f ) with { Exit = new( -125, 0, 45.2f ) },
				ArmLength = 15,
				Floor = new( new Vector3( -181, -42, 40 ), new Vector3( -106, 42, 41 ) ),
				Main = Browning( 1000 )
			}
		],

		Passengers =
		[
			Standing( 8, -28, 47.2f ),
			// Two stand behind the two shields on the engine covers.
			Standing( -86, 15, 72.7f, 90 ),
			Standing( -86, -15, 72.7f, -90 ),
			// Three sit on the lockers at the stern.
			Seat.On( -138, 55, 59.4f, 40.7f, yaw: -90 ),
			Seat.On( -150, -55, 59.4f, 40.7f, yaw: 90 ),
			Seat.On( -166, 55, 59.4f, 40.7f, yaw: -90 )
		],

		// The first lamp is on the cabin's roof.
		Headlight = new( 50, 16.2f, 143.4f ),
		OtherHeadlight = new( 177, -28, 96 ),
		Exhaust = new( new( -191, 46, 40 ), new( -1, 0, 0.1f ) )
	};

	/// <summary>The model of the patrol boat. The guns of other boats stand on parts of it.</summary>
	const string PatrolBoatModel = $"{VehicleModels}/us_patrol_boat_river.mdl";

	/// <summary>
	/// The left gun in the patrol boat's tub. All of the boat's guns are made as big as the ones that the model had, which its mounts are
	/// made for.
	/// </summary>
	static PlacedGun PatrolTubLeft => Browning50.On( 166, 13.4f, 87.9f, 1.15f );
	/// <summary>The right gun in the patrol boat's tub.</summary>
	static PlacedGun PatrolTubRight => Browning50.On( 166, -13.2f, 87.9f, 1.15f );
	/// <summary>The gun at the patrol boat's stern, far enough back for its ammunition box to be clear of the shields.</summary>
	static PlacedGun PatrolStern => Browning50.On( -160.6f, 0.35f, 92.9f, 1.15f );
	/// <summary>The middle of what the gun at the patrol boat's stern turns on.</summary>
	static readonly Vector3 PatrolSternAxis = new( -162.8f, 0, 86 );

	/// <summary>The LSSC, the light boat that carried a SEAL team.</summary>
	/// <remarks>
	/// <para>From Wikipedia and warboats.org: its weight (5 tons), draft of a foot and a half, two Ford 427 gasoline engines of 350
	/// horsepower with a Jacuzzi water jet each, its crew of three with six SEALs, and its two M60s and a .50. Its speed is given as over
	/// 30 knots.</para>
	/// <para>Its jets are of the same make as the PBR's, and are taken to move as much water and make as much of the power. That would take
	/// the boat faster than its speed, so it is held to that.</para>
	/// <para>Estimate: the engine speed at which its engines make their power.</para>
	/// <para>Model: it has no guns, but it has sockets for them. The M60s are in the front two, and the .50 is the patrol boat's on its
	/// stand. The model is 33 feet long, where the real one has 24, but it is much as long at the waterline, and floats as deep with the
	/// real weight.</para>
	/// </remarks>
	static VehicleDefinition Lssc => new()
	{
		Name = "boat_lssc",
		Title = "LSSC SEAL Boat",

		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/light_seal_support_craft.mdl",
			Pieces = Parts( "light_seal_support_craft", [""] ),
			Yaw = 90,
			// This puts the keel on the ground.
			Offset = new( 0, 0, 23.43f ),

			Mass = 4536,
			// The game has no health for this boat. The real hull was aluminum, with ceramic armor and nylon round the crew.
			Health = 1500,
			BulletDamage = 0.35f,
			Wreck = Charred( "light_seal_support_craft" ),

			Clearance = 0,
			FrontWheel = new( 60, 20, 30 ),
			RearWheel = new( -60, 20, 30 ),
			WheelRadius = 2,
			WheelWidth = 2,

			Hull = new()
			{
				Sections =
				[
					new( -222, 0.19f, 61, 19.37f ),
					new( -190, 0.19f, 65, 20.05f ),
					new( -158, 0.19f, 67, 19.97f ),
					new( -126, 0.19f, 75, 18.14f ),
					new( -94, 0.19f, 75, 18.75f ),
					new( -62, 0.29f, 77, 19.1f ),
					new( -30, 1.45f, 77, 20.67f ),
					new( 2, 5.26f, 77, 22.24f ),
					new( 34, 9.27f, 75, 25.11f ),
					new( 66, 13.4f, 69, 29.18f ),
					new( 98, 19.45f, 55, 32.41f ),
					new( 122, 29.57f, 35, 35.1f ),
					new( 142, 38.86f, 11, 37.02f )
				],

				// The jets come out of the two big round openings low in the transom.
				Nozzles = [new( -232, 32.9f, 18.65f ), new( -232, -32.9f, 18.65f )],
				Intake = new( -185, 0, 1 )
			},

			Mounts =
			[
				// An M60 in the socket at each front corner of the cockpit.
				SideM60( $"{VehicleModels}/drivable/light_seal_support_craft_m60_left.mdl", new( 56.95f, 48.26f, 82 ), 90 ),
				SideM60( $"{VehicleModels}/drivable/light_seal_support_craft_m60_right.mdl", new( 56.95f, -48.26f, 82 ), -90 ),
				// The .50 at the stern, with the feet of its stand on the engine hatches.
				SternBrowning( $"{VehicleModels}/drivable/light_seal_support_craft_m2.mdl", new( -2.2f, 0, 34.4f ) )
			],

			SteeringWheel = new( 44.85f, 0.15f, 67.55f ),
			SteeringColumn = new( 0.85f, 0, -0.53f ),
			SteeringWheelRadius = 12.5f
		},

		MassCenter = new( -108, 0, 30 ),
		Horsepower = 700,
		MaxRpm = 4800,
		Cylinders = 8,
		ShiftRpm = 4800,
		Jets = new() { Engines = 2, Flow = 1.262f, PumpShare = 0.79f, Deflection = 32, Draft = 1.5f },

		TopSpeed = 35,
		ReverseSpeed = 8,
		DragArea = 4,

		// A boat doesn't use these, but they have to be set.
		Gears = [1],
		AxleRatio = 1,
		TyreRadius = 2,
		TurningCircle = 24,
		Braking = 0,

		// The top of the radar, below the aerials.
		Roof = 120,
		IsOpen = true,
		// The driver sits at the wheel, in the middle of the cockpit. Whoever gets up there goes to the open floor behind the seat. There
		// is no room where their feet were, under the dashboard, or next to the guns at the front corners.
		Driver = Seat.On( 24, 0, 45.5f, 26.9f ) with { Exit = new( -22, 0, 27.9f ) },

		Mounts =
		[
			new()
			{
				Name = "Left M60",
				Pitch = new( -15, 45 ),
				Yaw = new( -5, 120 ),
				Gunner = Standing( 31.7f, 48.3f, 26.9f ) with { Exit = new( -32, 14, 27.9f ) },
				ArmLength = 12,
				Floor = new( new Vector3( 26, 17, 26.4f ), new Vector3( 46, 48, 27.4f ) ),
				Main = M60( 1000 )
			},
			new()
			{
				Name = "Right M60",
				Pitch = new( -15, 45 ),
				Yaw = new( -120, 5 ),
				Gunner = Standing( 31.7f, -48.3f, 26.9f ) with { Exit = new( -32, -14, 27.9f ) },
				ArmLength = 12,
				Floor = new( new Vector3( 26, -48, 26.4f ), new Vector3( 46, -17, 27.4f ) ),
				Main = M60( 1000 )
			},
			// Pointing nearer to the bow than this, the gun would fire into the cockpit and the radar.
			new()
			{
				Name = "Stern gun",
				Pitch = new( -20, 60 ),
				Yaw = new( 40, 320 ),
				Gunner = Standing( -193.8f, 0.35f, 74.8f ) with { Exit = new( -130, 30, 75.2f ) },
				ArmLength = 15,
				Floor = new( new Vector3( -191, -48, 74.3f ), new Vector3( -126, 48, 75.3f ) ),
				Main = Browning( 1000 )
			}
		],

		Passengers =
		[
			// On the benches along the sides, facing in, and on the one at the back of the cockpit.
			Seat.On( -30, 41.5f, 51.4f, 26.9f, yaw: -90 ), Seat.On( -30, -41.5f, 51.4f, 26.9f, yaw: 90 ),
			Seat.On( 2, 41.5f, 51.4f, 26.9f, yaw: -90 ), Seat.On( 2, -41.5f, 51.4f, 26.9f, yaw: 90 ),
			Seat.On( -80, 0, 51.4f, 26.9f )
		],

		// The model has no lamps, so these are on the front of the cockpit.
		Headlight = new( 95, 18, 82 ),
		// One of the outer two of the four small openings above the jets.
		Exhaust = new( new( -228.5f, 45, 25.05f ), new( -1, 0, 0 ) )
	};

	/// <summary>
	/// A small coastal freighter, 167 feet long and 48 wide, with its bridge at the bow and its two diesels under the funnels at the stern,
	/// as on the lakes. Its helmsman is on the bridge, behind the windows. Others ride on the edge of the hold.
	/// </summary>
	/// <remarks>
	/// <para>The game only has this ship far off, and nothing says what it was made after.</para>
	/// <para>Estimates, from what a ship of its size and shape had: what it weighs with its hold empty and ballast in (1000 tonnes, which
	/// floats it 5 feet deep), its engines, its 10 knots and how it stops and turns. Such a blunt hull takes about 1000 horsepower for 10
	/// knots.</para>
	/// </remarks>
	static VehicleDefinition CargoShip => new()
	{
		Name = "ship_cargo",
		Title = "Cargo Ship",

		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/cargo_ship.mdl",
			Pieces = Parts( "cargo_ship", [""] ),
			// The deckhouses and bulwarks. They are strips of a texture that has the hull and the deck as well.
			Paint = new( "cargo_ship_tile" ) { Panels = [(new( 0, 0, 1, 0.25f ), 0), (new( 0, 0.44f, 1, 0.5f ), 0)] },
			Yaw = 180,
			// This puts the keel on the ground.
			Offset = new( 0, 0, 176 ),

			Mass = 1000000,
			// The hull is steel, which bullets hardly harm and which takes many rockets.
			Health = 12000,
			BulletDamage = 0.05f,
			Wreck = Charred( "cargo_ship" ),

			Clearance = 0,
			FrontWheel = new( 500, 100, 30 ),
			RearWheel = new( -500, 100, 30 ),
			WheelRadius = 2,
			WheelWidth = 2,

			Hull = new()
			{
				Sections =
				[
					new( -994.4f, 0.5f, 251.7f, 27 ),
					new( -930.4f, 0, 289.2f, 7.9f ),
					new( -866.4f, 0, 290.2f, 7.6f ),
					new( -802.4f, 0, 290.2f, 7.6f ),
					new( -738.4f, 0, 290.2f, 7.6f ),
					new( -674.4f, 0, 290.2f, 7.6f ),
					new( -610.4f, 0, 290.2f, 7.6f ),
					new( -546.4f, 0, 290.2f, 7.6f ),
					new( -482.4f, 0, 290.2f, 7.6f ),
					new( -418.4f, 0, 290.2f, 7.6f ),
					new( -354.4f, 0, 290.2f, 7.6f ),
					new( -290.4f, 0, 290.2f, 7.6f ),
					new( -226.4f, 0, 290.2f, 7.6f ),
					new( -162.4f, 0, 290.2f, 7.6f ),
					new( -98.4f, 0, 290.2f, 7.6f ),
					new( -34.4f, 0, 290.2f, 7.6f ),
					new( 29.6f, 0, 290.2f, 7.6f ),
					new( 93.6f, 0, 290.2f, 7.6f ),
					new( 157.6f, 0, 290.2f, 7.6f ),
					new( 221.6f, 0, 290.2f, 7.6f ),
					new( 285.6f, 0, 290.2f, 7.6f ),
					new( 349.6f, 0, 290.2f, 7.6f ),
					new( 413.6f, 0, 290.2f, 7.6f ),
					new( 477.6f, 0, 290.2f, 7.6f ),
					new( 541.6f, 0, 290.2f, 7.6f ),
					new( 605.6f, 0, 288.9f, 8.1f ),
					new( 669.6f, 0, 284.8f, 9.7f ),
					new( 733.6f, 0, 277.1f, 15.9f ),
					new( 797.6f, 0, 256.1f, 29.5f ),
					new( 861.6f, 0, 211, 58.9f ),
					new( 925.6f, 20.5f, 131.2f, 125.6f )
				],

				// The model has no propellers. This is where they would turn, under the funnels and ahead of the stern.
				Nozzles = [new( -980, 115, 30 ), new( -980, -115, 30 )],
				Intake = new( -900, 0, 1 ),
				Skims = false,
				FormDrag = 0.15f,
				// The keel holds the ship all along its length, against what the rudders push at the stern.
				Keel = true,
				Grip = 0.12f
			},

			// The wheel is on the bridge, which nobody can see into.
			SteeringWheel = new( 780, 0, 315 ),
			SteeringColumn = new( 0.85f, 0, -0.53f ),
			SteeringWheelRadius = 12
		},

		// With the weight here, it floats level.
		MassCenter = new( -87.5f, 0, 110 ),
		Horsepower = 1200,
		MaxRpm = 1500,
		Cylinders = 6,
		IdleRpm = 400,
		ShiftRpm = 1500,
		IsDiesel = true,

		// Propellers move much more water than jets do, and make it only a little faster. The rudders turn only part of that water, and by
		// less than they are turned themselves.
		Jets = new()
		{
			Engines = 2,
			Flow = 25,
			PumpShare = 0.85f,
			Deflection = 25,
			Astern = 0.6f,
			Draft = 5,
			Kind = "Two propellers, with a rudder behind each",
			TurnsWhereItIs = false,
			Stopping = "About one and a half of its lengths",
			Turning = "In about three of its lengths"
		},

		TopSpeed = 11.5f,
		ReverseSpeed = 7,
		DragArea = 60,

		// A boat doesn't use these, but they have to be set.
		Gears = [1],
		AxleRatio = 1,
		TyreRadius = 2,
		TurningCircle = 500,
		Braking = 0,

		// The top of the mast.
		Roof = 590,
		IsDark = true,
		// The helmsman sits behind the middle of the bridge's windows. Whoever leaves goes out onto the walkway in front of the windows.
		Driver = Seat.On( 765, 0, 300, 276 ) with { Periscope = new( 787, 0, 346 ), Exit = new( 802, 0, 274 ) },
		// The passengers sit on the coaming of the hold, facing out over the walkway, two to each of its quarters.
		Passengers =
		[
			.. new[] { -400f, -150, 100, 350 }.SelectMany( x => new[] { Seat.OnRoof( x, 221, 176 ), Seat.OnRoof( x, -221, 176 ) } )
		],

		// The lamp at the top of the mast, which isn't lit.
		Headlight = new( 671.7f, 0, 584.6f ),
		Exhaust = new( new( -630.8f, 115.2f, 520 ), Vector3.Up )
	};

	/// <summary>
	/// An M60 in a socket at the edge of an open boat, on a post with a cradle on top. It points out to its side until somebody takes it,
	/// and goes up and down about the front of its receiver. Its gunner has a hand on its grip and one on top of its stock.
	/// </summary>
	/// <remarks>The game has no such mount, so its parts are those of the swivel under the patrol boat's stern gun, made smaller.</remarks>
	/// <param name="path">Where the finished model is in the mount.</param>
	/// <param name="socket">The place of the socket on the vehicle.</param>
	/// <param name="facing">Which way the gun points until somebody takes it, in degrees to the left of ahead.</param>
	static MountShape SideM60( string path, Vector3 socket, float facing )
	{
		var trunnion = socket + Vector3.Up * 9.8f;
		// The game's model of the M60 points along -y.
		var pivot = new Vector3( 0, -5, 0 );
		Vector3 InModel( Vector3 point ) => trunnion + Rotation.FromYaw( facing + 90 ) * (point - pivot);
		Vector3 Ahead( Vector3 point ) => trunnion + Rotation.FromYaw( 90 ) * (point - pivot);
		// Puts a point of the patrol boat's model at a place, and uses only what lies in a box around that place.
		VehicleShape.Piece Part( Vector3 point, Vector3 scale, Vector3 at, BBox near ) =>
			new( PatrolBoatModel, facing, false, at - Rotation.FromYaw( facing ) * (point * scale), Scale: scale )
			{
				Without = OldBrowningMaterial,
				Only = [near + at]
			};
		return new()
		{
			Path = path,
			Piece = new( "models/weapons/w_m60.mdl", facing + 90, At: InModel( Vector3.Zero ) ),
			Facing = facing,
			Axis = trunnion.WithZ( trunnion.z - 4 ),
			Trunnion = trunnion,
			Muzzle = Ahead( new( 0, -27.6f, 1 ) ),
			Tilting = [BBox.FromPoints( new BBox( new Vector3( -6, -28.5f, -11 ), new Vector3( 7, 17.5f, 5 ) ).Corners.Select( InModel ) )],
			AddedTurning =
			[
				Part( new( 162.8f, 0, 57.05f ), new( 0.55f, 0.55f, 1.15f ), socket,
					new( new Vector3( -1.5f, -1.5f, -0.3f ), new Vector3( 1.5f, 1.5f, 7.8f ) ) ),
				Part( new( 162.6f, 0, 65.35f ), new( 0.5f, 0.42f, 0.5f ), trunnion - Vector3.Up * 1.45f,
					new( new Vector3( -2.6f, -2.6f, -1.1f ), new Vector3( 2.6f, 2.6f, 1.9f ) ) )
			],
			LeftHand = Ahead( new( -0.6f, 9, 1.6f ) ),
			RightHand = Ahead( new( 0, 3.5f, -3.5f ) ),
			Ejector = Ahead( new( -1.5f, 0, 0 ) )
		};
	}

	/// <summary>
	/// The patrol boat's stern gun, with its three legs and its two plates, on another boat. It points back, as it does on the patrol boat.
	/// </summary>
	/// <param name="path">Where the finished model is in the mount.</param>
	/// <param name="move">How far the gun is from its place on the patrol boat.</param>
	static MountShape SternBrowning( string path, Vector3 move )
	{
		var (boat, gun) = (Pbr.Shape, Pbr.Shape.Mounts[1]);
		BBox[] Moved( BBox[] boxes ) => [.. boxes.Select( box => box + move )];
		return gun with
		{
			Path = path,
			Piece = new( PatrolBoatModel, boat.Yaw, At: boat.Offset + move )
			{
				Without = OldBrowningMaterial,
				Only = Moved( [new( new Vector3( -179.5f, -21, 38.5f ), new Vector3( -143.5f, 21, 112.5f ) )] )
			},
			Added = [.. gun.Added.Select( piece => piece with { At = piece.At + move } )],
			Axis = gun.Axis + move,
			Trunnion = gun.Trunnion + move,
			Muzzle = gun.Muzzle + move,
			Tilting = Moved( gun.Tilting ),
			Turning = Moved( gun.Turning ),
			Shields = Moved( gun.Shields ),
			LeftHand = gun.LeftHand + move,
			RightHand = gun.RightHand + move,
			Ejector = gun.Ejector + move
		};
	}

	/// <summary>A place for somebody to stand on a deck, with nothing around them.</summary>
	static Seat Standing( float x, float y, float deck, float yaw = 0 ) =>
		Seat.InHatch( x, y, deck ) with { Yaw = yaw, IsOutside = yaw != 0 };
}
