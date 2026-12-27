using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>
	/// The M60 on a post, for the door of an aircraft. Its origin is on the floor under the gun, and it points out along x. Its gunner sits
	/// behind it on a low seat.
	/// </summary>
	static VehicleDefinition DoorM60 => Unpowered with
	{
		Name = "gun_m60_door",
		Title = "Door M60",

		Shape = BareAirframe with
		{
			Path = $"{FlyableModels}/m60_door.mdl",
			Pieces = [new( "models/weapons/w_m60.mdl" )],
			Mass = 40,

			Mounts = [CreatePintleM60( $"{FlyableModels}/m60_door.mdl", new( 0, 0, 24 ), 0 )]
		},

		Mounts =
		[
			new()
			{
				PitchRange = new( -50, 25 ),
				YawRange = new( -70, 70 ),
				IsGunnerFixed = true,
				Gunner = Seat.On( -31, 0, 15, 0, 26 ) with { IsOutside = true, Exit = new( 44, 0, -20 ) },
				MainGun = M60MachineGun( 1000 )
			}
		]
	};

	/// <summary>The Cobra's chin guns with the front seat of their gunner. Their origin is the Cobra's own.</summary>
	/// <remarks>Estimates: how far the guns turn, from memory of the M28 turret.</remarks>
	static VehicleDefinition ChinTurret => Unpowered with
	{
		Name = "gun_ah1_chin",
		Title = "Chin Turret",

		Shape = BareAirframe with
		{
			Path = $"{FlyableModels}/ah1_chin.mdl",
			Pieces = [new( CobraModel )],
			Yaw = -90,
			Mass = 100,

			Mounts =
			[
				new()
				{
					Path = $"{FlyableModels}/ah1_chin.mdl",
					Piece = new( CobraModel, IsSolid: false ) { IncludedBoxes = CobraChinGunBoxes },
					Pivot = new( 150, 0, 32 ),
					Trunnion = new( 151, 0, 25.6f ),
					Muzzle = new( 184, 9.4f, 25.6f ),
					SecondMuzzle = new( 184, -9.4f, 25.6f ),
					ElevatingParts = [Box( new( 146, -13, 17 ), new( 184, 13, 34 ) )],
					LeftHand = new( 139, 6, 66 ),
					RightHand = new( 139, -6, 66 )
				}
			]
		},

		Mounts =
		[
			new()
			{
				TraverseSpeed = 80,
				ElevationSpeed = 60,
				PitchRange = new( -50, 18 ),
				YawRange = new( -107, 107 ),
				IsGunnerFixed = true,
				IsHeldByGunner = false,
				Gunner = Seat.On( 122, 0, 51.5f, 38 ) with { Exit = new( 122, 70, 2 ) },
				Sight = new( 172, 0, 44 ),
				Zoom = 3,
				MainGun = M134Minigun( 4000 )
			}
		]
	};

	/// <summary>
	/// The Mi-4's gun, a 12.7 mm A-12.7, in the gondola under the cabin. Its origin is the Mi-4's own. The gunner sits in the cabin, but
	/// sees out of the gondola.
	/// </summary>
	static VehicleDefinition GondolaTurret => Unpowered with
	{
		Name = "gun_mi4_gondola",
		Title = "Gondola Gun",

		Shape = BareAirframe with
		{
			Path = $"{FlyableModels}/mi4_gondola.mdl",
			Pieces = [new( $"{VehicleModels}/military_helicopter_mi4_base.mdl" )],
			Offset = new( 0, 0, 0.09f ),
			Mass = 100,

			Mounts =
			[
				new()
				{
					Path = $"{FlyableModels}/mi4_gondola.mdl",
					Piece = new( $"{VehicleModels}/military_helicopter_mi4_base.mdl", IsSolid: false ) { IncludedBoxes = [GondolaGunBox] },
					Pivot = new( 160, 0, 27.8f ),
					Trunnion = new( 160, 0, 27.8f ),
					Muzzle = new( 193, 0, 27.8f ),
					ElevatingParts = [Box( new( 157, -2, 25 ), new( 194, 2, 31 ) )],
					LeftHand = new( 40, 6, 60 ),
					RightHand = new( 40, -6, 60 )
				}
			]
		},

		Mounts =
		[
			new()
			{
				TraverseSpeed = 60,
				ElevationSpeed = 45,
				PitchRange = new( -50, 5 ),
				YawRange = new( -30, 30 ),
				IsGunnerFixed = true,
				IsHeldByGunner = false,
				Gunner = Seat.On( 78, -31, 57.5f, 40, yaw: 90 ) with { Periscope = new( 154, 0, 36 ), Exit = new( 90, 80, 2 ) },
				Sight = new( 165, 0, 33 ),
				Zoom = 2,
				MainGun = new( "12.7 mm machine gun", "Weapon_Turrets_DSHK.Single", "vietnam_muzzleflash_machinegun_type4_tp" )
				{
					Capacity = 200, RoundsPerLoad = 200, ReloadTime = 8, FireRate = 13,
					Damage = 90, Spread = 0.004f, RecoilImpulse = 30
				}
			}
		]
	};
}
