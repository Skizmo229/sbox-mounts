using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The BTR-152V, a wheeled armored carrier on the chassis of the truck before the ZiL-157.</summary>
	/// <remarks>
	/// <para>Sources: reprints of handbooks, and road tests. The machine gun goes from 6 degrees down to 24 up and 45 to either side, and
	/// has 1250 rounds.</para>
	/// <para>Differs: the armor stops rifles at any range, but a machine gun can wear it down here. Its own does as much damage as the
	/// game's PK.</para>
	/// <para>Estimates: brakes, drag, center of mass.</para>
	/// </remarks>
	static VehicleDefinition Btr152 => new()
	{
		Name = "apc_btr152",
		Title = "BTR-152",

		Shape = new()
		{
			Path = $"{DrivableModels}/vc_soviet_apc.mdl",
			Pieces = ModelPieces( "vc_soviet_apc", ["_base", "_rubber"] ),
			Offset = new( 0, 0, -1.5f ),

			Mass = 7050,
			// The game's BTR-152 can't be destroyed, so health and bullet damage are made up for this mount.
			Health = 2500,
			BulletDamageScale = 0.1f,
			Wreck = CharredWreck( "vc_soviet_apc_base" ),

			GroundClearance = 15,
			FrontWheel = new( 100.1f, 32.5f, 19.5f ),
			RearWheel = new( -56.25f, 32.5f, 20.05f ),
			TandemSpacing = 48.7f,
			WheelRadius = 19.75f,
			WheelWidth = 12.3f,

			Mounts =
			[
				new()
				{
					Path = $"{DrivableModels}/vc_soviet_apc_gun.mdl",
					Pivot = new( 21.4f, -0.5f, 80 ),
					Trunnion = new( 23, 1.25f, 82.9f ),
					Muzzle = new( 56.5f, 1.25f, 86.85f ),
					ElevatingParts = [Box( new( 12.5f, -2, 81.7f ), new( 57, 12.3f, 90 ) )],
					TraversingParts = [Box( new( 20, -2, 79.9f ), new( 23, 1, 82.3f ) )],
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
		DrivetrainEfficiency = 0.75f,
		MaxRpm = 3000,
		ShiftRpm = 2800,
		Cylinders = 6,
		Gears = [6.24f, 3.32f, 1.898f, 1, 0.81f],
		LowRange = 2.44f / 1.24f,
		AxleRatio = 7.6f * 1.24f,
		DriveWheelRadius = 19.9f,

		TopSpeedMph = 40,
		ReverseSpeedMph = 6,
		TurningCircleFeet = 72,
		Braking = 0.55f,
		DragArea = 4,
		WheelMass = 115,

		Driver = Seat.On( 33.5f, 21, 38.5f, 25.4f ),
		Passengers = [Seat.On( 33.5f, -21.5f, 38.5f, 25.4f ), .. Seat.Rows( 4, 19.5f, Seat.On( -26.5f, 19.5f, 46.6f, 36.5f, 18, -90 ) )],

		Mounts =
		[
			new()
			{
				PitchRange = new( -6, 24 ),
				YawRange = new( -45, 45 ),
				Gunner = Seat.InHatch( -2, 1.25f, 36.5f ),
				MainGun = PkMachineGun( 1250 ) with { Casings = "vietnam_weaponeffect_shelleject_side_mg_m60", Spread = 0.0025f }
			}
		],

		Headlight = new( 107, 31.5f, 53 ),
		// The end of the muffler, under the hull.
		Exhaust = new( new( -34.9f, -11.8f, 26.6f ), Vector3.Backward )
	};

	/// <summary>
	/// The BTR-152 with a canvas over its troops. The place at the machine gun is under it too, so nobody can use the gun.
	/// </summary>
	/// <remarks>Estimates: the weight of the canvas, 30 kg.</remarks>
	static VehicleDefinition Btr152Covered => Btr152 with
	{
		Name = "apc_btr152_covered",
		Title = "BTR-152 with Canvas",

		Shape = Btr152.Shape with
		{
			Path = $"{DrivableModels}/vc_soviet_apc_covered.mdl",
			Pieces = ModelPieces( "vc_soviet_apc", ["_base", "_rubber"], canvasSuffix: "_accessory2" ),
			Mass = 7080,
			Mounts = []
		},

		Mounts = []
	};

	/// <summary>The BTR-152 with the same canvas, and branches all over it.</summary>
	/// <remarks>Estimates: the weight of the branches, 50 kg.</remarks>
	static VehicleDefinition Btr152Camouflaged => Btr152Covered with
	{
		Name = "apc_btr152_camo",
		Title = "BTR-152 Camouflaged",
		PictureZoom = 1.32f,

		Shape = Btr152Covered.Shape with
		{
			Path = $"{DrivableModels}/vc_soviet_apc_camo.mdl",
			Pieces = ModelPieces( "vc_soviet_apc", ["_base", "_rubber"], canvasSuffix: "_accessory1" ),
			Mass = 7130
		},

		MassCenter = new( 9, 0, 36.5f )
	};
}
