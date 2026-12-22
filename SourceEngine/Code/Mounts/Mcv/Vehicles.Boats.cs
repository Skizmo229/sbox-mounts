using Source1.Mcv;
using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

/// <summary>What floats.</summary>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>
	/// The river patrol boat that the navy called PBR, the second kind. Its weight with everything aboard (8.9 short tons), its draft of 2 feet, two
	/// diesels of 216 horsepower and 28.5 knots are from the Museum of the American G.I., which has one, and that its two jets moved 10,000 gallons a minute
	/// each from the marker at the one in Hackensack. That it turns in its own length and stops from full speed within a few boat lengths is what everybody
	/// writes about it. The share of the engines' power that the jets make something of, and how far those turn, are what it takes for that.
	/// Its guns, two in the tub and one at the stern, are the same too. How far they go up, down and round, and how many rounds are aboard, are estimates.
	/// The game's is 37 feet long at the waterline's height, where the real one has 32. With the real weight it floats as deep as that one did.
	/// </summary>
	static VehicleDefinition Pbr => new()
	{
		Name = "boat_pbr",
		Title = "PBR Patrol Boat",
		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/us_patrol_boat_river.mdl",
			Pieces = [new( $"{VehicleModels}/us_patrol_boat_river.mdl" ) { Without = OldBrowning }],
			Yaw = 180,
			// Its keel is on the ground.
			Offset = new( 0, 0, 28.65f ),
			Mass = 8074,
			// The game has no health for it. Its hull was only plastic, with some steel round the crew, but it stayed afloat with holes in it.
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
					new( -164, 4.65f, 64, 13.65f ), new( -120, 3.65f, 64, 13.15f ), new( -76, 2.65f, 66, 14.15f ), new( -32, 2.65f, 67, 16.15f ),
					new( 12, 2.15f, 68, 19.15f ), new( 56, 1.65f, 68, 23.65f ), new( 100, 1.15f, 66, 29.65f ), new( 144, 1.15f, 60, 34.65f ),
					new( 180, 4.65f, 53, 41.65f ), new( 204, 14.65f, 42, 51.65f ), new( 224, 32.65f, 31, 61.65f ), new( 242, 53.65f, 17, 67.65f )
				],
				Nozzles = [new( -180, 30.1f, 20.15f ), new( -180, -30.1f, 20.15f )],
				Intake = new( -120, 0, 8.65f )
			},
			Mounts =
			[
				// In the tub, with a plate in front and a rest for the gunner's back.
				new()
				{
					Path = $"{VehicleModels}/drivable/us_patrol_boat_river_tub.mdl",
					Axis = new( 154.5f, 0, 80 ),
					Trunnion = new( 166, 0.1f, 89.2f ),
					Added = [PatrolTubLeft.Tilting(), PatrolTubRight.Tilting()],
					Muzzle = PatrolTubLeft.Muzzle,
					OtherMuzzle = PatrolTubRight.Muzzle,
					Tilting = [new( new Vector3( 140, -34, 87.8f ), new Vector3( 236, 34, 102 ) )],
					Turning = [new( new Vector3( 128, -18.5f, 65 ), new Vector3( 141, 18.5f, 88 ) ), new( new Vector3( 132, -16.5f, 71 ), new Vector3( 178, 16.5f, 77 ) ),
						new( new Vector3( 181, -12, 73 ), new Vector3( 190, 12, 92 ) ), new( new Vector3( 165, -23.5f, 76 ), new Vector3( 182, 23.5f, 91 ) )],
					// The inner grip of each.
					LeftHand = PatrolTubLeft.RightHand,
					RightHand = PatrolTubRight.LeftHand,
					Ejector = PatrolTubRight.Ejector,
					Shields = [new( new Vector3( 181.9f, -11.2f, 73.5f ), new Vector3( 189.3f, 11.2f, 91.9f ) )]
				},
				// On three legs at the stern, behind two plates.
				new()
				{
					Path = $"{VehicleModels}/drivable/us_patrol_boat_river_stern.mdl",
					Facing = 180,
					Axis = PatrolSternAxis,
					Trunnion = new( -162.6f, 0.35f, 94 ),
					Added = [PatrolStern.Tilting( 180, PatrolSternAxis )],
					Muzzle = PatrolStern.Muzzle,
					Tilting = [new( new Vector3( -242.5f, -4.8f, 93.05f ), new Vector3( -147, 4.05f, 104 ) ), new( new Vector3( -171, 2, 100.2f ), new Vector3( -168, 9, 102.5f ) )],
					Turning = [new( new Vector3( -179, -21, 77 ), new Vector3( -158, 21, 112 ) )],
					LeftHand = PatrolStern.LeftHand,
					RightHand = PatrolStern.RightHand,
					Ejector = PatrolStern.Ejector,
					Shields = [new( new Vector3( -154.4f, 3.5f, 77.4f ), new Vector3( -147.4f, 20.5f, 111.8f ) ), new( new Vector3( -154.4f, -20.5f, 77.4f ), new Vector3( -147.4f, -3.5f, 111.8f ) )]
				}
			],
			SteeringWheel = new( 25, 32.8f, 80.2f ),
			SteeringColumn = new( 1, 0, 0 ),
			SteeringWheelRadius = 9.1f
		},
		MassCenter = new( -28, 0, 48.65f ),
		Horsepower = 432,
		MaxRpm = 2800,
		ShiftRpm = 2800,
		IsDiesel = true,
		Jets = new() { Engines = 2, Flow = 1.262f, PumpShare = 0.79f, Deflection = 32, Draft = 2 },
		TopSpeed = 32.8f,
		ReverseSpeed = 8,
		DragArea = 9,
		// It has none of these.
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
			// Further back than that it fires over the cabin.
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
			// It stops before it points at the cabin.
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
			// Behind the two shields on the engine covers.
			Standing( -86, 15, 72.7f, 90 ), Standing( -86, -15, 72.7f, -90 ),
			// On the lockers at the stern.
			Seat.On( -138, 55, 59.4f, 40.7f, yaw: -90 ), Seat.On( -150, -55, 59.4f, 40.7f, yaw: 90 ), Seat.On( -166, 55, 59.4f, 40.7f, yaw: -90 )
		],
		// On the cabin's roof.
		Headlight = new( 50, 16.2f, 143.4f ),
		OtherHeadlight = new( 177, -28, 96 ),
		Exhaust = new( new( -191, 46, 40 ), new( -1, 0, 0.1f ) )
	};

	/// <summary>
	/// A small coastal freighter, 167 feet long and 48 wide, with its bridge at the bow and its two diesels under the funnels at the stern, as on the
	/// lakes. The game only has it far off, and nothing says what it was made after. What it weighs with its hold empty and ballast in (1000 tonnes, which
	/// floats it 5 feet deep), its engines, its 10 knots and how it stops and turns are what a ship of its size and shape had, and are estimates: such a
	/// blunt hull takes about 1000 horsepower for 10 knots.
	/// Its helmsman is on the bridge, behind the windows. Others ride on the edge of the hold.
	/// </summary>
	static VehicleDefinition CargoShip => new()
	{
		Name = "ship_cargo",
		Title = "Cargo Ship",
		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/cargo_ship.mdl",
			Pieces = Parts( "cargo_ship", [""] ),
			// Its deckhouses and bulwarks, which are strips of a texture that has the hull and the deck as well.
			Paint = new( "cargo_ship_tile" ) { Panels = [(new( 0, 0, 1, 0.25f ), 0), (new( 0, 0.44f, 1, 0.5f ), 0)] },
			Yaw = 180,
			// Its keel is on the ground.
			Offset = new( 0, 0, 176 ),
			Mass = 1000000,
			// Steel, which bullets hardly harm and which takes many rockets.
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
					new( -994.4f, 0.5f, 251.7f, 27 ), new( -930.4f, 0, 289.2f, 7.9f ), new( -866.4f, 0, 290.2f, 7.6f ), new( -802.4f, 0, 290.2f, 7.6f ),
					new( -738.4f, 0, 290.2f, 7.6f ), new( -674.4f, 0, 290.2f, 7.6f ), new( -610.4f, 0, 290.2f, 7.6f ), new( -546.4f, 0, 290.2f, 7.6f ),
					new( -482.4f, 0, 290.2f, 7.6f ), new( -418.4f, 0, 290.2f, 7.6f ), new( -354.4f, 0, 290.2f, 7.6f ), new( -290.4f, 0, 290.2f, 7.6f ),
					new( -226.4f, 0, 290.2f, 7.6f ), new( -162.4f, 0, 290.2f, 7.6f ), new( -98.4f, 0, 290.2f, 7.6f ), new( -34.4f, 0, 290.2f, 7.6f ),
					new( 29.6f, 0, 290.2f, 7.6f ), new( 93.6f, 0, 290.2f, 7.6f ), new( 157.6f, 0, 290.2f, 7.6f ), new( 221.6f, 0, 290.2f, 7.6f ),
					new( 285.6f, 0, 290.2f, 7.6f ), new( 349.6f, 0, 290.2f, 7.6f ), new( 413.6f, 0, 290.2f, 7.6f ), new( 477.6f, 0, 290.2f, 7.6f ),
					new( 541.6f, 0, 290.2f, 7.6f ), new( 605.6f, 0, 288.9f, 8.1f ), new( 669.6f, 0, 284.8f, 9.7f ), new( 733.6f, 0, 277.1f, 15.9f ),
					new( 797.6f, 0, 256.1f, 29.5f ), new( 861.6f, 0, 211, 58.9f ), new( 925.6f, 20.5f, 131.2f, 125.6f )
				],
				// The model has no propellers. These are where they would turn, under the funnels and ahead of the stern.
				Nozzles = [new( -980, 115, 30 ), new( -980, -115, 30 )],
				Intake = new( -900, 0, 1 ),
				Skims = false,
				FormDrag = 0.15f,
				// Its keel holds it all along, against what its rudders push at the stern.
				Keel = true,
				Grip = 0.12f
			},
			// On the bridge, which nobody can see into.
			SteeringWheel = new( 780, 0, 315 ),
			SteeringColumn = new( 0.85f, 0, -0.53f ),
			SteeringWheelRadius = 12
		},
		// Where it floats level.
		MassCenter = new( -87.5f, 0, 110 ),
		Horsepower = 1200,
		MaxRpm = 1500,
		ShiftRpm = 1500,
		IsDiesel = true,
		// Propellers move much more water than jets, a little faster. Its rudders turn only part of that, and by less than they are turned.
		Jets = new()
		{
			Engines = 2, Flow = 25, PumpShare = 0.85f, Deflection = 25, Astern = 0.6f, Draft = 5, Kind = "Two propellers, with a rudder behind each", TurnsWhereItIs = false,
			Stopping = "About one and a half of its lengths", Turning = "In about three of its lengths"
		},
		TopSpeed = 11.5f,
		ReverseSpeed = 7,
		DragArea = 60,
		// It has none of these.
		Gears = [1],
		AxleRatio = 1,
		TyreRadius = 2,
		TurningCircle = 500,
		Braking = 0,
		// The top of its mast.
		Roof = 590,
		IsDark = true,
		// Behind the middle of the bridge's windows. Whoever leaves goes out onto the walkway in front of them.
		Driver = Seat.On( 765, 0, 300, 276 ) with { Periscope = new( 787, 0, 346 ), Exit = new( 802, 0, 274 ) },
		// On the coaming of the hold, facing out over the walkway, two to each of its quarters.
		Passengers = [.. new[] { -400f, -150, 100, 350 }.SelectMany( x => new[] { Seat.OnRoof( x, 221, 176 ), Seat.OnRoof( x, -221, 176 ) } )],
		// The lamp at the top of its mast, which isn't lit.
		Headlight = new( 671.7f, 0, 584.6f ),
		Exhaust = new( new( -630.8f, 115.2f, 520 ), Vector3.Up )
	};

	/// <summary>
	/// The light boat that carried a SEAL team, the LSSC. Its weight (5 tons), draft of a foot and a half, two Ford 427 gasoline engines of 350 horsepower
	/// with a Jacuzzi water jet each, its crew of three with six SEALs, and two M60s and a .50 are from Wikipedia and warboats.org. Its speed is given as
	/// over 30 knots. Its jets are of the same make as the PBR's, and are taken to move as much water and make as much of the power, which would take it
	/// faster, so it is held to that. The speed its engines make their power at and where its guns were are estimates: the game's model has none, so these
	/// are the jeep's .50 on its post and the game's M60. The game's is 33 feet long, where the real one has 24, but it is much as long at the waterline, and floats as deep with the real weight.
	/// </summary>
	static VehicleDefinition Lssc => new()
	{
		Name = "boat_lssc",
		Title = "LSSC SEAL Boat",
		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/light_seal_support_craft.mdl",
			Pieces = Parts( "light_seal_support_craft", [""] ),
			Yaw = 90,
			// Its keel is on the ground.
			Offset = new( 0, 0, 23.43f ),
			Mass = 4536,
			// The game has no health for it. Its hull was aluminum, with ceramic armor and nylon round the crew.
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
					new( -222, 0.19f, 61, 19.37f ), new( -190, 0.19f, 65, 20.05f ), new( -158, 0.19f, 67, 19.97f ), new( -126, 0.19f, 75, 18.14f ),
					new( -94, 0.19f, 75, 18.75f ), new( -62, 0.29f, 77, 19.1f ), new( -30, 1.45f, 77, 20.67f ), new( 2, 5.26f, 77, 22.24f ),
					new( 34, 9.27f, 75, 25.11f ), new( 66, 13.4f, 69, 29.18f ), new( 98, 19.45f, 55, 32.41f ), new( 122, 29.57f, 35, 35.1f ),
					new( 142, 38.86f, 11, 37.02f )
				],
				// The two big round openings low in the transom.
				Nozzles = [new( -232, 32.9f, 18.65f ), new( -232, -32.9f, 18.65f )],
				Intake = new( -185, 0, 1 )
			},
			Mounts =
			[
				SideM60( $"{VehicleModels}/drivable/light_seal_support_craft_m60_left.mdl", new( 59, 50.2f, 92 ), 90 ),
				SideM60( $"{VehicleModels}/drivable/light_seal_support_craft_m60_right.mdl", new( 59, -50.2f, 92 ), -90 ),
				// On the deck between the engine hatches.
				JeepBrowning( $"{VehicleModels}/drivable/light_seal_support_craft_m2.mdl", new( -165, 0, 70.9f ), 180 )
			],
			SteeringWheel = new( 44.85f, 0.15f, 67.55f ),
			SteeringColumn = new( 0.85f, 0, -0.53f ),
			SteeringWheelRadius = 12.5f
		},
		MassCenter = new( -108, 0, 30 ),
		Horsepower = 700,
		MaxRpm = 4800,
		ShiftRpm = 4800,
		Jets = new() { Engines = 2, Flow = 1.262f, PumpShare = 0.79f, Deflection = 32, Draft = 1.5f },
		TopSpeed = 35,
		ReverseSpeed = 8,
		DragArea = 4,
		// It has none of these.
		Gears = [1],
		AxleRatio = 1,
		TyreRadius = 2,
		TurningCircle = 24,
		Braking = 0,
		// Its radar, below its aerials.
		Roof = 120,
		IsOpen = true,
		// On the seat at the wheel, in the middle of the cockpit. Whoever gets up there goes to the open floor behind it, as there is no room
		// where their feet were, under the dashboard, or next to the guns at its front corners.
		Driver = Seat.On( 24, 0, 45.5f, 26.9f ) with { Exit = new( -22, 0, 27.9f ) },
		Mounts =
		[
			new()
			{
				Name = "Left M60",
				Pitch = new( -15, 45 ),
				Yaw = new( -5, 120 ),
				Gunner = Standing( 33.7f, 50.2f, 26.9f ) with { Exit = new( -32, 14, 27.9f ) },
				ArmLength = 12,
				Floor = new( new Vector3( 28, 17, 26.4f ), new Vector3( 48, 50, 27.4f ) ),
				Main = M60( 1000 )
			},
			new()
			{
				Name = "Right M60",
				Pitch = new( -15, 45 ),
				Yaw = new( -120, 5 ),
				Gunner = Standing( 33.7f, -50.2f, 26.9f ) with { Exit = new( -32, -14, 27.9f ) },
				ArmLength = 12,
				Floor = new( new Vector3( 28, -50, 26.4f ), new Vector3( 48, -17, 27.4f ) ),
				Main = M60( 1000 )
			},
			// Nearer the bow than that, it would fire into the cockpit and the radar.
			new()
			{
				Name = "Stern gun",
				Pitch = new( -20, 60 ),
				Yaw = new( 40, 320 ),
				Gunner = Standing( -201.2f, 0, 72.3f ) with { Exit = new( -130, 30, 75.2f ) },
				ArmLength = 15,
				Floor = new( new Vector3( -222, -60, 71.8f ), new Vector3( -104, 60, 72.8f ) ),
				Main = Browning( 1000 )
			}
		],
		Passengers =
		[
			// On the benches along its sides, facing in, and the one at the back of the cockpit.
			Seat.On( -30, 41.5f, 51.4f, 26.9f, yaw: -90 ), Seat.On( -30, -41.5f, 51.4f, 26.9f, yaw: 90 ),
			Seat.On( 2, 41.5f, 51.4f, 26.9f, yaw: -90 ), Seat.On( 2, -41.5f, 51.4f, 26.9f, yaw: 90 ),
			Seat.On( -80, 0, 51.4f, 26.9f )
		],
		// The model has no lamps, so these are on the front of the cockpit.
		Headlight = new( 95, 18, 82 ),
		// The outer two of the four small openings above the jets.
		Exhaust = new( new( -228.5f, 45, 25.05f ), new( -1, 0, 0 ) )
	};

	/// <summary>
	/// A wooden river boat with a roof of woven bamboo over its middle, as the Viet Cong moved troops and supplies in through the delta. Nothing in the
	/// game makes it go, so it is rowed as many were: by one who stands at the stern and faces ahead, pushing two crossed oars. No figures for these
	/// boats were found. Its power is what a rower keeps up, its speed what that makes of a heavy hull this long, and its weight that of its planks and
	/// load. The model is 37 ft long and 8 ft wide.
	/// </summary>
	static VehicleDefinition Sampan => new()
	{
		Name = "boat_sampan",
		Title = "Sampan",
		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/vietnam_wood_boat.mdl",
			// Pins on the posts at the ends of the pole across the stern, which the oars rest on.
			Pieces = [.. Parts( "vietnam_wood_boat", [""] ), Thole( 35.9f ), Thole( -35.9f )],
			// Its higher end, with the post, is the bow. The lower and wider one is the stern.
			Offset = new( 0, 0, SampanKeel ),
			Mass = 1100,
			// Bullets go through its planks.
			Health = 600,
			BulletDamage = 1,
			Wreck = Charred( "vietnam_wood_boat" ),
			Clearance = 0,
			FrontWheel = new( 60, 20, 30 ),
			RearWheel = new( -60, 20, 30 ),
			WheelRadius = 2,
			WheelWidth = 2,
			Hull = new()
			{
				Sections =
				[
					new( -192, 18.9f, 7, 23 ), new( -160, 5.7f, 29, 23.3f ), new( -128, 1.9f, 39, 27 ), new( -96, 0.7f, 39, 25.3f ), new( -64, 0.7f, 39, 24.8f ),
					new( -32, 0.7f, 37, 22 ), new( 0, 0.6f, 37, 21.5f ), new( 32, 0.6f, 37, 21.4f ), new( 64, 0.9f, 39, 25.4f ), new( 96, 1.7f, 39, 26.8f ),
					new( 128, 3.2f, 37, 27.9f ), new( 160, 6.1f, 29, 24.8f ), new( 192, 10.9f, 17, 22.2f ), new( 224, 23.8f, 3, 25.6f )
				],
				Nozzles = [],
				Intake = Vector3.Zero,
				// Long and slim, with a round bottom and no keel.
				Skims = false,
				Grip = 0.4f
			},
			Oars = new()
			{
				Path = $"{VehicleModels}/drivable/vietnam_wood_boat_oar.mdl",
				// The pole along the top of the roof, and a plank of the deck at the stern. These boxes fit them closely, as the oar is laid out by them.
				Shaft = new BBox( new Vector3( -51.25f, -0.87f, 88.3f ), new Vector3( 104.75f, 1.53f, 90.83f ) ),
				Blade = new BBox( new Vector3( -189.41f, -24.705f, 35.695f ), new Vector3( -151.81f, -16.46f, 36.468f ) ),
				Thole = new( -173.5f, 35.9f, 53 ),
				Handle = new( -170.5f, -7.5f, 86 ),
				Apart = new( -5, 0, -2 )
			},
			// Nothing turns. This is in the air between the hands.
			SteeringWheel = new( -176, 0, 80 ),
			SteeringColumn = new( 1, 0, 0 ),
			SteeringWheelRadius = 0.5f
		},
		MassCenter = new( -5, 0, 24 ),
		Horsepower = 0.2f,
		MaxRpm = 30,
		ShiftRpm = 30,
		Oars = new() { Watts = 150, StrokeRate = 30, Sweep = 10, Lift = 15, Draft = 1 },
		// What one rower makes of this hull. Pushing the oars, backwards, they make a third of that.
		TopSpeed = 3,
		ReverseSpeed = 1,
		// Mostly its roof.
		DragArea = 3,
		Gears = [1],
		AxleRatio = 1,
		TyreRadius = 2,
		TurningCircle = 0,
		Braking = 0,
		Roof = 91,
		IsOpen = true,
		IsDark = true,
		// On the deck at the stern, just behind the pole across it, which is as low as their shins.
		Driver = Standing( -182, 0, 36.46f ),
		Passengers =
		[
			// On the floor under the roof and behind it, their backs to the sides.
			Seat.OnFloor( -25, 28, 19.9f, -90 ), Seat.OnFloor( -25, -28, 19.9f, 90 ), Seat.OnFloor( 25, 28, 19.9f, -90 ), Seat.OnFloor( 25, -28, 19.9f, 90 ),
			Seat.OnFloor( 75, 28, 19.9f, -90 ), Seat.OnFloor( 75, -28, 19.9f, 90 ), Seat.OnFloor( -100, 28, 19.9f, -90 ), Seat.OnFloor( -100, -28, 19.9f, 90 ),
			// On the edge of the deck at the bow, facing back.
			Seat.On( 162, 0, 32.2f, 19.9f, yaw: 180 )
		],
		Headlight = new( 200, 0, 40 )
	};

	/// <summary>
	/// The same boat with a long-tail motor on a post at its stern, as the Mekong's boats came to have: an engine that swings round to steer, with its
	/// propeller on a long shaft out behind, just under the surface ([long-tail boat](https://en.wikipedia.org/wiki/Long-tail_boat)). Those were built from
	/// whatever engine there was. The game has none for a boat, so this one is a moped's, made bigger, with a fan's blades for the propeller. Its 7 hp is
	/// what small long-tail motors have, and its speed what that makes of this hull.
	/// </summary>
	static VehicleDefinition LongTailSampan => Sampan with
	{
		Name = "boat_sampan_longtail",
		Title = "Sampan (long-tail)",
		Shape = Sampan.Shape with
		{
			Path = $"{VehicleModels}/drivable/vietnam_wood_boat_longtail.mdl",
			Pieces =
			[
				.. Parts( "vietnam_wood_boat", [""] ),
				Kit( "models/props_mekong/wood_beam_128.mdl", Vector3.Zero, new Vector3( 0.6f, 0.6f, 0.27755f ), default, new( -184, 0, 0.5f ) ),
				// Its cap toward the motor, which draws from it.
				Kit( "models/props_industrial/jerrycan_1.mdl", new( 0, 0.042f, -15.009f ), Vector3.One, new( 0, -90, 0 ), new( -150, 24, 0.5f ) ) with { Solid = false }
			],
			Mass = 1180,
			Hull = Sampan.Shape.Hull with { Nozzles = [LongTailHub], Intake = LongTailHub },
			Oars = null,
			Motor = new()
			{
				Path = $"{VehicleModels}/drivable/vietnam_wood_boat_longtail_motor.mdl",
				PropellerPath = $"{VehicleModels}/drivable/vietnam_wood_boat_longtail_propeller.mdl",
				// The engine with its crankshaft out the back, the shaft from that at 25 degrees down, the tiller and its grip, and the plate that they turn on.
				Pieces =
				[
					Kit( "models/props_industrial/workshop_moped_engine.mdl", new( -4.25f, 3.3f, -2.25f ), 1.6f, new( 0, 90, -25 ), new( -186, 0, 42 ) ),
					Kit( "models/props_vehicles/workshop_vehicle_parts_06.mdl", new( -24.544f, 0.078f, 1.305f ), new Vector3( 2.62295f, 0.7f, 0.7f ), new( 25, 180, 0 ), new( -187.813f, 0, 41.155f ) ),
					Kit( "models/props_mekong/wood_beam_128.mdl", Vector3.Zero, new Vector3( 0.28f, 0.28f, 0.328125f ), new( 0, 90, 65 ), new( -176.429f, 0, 46.463f ) ),
					Kit( "models/props_mekong/wood_beam_128.mdl", new( 0, 0, 64 ), new Vector3( 0.25f, 0.25f, 0.109375f ), new( 0, 0, -90 ), new( -139.271f, 0, 63.79f ) ),
					Kit( "models/props_vehicles/workshop_vehicle_parts_09.mdl", new( 0, 0, 12.711f ), 0.22f, default, new( -184, 0, 38.781f ) )
				],
				Propeller = Kit( "models/props_interior/table_rotating_fan.mdl", new( -0.15f, 1, 5.05f ), 0.95f, new( 0, 90, -25 ), new( -302.007f, 0, -12.095f ), "Bone001" ),
				Pivot = new( -184, 0, 38.781f + SampanKeel ),
				Hub = LongTailHub,
				Shaft = new( -0.9063f, 0, -0.4226f ),
				LeftHand = new( -139.27f, 5, 63.79f + SampanKeel ),
				RightHand = new( -139.27f, -5, 63.79f + SampanKeel ),
				// From under the back of the cylinder, where a carburettor would be, to the can's cap. Black rubber, 3/4 in across.
				Fuel = new( new( -181.32f, 9.23f, 50.7f + SampanKeel ), new( -0.27f, -0.769f, 0.579f ), new( -156.39f, 22.46f, 27.87f + SampanKeel ), new( -0.447f, 0, 0.894f ),
					42, 0.75f, new Color( 0.05f, 0.05f, 0.048f ) )
			}
		},
		MassCenter = new( -12, 0, 25 ),
		Horsepower = 7,
		MaxRpm = 3600,
		ShiftRpm = 3600,
		Oars = null,
		// It has no gear for going astern. Swung across, the propeller still pulls it back a little.
		Jets = new()
		{
			Engines = 1, Flow = 0.3f, PumpShare = 0.6f, Deflection = 30, Draft = 1, Astern = 0.3f, TurnsWhereItIs = false,
			Kind = "A propeller on a long shaft, swung round to steer", Stopping = "A few boat lengths", Turning = "In about one and a half of its lengths"
		},
		// What its 7 hp makes of this heavy hull.
		TopSpeed = 6.5f,
		ReverseSpeed = 2,
		// Beside the tiller, on the deck at the stern, where they walk it round.
		Driver = Standing( -156, -12, 36.46f ),
		// The port on the front of the engine's cylinder, which stands out to the left of the post.
		Exhaust = new( new( -182.15f, 16.43f, 47.41f + SampanKeel ), new( 0.283f, 0.779f, -0.56f ) )
	};

	/// <summary>The patrol boat's guns, made as big as the ones that it had, which its mounts are made for.</summary>
	static PlacedGun PatrolTubLeft => Browning50.On( 166, 13.4f, 87.9f, 1.15f );
	static PlacedGun PatrolTubRight => Browning50.On( 166, -13.2f, 87.9f, 1.15f );
	/// <summary>Far enough back for its ammunition box to be clear of the shields.</summary>
	static PlacedGun PatrolStern => Browning50.On( -160.6f, 0.35f, 92.9f, 1.15f );
	static readonly Vector3 PatrolSternAxis = new( -162.8f, 0, 86 );

	/// <summary>How far below the middle of the sampan's model its keel is.</summary>
	const float SampanKeel = 18.66f;
	static readonly Vector3 LongTailHub = new( -302.007f, 0, -12.095f + SampanKeel );

	/// <summary>A pin for an oar to rest on, standing on the post at the end of the pole across the sampan's stern.</summary>
	static VehicleShape.Piece Thole( float y ) =>
		Kit( "models/props_mekong/wood_beam_128.mdl", Vector3.Zero, new Vector3( 0.25f, 0.25f, 6 / 128f ), default, new( -173.5f, y, 45.8f - SampanKeel ) ) with { Solid = false };

	/// <summary>
	/// A model from elsewhere in the game, as it is put on the sampan's model: that point of it is at that place there, and it is turned and made that
	/// much bigger along each of its axes about that point. Places are in the sampan's own model, whose keel is below its middle.
	/// </summary>
	static VehicleShape.Piece Kit( string path, Vector3 point, Vector3 scale, Angles turn, Vector3 at, string bone = null ) =>
		new( path, At: at + Vector3.Up * SampanKeel - turn.ToRotation() * (point * scale), Turn: turn, Scale: scale, Bones: bone is null ? null : [bone] );

	static VehicleShape.Piece Kit( string path, Vector3 point, float scale, Angles turn, Vector3 at, string bone = null ) => Kit( path, point, Vector3.One * scale, turn, at, bone );

	/// <summary>
	/// An M60 on a socket at the edge of an open boat, in the fork of a .50 and still on its legs, pointing out to that side until somebody takes it. It goes
	/// up and down about the front of its receiver, 9 inches above the socket. Its gunner has a hand on its grip and one on top of its stock.
	/// </summary>
	static MountShape SideM60( string path, Vector3 trunnion, float facing )
	{
		// The game's model of it points along -y.
		var pivot = new Vector3( 0, -5, 0 );
		Vector3 InModel( Vector3 point ) => trunnion + Rotation.FromYaw( facing + 90 ) * (point - pivot);
		Vector3 Ahead( Vector3 point ) => trunnion + Rotation.FromYaw( 90 ) * (point - pivot);
		return new()
		{
			Path = path,
			Piece = new( "models/weapons/w_m60.mdl", facing + 90, At: InModel( Vector3.Zero ) ),
			Facing = facing,
			Axis = trunnion.WithZ( trunnion.z - 4 ),
			Trunnion = trunnion,
			Muzzle = Ahead( new( 0, -27.6f, 1 ) ),
			Tilting = [BBox.FromPoints( new BBox( new Vector3( -6, -28.5f, -11 ), new Vector3( 7, 17.5f, 5 ) ).Corners.Select( InModel ) )],
			AddedTurning = [Browning50.On( trunnion.x, trunnion.y, trunnion.z - 8.8f ).Turning( facing, trunnion )],
			LeftHand = Ahead( new( -0.6f, 9, 1.6f ) ),
			RightHand = Ahead( new( 0, 3.5f, -3.5f ) ),
			Ejector = Ahead( new( -1.5f, 0, 0 ) )
		};
	}

	/// <summary>
	/// The jeep's .50 on its post, with the foot of that there on another vehicle, and pointing that way until somebody takes it. Its own numbers say where
	/// everything is on the jeep, whose floor the post stands on.
	/// </summary>
	static MountShape JeepBrowning( string path, Vector3 foot, float facing )
	{
		const float Bed = 29.3f;
		var (jeep, gun) = (M38Browning.Shape, M38Browning.Shape.Mounts[0]);
		var move = foot - gun.Axis.WithZ( Bed );
		Vector3 Ahead( Vector3 point ) => point + move;
		Vector3 InModel( Vector3 point ) => foot + Rotation.FromYaw( facing ) * (point + move - foot);
		BBox Box( BBox box ) => BBox.FromPoints( box.Corners.Select( InModel ) );
		VehicleShape.Piece Moved( VehicleShape.Piece piece ) => piece with { Yaw = piece.Yaw + facing, At = InModel( piece.At ?? jeep.Offset ) };
		return gun with
		{
			Path = path,
			Piece = gun.Piece is { } piece ? Moved( piece with { Yaw = jeep.Yaw + piece.Yaw } ) : null,
			Added = [.. gun.Added.Select( Moved )],
			AddedTurning = [.. gun.AddedTurning.Select( Moved )],
			Facing = facing,
			Axis = Ahead( gun.Axis ),
			Trunnion = Ahead( gun.Trunnion ),
			Muzzle = Ahead( gun.Muzzle ),
			Tilting = [.. gun.Tilting.Select( Box )],
			Turning = [.. gun.Turning.Select( Box )],
			Strut = Box( gun.Strut ),
			LeftHand = Ahead( gun.LeftHand ),
			RightHand = Ahead( gun.RightHand ),
			Ejector = Ahead( gun.Ejector )
		};
	}

	/// <summary>The M60, with the damage and rate of fire that the game has for it, from belts of the 100 rounds that it has. How long one takes is an estimate.</summary>
	static VehicleDefinition.Gun M60( int rounds ) => new( "M60 machine gun", "Weapon_M60.Single", "vietnam_muzzleflash_machinegun_type4_tp" )
	{
		Casings = "vietnam_weaponeffect_shelleject_side_mg_m60", Capacity = rounds, Load = 100, LoadTime = 5, FireRate = 10, Damage = 45, Spread = 0.004f, Kick = 20
	};

	/// <summary>On their feet on a deck, with nothing around them.</summary>
	static Seat Standing( float x, float y, float deck, float yaw = 0 ) => Seat.InHatch( x, y, deck ) with { Yaw = yaw, IsOutside = yaw != 0 };
}
