using System;
using Source1.Mcv;
using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

/// <summary>
/// What the mount has for whoever makes the game's aircraft fly, such as a workshop addon. An addon finds these by their paths, so those should stay as they are:
/// the models under models/props_vehicles/flyable, what they come apart into under its parts, and guns to put in a door as prefabs, which bring a gunner's seat with them. Neither is in the spawn menu.
/// </summary>
public sealed partial class MilitaryConflictVietnam
{
	const string Flyable = $"{VehicleModels}/flyable";

	/// <summary>The UH-1, which the game's files call a UH-2, with its doors open. Its blades are as long as the real one's.</summary>
	static AircraftShape Huey => new()
	{
		Whole = Airframe( $"{Flyable}/uh1.mdl", 90, 0.56f, 2365, new VehicleShape.Piece( $"{VehicleModels}/military_helicopter_uh2_base_open.mdl" ) ),
		Rotors =
		[
			new( "rotor_main", new( 52.7f, 0, 167 ),
				// The blades and the bar over them, the mast, and the links down to the plate that tilts them.
				new( new Vector3( -241.2f, -62, 132.85f ), new Vector3( 347, 62, 177 ) ), new( new Vector3( 49.5f, -3.4f, 99 ), new Vector3( 56, 3.4f, 175 ) ),
				new( new Vector3( 44, -10, 121.2f ), new Vector3( 61.1f, 10, 177 ) ) ),
			new( "rotor_tail", new( -292.9f, 15.8f, 148.6f ), new BBox( new Vector3( -346, 12.7f, 129 ), new Vector3( -240, 20.1f, 168 ) ) )
		],
		Parts = [Hub( "rotor_main", 52.7f, 0, 35, 70 ), Blade( 1, 52.7f, -100, 400, 100 ), Blade( 2, -300, -100, 52.7f, 100 ), new( "tail_rotor", "rotor_tail" ), .. Skids( -40, 24, 180, 70, 14 ),
			Side( "stab_l", -240, 14, 55, -160, 80, 90 ), Side( "stab_r", -240, -80, 55, -160, -14, 90 ), Side( "tail", -400, -30, 40, -230, 30, 175 ), Side( "boom", -230, -30, 20, -88, 30, 100 )]
	};

	/// <summary>A wheel's bone and all that is in the space of it, given by its middle, how big it is and how wide.</summary>
	static AircraftShape.Rotor Wheel( string bone, float x, float y, float z, float radius, float width ) =>
		new( bone, new( x, y, z ), new BBox( new Vector3( x - radius - 0.4f, y - width, z - radius - 0.4f ), new Vector3( x + radius + 0.4f, y + width, z + radius + 0.4f ) ) );
	/// <summary>Parts that it comes apart into: the middle of a rotor, its blades, both skids, and what is in one space.</summary>
	static AircraftShape.Part Hub( string bone, float x, float y, float along, float across ) => new( bone == "rotor_front" ? "hub_front" : "hub", bone, Box( x - along, y - across, 0, x + along, y + across, 300 ) );
	static AircraftShape.Part Blade( int number, float x1, float y1, float x2, float y2, string bone = "rotor_main" ) => new( $"blade_{number}", bone, Box( x1, y1, 0, x2, y2, 300 ) );
	static AircraftShape.Part[] Skids( float back, float inner, float front, float outer, float top ) => [Side( "skid_l", back, inner, -2, front, outer, top ), Side( "skid_r", back, -outer, -2, front, -inner, top )];
	static AircraftShape.Part Side( string name, float x1, float y1, float z1, float x2, float y2, float z2 ) => new( name, null, Box( x1, y1, z1, x2, y2, z2 ) );
	static BBox Box( float x1, float y1, float z1, float x2, float y2, float z2 ) => new( new Vector3( x1, y1, z1 ), new Vector3( x2, y2, z2 ) );

	const string Aircraft = $"{VehicleModels}/military_aircraft_a-1", CobraModel = $"{VehicleModels}/military_helicopter_ah1_cobra.mdl", PhantomModel = $"{VehicleModels}/plane_f4_phantom_ground.mdl";

	/// <summary>The two miniguns under the nose of the Cobra, which are a part of their own here.</summary>
	static readonly BBox[] ChinGuns = [Box( 147, 6.5f, 17.5f, 183, 12.5f, 33.6f ), Box( 147, -12.5f, 17.5f, 183, -6.5f, 33.6f )];

	/// <summary>The AH-1G. Its model is about a tenth bigger than the real one.</summary>
	static AircraftShape Cobra => new()
	{
		Whole = Airframe( $"{Flyable}/ah1.mdl", -90, 0, 2635, new( CobraModel ), Glass( "military_helicopter_ah1_cobra_glass" ) ) with { Omitted = ChinGuns },
		Rotors =
		[
			new( "rotor_main", new( 0, 0, 158 ), Box( -292, -22.5f, 132.5f, 292, 22.5f, 168 ) ),
			new( "rotor_tail", new( -364.6f, -18.7f, 123.1f ), Box( -414, -24, 81, -315, -16.9f, 166 ) )
		],
		Parts = [Hub( "rotor_main", 0, 0, 40, 40 ), Blade( 1, 0, -100, 400, 100 ), Blade( 2, -400, -100, 0, 100 ), new( "tail_rotor", "rotor_tail" ), .. Skids( -60, 22, 110, 60, 14 ),
			Side( "wing_l", -70, 25, 14, 60, 90, 74 ), Side( "wing_r", -70, -90, 14, 60, -25, 74 ), Side( "stab_l", -265, 10, 35, -200, 60, 60 ), Side( "stab_r", -265, -60, 35, -200, -10, 60 ),
			Side( "tail", -450, -40, 20, -300, 40, 170 ), Side( "boom", -300, -40, 15, -90, 40, 105 )]
	};

	/// <summary>The OH-6A.</summary>
	static AircraftShape Cayuse => new()
	{
		Whole = Airframe( $"{Flyable}/oh6.mdl", -90, 1.65f, 557, new( $"{VehicleModels}/military_helicopter_oh6_base.mdl" ), Glass( "military_helicopter_oh6_glass" ) ),
		Rotors =
		[
			new( "rotor_main", new( 0, 0.2f, 110.8f ), Box( -179, -179, 108.2f, 179, 179, 116.2f ), Box( -12, -12, 99.4f, 12, 12, 116.2f ) ),
			new( "rotor_tail", new( -209.25f, 13, 69.2f ), Box( -238, 8.3f, 46, -180, 16.2f, 92 ) )
		],
		Parts = [Hub( "rotor_main", 0, 0, 16, 16 ), Blade( 1, 16, -45, 190, 45 ), Blade( 2, -45, -190, 45, -16 ), Blade( 3, -190, -45, -16, 45 ), Blade( 4, -45, 16, 45, 190 ), new( "tail_rotor", "rotor_tail" ),
			.. Skids( -70, 24, 95, 50, 14 ), Side( "tail", -260, -80, 25, -188, 40, 135 ), Side( "boom", -188, -30, 25, -80, 30, 105 )]
	};

	/// <summary>The CH-47. Its file has its middle four inches to the left. Its rotors lean ahead, the front one further.</summary>
	static AircraftShape Chinook => new()
	{
		Whole = Airframe( $"{Flyable}/ch47.mdl", 0, 0.66f, 9000, new( $"{VehicleModels}/military_helicopter_ch47_base.mdl" ), Glass( "military_helicopter_ch47_glass" ) ) with { Offset = new( 0, -4.1f, 0.66f ) },
		Rotors =
		[
			new( "rotor_front", new( 306.65f, 0, 168 ), Box( 270, -62, 160, 345, 62, 184.5f ), Box( 323, -309, 135.5f, 496, -31, 176 ), Box( 323, 31, 135.5f, 496, 309, 176 ), Box( -36, -15, 175.5f, 270, 23, 209.5f ) ),
			new( "rotor_rear", new( -141.1f, 0, 204.5f ), Box( -192, -62, 197, -100, 62, 217.5f ), Box( -127, -309, 187, 51, -31, 212 ), Box( -127, 31, 187, 51, 309, 212 ), Box( -486, -15, 208, -180, 23, 217.5f ) ),
			Wheel( "wheel_fl", 161, 57.9f, 13.8f, 13.5f, 9.5f ), Wheel( "wheel_fr", 161, -58.1f, 13.8f, 13.5f, 9.5f ),
			Wheel( "wheel_rl", -96.2f, 56.3f, 13.5f, 13.5f, 6 ), Wheel( "wheel_rr", -96.2f, -56.5f, 13.5f, 13.5f, 6 )
		],
		Parts = [Hub( "rotor_front", 306.65f, 0, 45, 45 ), Blade( 1, 300, 10, 520, 320, "rotor_front" ), Blade( 2, 300, -320, 520, -10, "rotor_front" ), Blade( 3, -60, -100, 300, 100, "rotor_front" ),
			new( "hub_rear", "rotor_rear", Box( -190, -45, 0, -96, 45, 300 ) ), Blade( 4, -141, 10, 80, 320, "rotor_rear" ), Blade( 5, -141, -320, 80, -10, "rotor_rear" ), Blade( 6, -520, -100, -141, 100, "rotor_rear" ),
			new( "gear_fl", "wheel_fl" ), new( "gear_fr", "wheel_fr" ), new( "gear_rl", "wheel_rl" ), new( "gear_rr", "wheel_rr" ),
			Side( "pylon", -300, -80, 116, -36, 80, 215 ), Side( "rear", -300, -90, 0, 60, 90, 215 )]
	};

	/// <summary>The Mi-4. Unlike those of the American ones, its rotor turns clockwise.</summary>
	static AircraftShape Mi4 => new()
	{
		Whole = Airframe( $"{Flyable}/mi4.mdl", 0, 0.09f, 5100, new( $"{VehicleModels}/military_helicopter_mi4_base.mdl" ), Glass( "military_helicopter_mi4_glass" ) ) with { Omitted = [GondolaGun] },
		Rotors =
		[
			new( "rotor_main", new( 57.3f, -0.2f, 171 ), Box( 18, -40, 156.8f, 98, 40, 186 ), Box( 121, -80, 136, 489, 10, 171.5f ), Box( -23, -432, 157, 67, -63, 175 ), Box( -374, -10, 171, -6, 80, 181.5f ), Box( 48, 63, 151, 137, 432, 174 ) ),
			new( "rotor_tail", new( -427.5f, -32.6f, 167.3f ), Box( -492, -38.4f, 96, -411, -29.3f, 204 ) ),
			Wheel( "wheel_fl", 177.2f, 28, 7.85f, 7.85f, 3.6f ), Wheel( "wheel_fr", 177.2f, -28, 7.85f, 7.85f, 3.6f ),
			Wheel( "wheel_rl", 25, 74.6f, 13.7f, 13.6f, 5.5f ), Wheel( "wheel_rr", 25, -74.6f, 13.7f, 13.6f, 5.5f )
		],
		Parts = [Hub( "rotor_main", 57.3f, 0, 42, 42 ), Blade( 1, 99, -100, 520, 60 ), Blade( 2, -60, -460, 99, -42 ), Blade( 3, -400, -60, 15, 100 ), Blade( 4, 15, 42, 180, 460 ), new( "tail_rotor", "rotor_tail" ),
			new( "wheel_fl", "wheel_fl" ), new( "wheel_fr", "wheel_fr" ), new( "gear_l", "wheel_rl" ), new( "gear_r", "wheel_rr" ), Side( "strut_l", -10, 47, 0, 80, 90, 80 ), Side( "strut_r", -10, -90, 0, 80, -47, 80 ),
			Side( "tail", -460, -40, 55, -372, 40, 215 ), Side( "boom", -380, -50, 60, -110, 50, 215 )]
	};
	static BBox GondolaGun => Box( 157.5f, -1.2f, 25.5f, 193, 1.2f, 30 );

	/// <summary>The A-1H, at three quarters of its real size.</summary>
	static AircraftShape Skyraider => new()
	{
		Whole = Airframe( $"{Flyable}/a1.mdl", 180, 0.39f, 5429, new( $"{Aircraft}_open2.mdl" ), Glass( "military_aircraft_a-1_glass" ) ),
		Rotors =
		[
			new( "prop", new( 121.5f, 0, 88.2f ), Box( 115.8f, -45.5f, 43.6f, 136.2f, 45.5f, 132.6f ) ),
			Wheel( "wheel_l", 63.3f, 63.2f, 11.15f, 11.1f, 5.5f ), Wheel( "wheel_r", 63.3f, -63.2f, 11.15f, 11.1f, 5.5f ), Wheel( "wheel_tail", -118.9f, 0, 3.97f, 3.5f, 2 )
		],
		Parts = [new( "prop", "prop" ), new( "gear_l", "wheel_l" ), new( "gear_r", "wheel_r" ), new( "wheel_tail", "wheel_tail" ), Side( "nose", 70, -28, 45, 140, 28, 140 ),
			Side( "wing_outer_l", -60, 85, 20, 90, 240, 110 ), Side( "wing_outer_r", -60, -240, 20, 90, -85, 110 ), Side( "wing_l", -60, 24, 0, 110, 85, 100 ), Side( "wing_r", -60, -85, 0, 110, -24, 100 ),
			Side( "stab_l", -215, 15, 35, -130, 100, 62 ), Side( "stab_r", -215, -100, 35, -130, -15, 62 ), Side( "tail", -230, -20, 0, -140, 20, 120 ), Side( "boom", -140, -30, 0, -75, 30, 125 )]
	};

	/// <summary>The F-4, somewhat smaller than the real one.</summary>
	static AircraftShape Phantom => new()
	{
		Whole = Airframe( $"{Flyable}/f4.mdl", 0, 0.47f, 13757, new VehicleShape.Piece( PhantomModel ) ),
		Rotors =
		[
			Wheel( "wheel_l", -122.8f, 97.8f, 14.2f, 14.1f, 5.2f ), Wheel( "wheel_r", -122.8f, -97.8f, 14.2f, 14.1f, 5.2f ),
			new( "wheel_nose", new( 147.4f, 0, 8.6f ), Box( 138.8f, -8.5f, 0, 156, -1.7f, 17.1f ), Box( 138.8f, 1.7f, 0, 156, 8.5f, 17.1f ) )
		],
		Parts = [new( "wheel_l", "wheel_l" ), new( "wheel_r", "wheel_r" ), new( "gear_nose", "wheel_nose" ), Side( "nose", 150, -40, 30, 270, 40, 110 ),
			Side( "wing_outer_l", -300, 142, 10, 60, 230, 85 ), Side( "wing_outer_r", -300, -230, 10, 60, -142, 85 ), Side( "wing_l", -262, 47, 0, 60, 142, 80 ), Side( "wing_r", -262, -142, 0, 60, -47, 80 ),
			Side( "stab_l", -430, 20, 60, -315, 100, 96 ), Side( "stab_r", -430, -100, 60, -315, -20, 96 ), Side( "fin", -430, -6, 122, -235, 6, 200 ), Side( "aft", -430, -60, 0, -175, 60, 200 )]
	};

	/// <summary>The C-123.</summary>
	static AircraftShape Provider => new()
	{
		Whole = Airframe( $"{Flyable}/c123.mdl", 180, 0, 16042, new( $"{VehicleModels}/plane_c123b.mdl" ), Glass( "plane_c123b_glass" ) ),
		Rotors =
		[
			new( "prop_l", new( 112.5f, 192.5f, 134.4f ), Box( 107, 100, 42, 128.6f, 285, 227 ) ), new( "prop_r", new( 112.5f, -192.5f, 134.4f ), Box( 107, -285, 42, 128.6f, -100, 227 ) ),
			Wheel( "wheel_l", -78.5f, 70.5f, 18.3f, 18.3f, 7.5f ), Wheel( "wheel_r", -78.5f, -70.5f, 18.3f, 18.3f, 7.5f ),
			new( "wheel_nose", new( 215.6f, 0, 11.9f ), Box( 203.4f, -12.2f, 0, 227.8f, -2.9f, 24.2f ), Box( 203.4f, 2.9f, 0, 227.8f, 12.2f, 24.2f ) )
		],
		Parts = [new( "prop_l", "prop_l" ), new( "prop_r", "prop_r" ), new( "gear_l", "wheel_l" ), new( "gear_r", "wheel_r" ), new( "gear_nose", "wheel_nose" ),
			Side( "wing_outer_l", -230, 290, 60, 130, 680, 210 ), Side( "wing_outer_r", -230, -680, 60, 130, -290, 210 ), Side( "wing_l", -230, 88, 40, 130, 290, 215 ), Side( "wing_r", -230, -290, 40, 130, -88, 215 ),
			Side( "stab_l", -680, 14, 165, -465, 230, 205 ), Side( "stab_r", -680, -230, 165, -465, -14, 205 ), Side( "tail", -680, -60, 80, -430, 60, 380 ), Side( "aft", -430, -100, 0, -125, 100, 380 )]
	};

	static VehicleShape.Piece Glass( string name ) => new( $"{VehicleModels}/{name}.mdl", Solid: false );

	/// <summary>A part of one of them on its own, from the point that is its middle there: the left one of the Cobra's miniguns, and a bomb from under the Phantom's wing.</summary>
	static AircraftShape Minigun => new() { Rotors = [], Whole = Airframe( $"{Flyable}/m134.mdl", -90, 0, 30, new VehicleShape.Piece( CobraModel, Solid: false ) { Only = [ChinGuns[0] + -MinigunAt] } ) with { Offset = -MinigunAt } };
	static readonly Vector3 MinigunAt = new( 152, 9.4f, 25.5f );
	static AircraftShape Bomb => new() { Rotors = [], Whole = Airframe( $"{Flyable}/mk82.mdl", 0, 0, 241, new VehicleShape.Piece( PhantomModel, Solid: false ) { Only = [Box( -61, 69.5f, 33.3f, 3.2f, 83.4f, 47.3f ) + -BombAt] } ) with { Offset = new Vector3( 0, 0, 0.47f ) - BombAt } };
	static readonly Vector3 BombAt = new( -28.8f, 76.45f, 40.3f );

	static VehicleShape Airframe( string path, float yaw, float height, float mass, params VehicleShape.Piece[] pieces ) => new()
	{
		Path = path, Pieces = pieces, Yaw = yaw, Offset = new( 0, 0, height ), Mass = mass, Health = 1000, Clearance = 0,
		// It has none of these, or they are up to whoever flies it.
		FrontWheel = default, RearWheel = default, WheelRadius = 0.1f, WheelWidth = 0.1f, SteeringWheel = default, SteeringColumn = Vector3.Forward, SteeringWheelRadius = 0.1f
	};

	/// <summary>
	/// The M60 on a post, for a door. Its origin is on the floor under the gun, and it points out along x. Whoever mans it sits on the floor's edge of a low seat
	/// behind it.
	/// </summary>
	static VehicleDefinition DoorM60 => Towed( "gun_m60_door", "Door M60", Airframe( $"{Flyable}/m60_door.mdl", 0, 0, 40, new VehicleShape.Piece( "models/weapons/w_m60.mdl" ) ) with
	{
		Mounts = [SideM60( $"{Flyable}/m60_door.mdl", new( 0, 0, 24 ), 0 )]
	}, default ) with
	{
		Mounts =
		[
			new()
			{
				Pitch = new( -50, 25 ), Yaw = new( -70, 70 ), IsSeated = true,
				Gunner = Seat.On( -31, 0, 15, 0, 26 ) with { IsOutside = true, Exit = new( 44, 0, -20 ) },
				Main = M60( 1000 )
			}
		]
	};

	/// <summary>The Cobra's chin guns with the front seat of its gunner. This one goes at the Cobra's own origin. How far they turn is from memory of the M28 turret, and an estimate.</summary>
	static VehicleDefinition ChinTurret => Towed( "gun_ah1_chin", "Chin Turret", Airframe( $"{Flyable}/ah1_chin.mdl", -90, 0, 100, new VehicleShape.Piece( CobraModel ) ) with
	{
		Mounts =
		[
			new()
			{
				Path = $"{Flyable}/ah1_chin.mdl", Piece = new( CobraModel, Solid: false ) { Only = ChinGuns },
				Axis = new( 150, 0, 32 ), Trunnion = new( 151, 0, 25.6f ), Muzzle = new( 184, 9.4f, 25.6f ), OtherMuzzle = new( 184, -9.4f, 25.6f ),
				Tilting = [Box( 146, -13, 17, 184, 13, 34 )], LeftHand = new( 139, 6, 66 ), RightHand = new( 139, -6, 66 )
			}
		]
	}, default ) with
	{
		Mounts =
		[
			new()
			{
				TurnSpeed = 80, TiltSpeed = 60, Pitch = new( -50, 18 ), Yaw = new( -107, 107 ), IsSeated = true, HasHands = false,
				Gunner = Seat.On( 122, 0, 51.5f, 38 ) with { Exit = new( 122, 70, 2 ) }, Sight = new( 172, 0, 44 ), Zoom = 3, Main = M134( 4000 )
			}
		]
	};

	/// <summary>The Mi-4's gun, a 12.7 mm A-12.7, with whoever aims it lying in the gondola under the cabin, which they see out of. It goes at the Mi-4's own origin.</summary>
	static VehicleDefinition GondolaTurret => Towed( "gun_mi4_gondola", "Gondola Gun", Airframe( $"{Flyable}/mi4_gondola.mdl", 0, 0.09f, 100, new VehicleShape.Piece( $"{VehicleModels}/military_helicopter_mi4_base.mdl" ) ) with
	{
		Mounts =
		[
			new()
			{
				Path = $"{Flyable}/mi4_gondola.mdl", Piece = new( $"{VehicleModels}/military_helicopter_mi4_base.mdl", Solid: false ) { Only = [GondolaGun] },
				Axis = new( 160, 0, 27.8f ), Trunnion = new( 160, 0, 27.8f ), Muzzle = new( 193, 0, 27.8f ),
				Tilting = [Box( 157, -2, 25, 194, 2, 31 )], LeftHand = new( 40, 6, 60 ), RightHand = new( 40, -6, 60 )
			}
		]
	}, default ) with
	{
		Mounts =
		[
			new()
			{
				TurnSpeed = 60, TiltSpeed = 45, Pitch = new( -50, 5 ), Yaw = new( -30, 30 ), IsSeated = true, HasHands = false,
				Gunner = Seat.On( 78, -31, 57.5f, 40, yaw: 90 ) with { Periscope = new( 154, 0, 36 ), Exit = new( 90, 80, 2 ) }, Sight = new( 165, 0, 33 ), Zoom = 2,
				Main = new( "12.7 mm machine gun", "Weapon_Turrets_DSHK.Single", "vietnam_muzzleflash_machinegun_type4_tp" ) { Capacity = 200, Load = 200, LoadTime = 8, FireRate = 13, Damage = 90, Spread = 0.004f, Kick = 30 }
			}
		]
	};

	/// <summary>As fast as the game fires its own. Real ones fire two to four thousand rounds a minute.</summary>
	static VehicleDefinition.Gun M134( int rounds ) => new( "M134 minigun", null, "vietnam_muzzleflash_machinegun_type4_tp" )
		{ LoopSound = "Weapon_Turrets_M134.SingleLoop", Capacity = rounds, Load = rounds, LoadTime = 5, FireRate = 20, Damage = 55, Spread = 0.012f };
	/// <summary>A cannon's shells burst in a way that is too small to be worth a blast of its own here, so each only hits hard.</summary>
	static VehicleDefinition.Gun Cannon( string title, int rounds, float rate ) => new( title, "Weapon_Turrets_DSHK.Single", "vietnam_muzzleflash_machinegun_type4_tp" )
		{ Capacity = rounds, Load = rounds, LoadTime = 5, FireRate = rate, Damage = 130, Spread = 0.003f };
	/// <summary>The 70 mm rocket. What it does is what the game's M202 does. Its speed is an estimate.</summary>
	static VehicleDefinition.Gun Rockets( int count ) => new( "70 mm rockets", "Weapon_M202.Single", null )
	{
		Capacity = count, Load = count, LoadTime = 10, FireRate = 6, Damage = 250, BlastRadius = 384, ShellSpeed = 600, ShellsFall = false, Piercing = 500, Spread = 0.006f,
		ShellModel = "models/weapons/shells/m202_rocket.mdl", ShellTrail = "rpg_missile_trail", BlastFamily = "rpgrocket"
	};
	/// <summary>Bombs of 500 lb. What one does here is an estimate, and much less than the real one.</summary>
	static VehicleDefinition.Gun Bombs( int count ) => new( "Mk 82 bombs", null, null )
	{
		Capacity = count, Load = count, LoadTime = 10, FireRate = 4, Damage = 600, BlastRadius = 1100, ShellSpeed = 0, Piercing = 2000, ShellModel = $"{Flyable}/mk82.mdl", BlastFamily = "artillery"
	};

	/// <summary>Along both of its sides.</summary>
	static Vector3[] OnBothSides( params Vector3[] left ) => [.. left.SelectMany( point => new[] { point, point.WithY( -point.y ) } )];

	partial void AddAircraft( MountContext context )
	{
		foreach ( var (name, wave, volume, distance) in new[] { ("helicopter", "ambient/helicopter_rotor_engine_1.wav", 1f, 12000f), ("piston", "ambient/ambient_airplane_skyraider_fly_warehouse.wav", 1f, 14000f),
			("piston_far", "ambient/ambient_airplane_skyraider_fly_distance_1.wav", 0.8f, 14000f) } )
			if ( GetByPath( $"mount://{Ident}/sound/{wave}.vsnd" ) is not null ) context.Add( ResourceType.GameResource, $"sounds/aircraft/{name}.sound", new AircraftSoundLoader( wave, volume, distance ) );
		var arms = new List<EntityDefinition>();
		// Two pods of 19 under each wing.
		arms.Add( VehicleDefinition.ArmamentEntity( Ident, "arms_ah1", null, default, new VehicleDefinition.Fixed( Rockets( 76 ), "attack1", OnBothSides( new( 42, 49.4f, 40 ), new( 42, 73.5f, 44 ) ) ) ) );
		arms.Add( VehicleDefinition.ArmamentEntity( Ident, "arms_oh6", $"{Flyable}/m134.mdl", new( 20, 42, 34 ), new VehicleDefinition.Fixed( M134( 2000 ), "attack1", new Vector3( 52, 42, 34 ) ) ) );
		// Four 20 mm cannons with 200 rounds each.
		arms.Add( VehicleDefinition.ArmamentEntity( Ident, "arms_a1", null, default, new( Cannon( "20 mm cannons", 800, 20 ), "attack1", OnBothSides( new( 68, 117.4f, 67 ), new( 70, 100.7f, 65.3f ) ) ),
			new( Rockets( 12 ), "attack2", OnBothSides( new( 46, 124, 48 ), new( 46, 147, 50 ), new( 46, 169, 52 ) ) ), new( Bombs( 6 ), "Reload", OnBothSides( new Vector3( 20, 40, 14 ) ) ) ) );
		// The gun pod on its middle, and bombs under its wings.
		arms.Add( VehicleDefinition.ArmamentEntity( Ident, "arms_f4", null, default, new( Cannon( "20 mm gun pod", 1200, 25 ), "attack1", new Vector3( 38, 0, 33.6f ) ),
			new( Bombs( 12 ), "attack2", OnBothSides( new Vector3( -28.8f, 76.5f, 24 ) ) ) ) );
		foreach ( var entity in arms ) context.Add( ResourceType.PrefabFile, entity.RelativePath, new PrefabLoader( entity ) );
		foreach ( var aircraft in new[] { Huey, Cobra, Cayuse, Chinook, Mi4, Skyraider, Phantom, Provider, Minigun, Bomb } )
			if ( aircraft.Whole.Pieces.All( piece => GetByPath( $"mount://{Ident}/{piece.Path}.vmdl" ) is not null ) )
			{
				context.Add( ResourceType.Model, aircraft.Whole.Path, new AircraftModelLoader( aircraft ) { Flags = ResourceFlags.DeveloperOnly } );
				if ( aircraft.Parts.Length == 0 ) continue;
				foreach ( var part in aircraft.Parts.Select( part => part.Name ).Append( AircraftShape.Rest ) )
					context.Add( ResourceType.Model, aircraft.PathOf( part ), new AircraftPartLoader( aircraft, part ) { Flags = ResourceFlags.DeveloperOnly } );
			}
		foreach ( var gun in new[] { DoorM60, ChinTurret, GondolaTurret } )
		{
			foreach ( var shape in gun.Shape.Mounts ) context.Add( ResourceType.Model, shape.Path, new VehicleMountModelLoader( gun.Shape, shape ) { Flags = ResourceFlags.DeveloperOnly } );
			var entity = gun.GunEntity( Ident );
			context.Add( ResourceType.PrefabFile, entity.RelativePath, new PrefabLoader( entity ) );
		}
	}
}
