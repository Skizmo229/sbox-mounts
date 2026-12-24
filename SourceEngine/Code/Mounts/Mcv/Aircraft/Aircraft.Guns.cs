using Source1.Mcv;
using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

/// <summary>The guns, rockets and bombs of the aircraft, and the guns that come with a gunner's seat.</summary>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>
	/// The M60 on a post, for the door of an aircraft. Its origin is on the floor under the gun, and it points out along x. Its gunner sits
	/// behind it on a low seat.
	/// </summary>
	static VehicleDefinition DoorM60 => Towed( "gun_m60_door", "Door M60", Airframe( $"{Flyable}/m60_door.mdl", 0, 0, 40,
		new VehicleShape.Piece( "models/weapons/w_m60.mdl" ) ) with
	{
		Mounts = [SideM60( $"{Flyable}/m60_door.mdl", new( 0, 0, 24 ), 0 )]
	}, default ) with
	{
		Mounts =
		[
			new()
			{
				Pitch = new( -50, 25 ),
				Yaw = new( -70, 70 ),
				IsSeated = true,
				Gunner = Seat.On( -31, 0, 15, 0, 26 ) with { IsOutside = true, Exit = new( 44, 0, -20 ) },
				Main = M60( 1000 )
			}
		]
	};

	/// <summary>The Cobra's chin guns with the front seat of their gunner. Their origin is the Cobra's own.</summary>
	/// <remarks>How far the guns turn is from memory of the M28 turret, and an estimate.</remarks>
	static VehicleDefinition ChinTurret => Towed( "gun_ah1_chin", "Chin Turret", Airframe( $"{Flyable}/ah1_chin.mdl", -90, 0, 100,
		new VehicleShape.Piece( CobraModel ) ) with
	{
		Mounts =
		[
			new()
			{
				Path = $"{Flyable}/ah1_chin.mdl",
				Piece = new( CobraModel, Solid: false ) { Only = ChinGuns },
				Axis = new( 150, 0, 32 ),
				Trunnion = new( 151, 0, 25.6f ),
				Muzzle = new( 184, 9.4f, 25.6f ),
				OtherMuzzle = new( 184, -9.4f, 25.6f ),
				Tilting = [Box( 146, -13, 17, 184, 13, 34 )],
				LeftHand = new( 139, 6, 66 ),
				RightHand = new( 139, -6, 66 )
			}
		]
	}, default ) with
	{
		Mounts =
		[
			new()
			{
				TurnSpeed = 80,
				TiltSpeed = 60,
				Pitch = new( -50, 18 ),
				Yaw = new( -107, 107 ),
				IsSeated = true,
				HasHands = false,
				Gunner = Seat.On( 122, 0, 51.5f, 38 ) with { Exit = new( 122, 70, 2 ) },
				Sight = new( 172, 0, 44 ),
				Zoom = 3,
				Main = M134( 4000 )
			}
		]
	};

	/// <summary>
	/// The Mi-4's gun, a 12.7 mm A-12.7, in the gondola under the cabin. Whoever aims it sits in the cabin, but sees out of the gondola.
	/// Its origin is the Mi-4's own.
	/// </summary>
	static VehicleDefinition GondolaTurret => Towed( "gun_mi4_gondola", "Gondola Gun", Airframe( $"{Flyable}/mi4_gondola.mdl",
		0, 0.09f, 100, new VehicleShape.Piece( $"{VehicleModels}/military_helicopter_mi4_base.mdl" ) ) with
	{
		Mounts =
		[
			new()
			{
				Path = $"{Flyable}/mi4_gondola.mdl",
				Piece = new( $"{VehicleModels}/military_helicopter_mi4_base.mdl", Solid: false ) { Only = [GondolaGun] },
				Axis = new( 160, 0, 27.8f ),
				Trunnion = new( 160, 0, 27.8f ),
				Muzzle = new( 193, 0, 27.8f ),
				Tilting = [Box( 157, -2, 25, 194, 2, 31 )],
				LeftHand = new( 40, 6, 60 ),
				RightHand = new( 40, -6, 60 )
			}
		]
	}, default ) with
	{
		Mounts =
		[
			new()
			{
				TurnSpeed = 60,
				TiltSpeed = 45,
				Pitch = new( -50, 5 ),
				Yaw = new( -30, 30 ),
				IsSeated = true,
				HasHands = false,
				Gunner = Seat.On( 78, -31, 57.5f, 40, yaw: 90 ) with { Periscope = new( 154, 0, 36 ), Exit = new( 90, 80, 2 ) },
				Sight = new( 165, 0, 33 ),
				Zoom = 2,
				Main = new( "12.7 mm machine gun", "Weapon_Turrets_DSHK.Single", "vietnam_muzzleflash_machinegun_type4_tp" )
				{
					Capacity = 200, Load = 200, LoadTime = 8, FireRate = 13,
					Damage = 90, Spread = 0.004f, Kick = 30
				}
			}
		]
	};

	/// <summary>The left one of the Cobra's miniguns on its own.</summary>
	static AircraftShape Minigun => new()
	{
		Rotors = [],

		Whole = Airframe( $"{Flyable}/m134.mdl", -90, 0, 30,
			new VehicleShape.Piece( CobraModel, Solid: false ) { Only = [ChinGuns[0] + -MinigunAt] } ) with { Offset = -MinigunAt }
	};

	/// <summary>The point of the Cobra that is the middle of the minigun's own model.</summary>
	static readonly Vector3 MinigunAt = new( 152, 9.4f, 25.5f );

	/// <summary>A bomb from under the Phantom's wing on its own.</summary>
	static AircraftShape Bomb => new()
	{
		Rotors = [],

		Whole = Airframe( $"{Flyable}/mk82.mdl", 0, 0, 241,
			new VehicleShape.Piece( PhantomModel, Solid: false ) { Only = [Box( -61, 69.5f, 33.3f, 3.2f, 83.4f, 47.3f ) + -BombAt] } ) with
		{
			Offset = new Vector3( 0, 0, 0.47f ) - BombAt
		}
	};

	/// <summary>The point of the Phantom that is the middle of the bomb's own model.</summary>
	static readonly Vector3 BombAt = new( -28.8f, 76.45f, 40.3f );

	/// <summary>
	/// The M134 minigun, which fires as fast as the game's own does. Real ones fire two to four thousand rounds a minute.
	/// </summary>
	static VehicleDefinition.Gun M134( int rounds ) => new( "M134 minigun", null, "vietnam_muzzleflash_machinegun_type4_tp" )
	{
		LoopSound = "Weapon_Turrets_M134.SingleLoop",
		Capacity = rounds, Load = rounds, LoadTime = 5, FireRate = 20,
		Damage = 55, Spread = 0.012f
	};

	/// <summary>
	/// A cannon. Its shells burst in a way that is too small to be worth a blast of its own here, so each only hits hard.
	/// </summary>
	static VehicleDefinition.Gun Cannon( string title, int rounds, float rate ) =>
		new( title, "Weapon_Turrets_DSHK.Single", "vietnam_muzzleflash_machinegun_type4_tp" )
		{
			Capacity = rounds, Load = rounds, LoadTime = 5, FireRate = rate,
			Damage = 130, Spread = 0.003f
		};

	/// <summary>The 70 mm rockets. What one does is what the game's M202 does. Its speed is an estimate.</summary>
	static VehicleDefinition.Gun Rockets( int count ) => new( "70 mm rockets", "Weapon_M202.Single", null )
	{
		Capacity = count, Load = count, LoadTime = 10, FireRate = 6,
		Damage = 250, BlastRadius = 384, ShellSpeed = 600, ShellsFall = false, Piercing = 500, Spread = 0.006f,
		ShellModel = "models/weapons/shells/m202_rocket.mdl", ShellTrail = "rpg_missile_trail", BlastFamily = "rpgrocket"
	};

	/// <summary>Bombs of 500 lb. What one does here is an estimate, and much less than the real one.</summary>
	static VehicleDefinition.Gun Bombs( int count ) => new( "Mk 82 bombs", null, null )
	{
		Capacity = count, Load = count, LoadTime = 10, FireRate = 4,
		Damage = 600, BlastRadius = 1100, ShellSpeed = 0, Piercing = 2000,
		ShellModel = $"{Flyable}/mk82.mdl", BlastFamily = "artillery"
	};
}
