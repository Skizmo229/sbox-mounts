using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>
	/// The launcher of the S-125, the Soviet antiaircraft missile, with four of them. None was used against the US in Vietnam.
	/// </summary>
	/// <remarks>
	/// <para>Sources: Wikipedia (a missile of 953 kg, a warhead of 60 to 70 kg, Mach 3 and more at its fastest, steered by radio).</para>
	/// <para>Differs: the real one is worked from a trailer some way off. Here its gunner stands on it, and the missiles go where the
	/// gunner looks.</para>
	/// <para>Estimates: the launcher's weight, how fast and how far it goes round and up, the missile's acceleration and how hard it turns,
	/// loading time, what the warhead does.</para>
	/// <para>Model: the missiles point 25 degrees up. They come down level here.</para>
	/// </remarks>
	static VehicleDefinition S125 => Unpowered with
	{
		Name = "launcher_s125",
		Title = "S-125 Missile Launcher",
		Cargo = "four missiles",

		Shape = new()
		{
			Path = $"{DrivableModels}/turret_newa.mdl",
			Pieces = [new( $"{VehicleModels}/turret_newa_4.mdl" )],
			Yaw = 180,

			Mass = 9000,
			Health = 1500,
			BulletDamageScale = 0.1f,
			Wreck = CharredWreck( "turret_newa_4" ),

			GroundClearance = 0,
			// The launcher has no wheels, so these are too small to matter.
			FrontWheel = new( 60, 60, 4 ),
			RearWheel = new( 60, 60, 4 ),
			WheelRadius = 0.1f,
			WheelWidth = 0.1f,

			Trailer = new() { TowEye = Vector3.Zero, IsFixed = true },

			Mounts =
			[
				new()
				{
					Path = $"{DrivableModels}/turret_newa_rails.mdl",
					ModelPitch = 25,
					Pivot = new( 0, 0, 8.3f ),
					Trunnion = new( 53.4f, 0, 32.2f ),
					Muzzle = new( 272.75f, 0, 49 ),
					// The frame with the rails, which starts at the shaft.
					ElevatingParts = [Box( new( 48.5f, -90, 10 ), new( 240, 90, 72 ) )],
					TraversingParts = [Box( new( -96, -30, 8.2f ), new( 60, 30, 69 ) )],
					RodParts = [Box( new( 26.5f, -2.6f, 59.5f ), new( 55, 2.6f, 63.9f ) )],
					RodAttachment = new( 73.6f, 0, 57.6f ),
					Missiles = new()
					{
						Path = $"{DrivableModels}/s125_missile.mdl",
						// The two inner missiles leave first.
						NoseTips =
						[
							new( 272.75f, 21.99f, 48.96f ),
							new( 272.75f, -22.99f, 48.96f ),
							new( 272.75f, 67.18f, 48.96f ),
							new( 272.75f, -68.22f, 48.96f )
						],
						Box = Box( new( -218.2f, -21.2f, -20.95f ), new( 0.1f, 21.2f, 20.95f ) ),
						RailParts = [Box( new( -225, -4.95f, -34 ), new( -60, 4.95f, -9.5f ) )],
						OtherParts = [Box( new( 55, -7, 54 ), new( 79.5f, 6, 68 ) )]
					},
					LeftHand = new( 50, 30, 33 ),
					RightHand = new( 50, 18, 33 ),
					Shields = [Box( new( -74.6f, -16, 31 ), new( 37, 16, 67 ) )]
				}
			],

			SteeringWheel = new( 60, -60, 4 )
		},

		MassCenter = new( 0, 0, 20 ),

		Mounts =
		[
			new()
			{
				TraverseSpeed = 20,
				ElevationSpeed = 10,
				PitchRange = new( 0, 60 ),
				Gunner = Seat.InHatch( -30, 36, 8.3f ),
				Sight = new( 60, 0, 112 ),
				Zoom = 4,
				MainGun = new( "S-125 missile", "Weapon_RPG7.Single", null )
				{
					LoadSound = "Weapon_Foley_Turrets_M40RR.Cycle",
					Capacity = 8, RoundsPerLoad = 4, ReloadTime = 40, FireRate = 0.5f,
					Damage = 500, BlastRadius = 900, ShellSpeed = 1020, ShellsFall = false, PiercingDamage = 1500,
					MissileAcceleration = 250, BurnTime = 4,
					ShellTrail = "rpg_missile_trail", ShellModel = $"{DrivableModels}/s125_missile.mdl", ExplosionType = "artillery"
				}
			}
		]
	};
}
