using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>The LSSC, the light boat that carried a SEAL team.</summary>
	/// <remarks>
	/// <para>Sources: Wikipedia and warboats.org (5 tons, a draft of a foot and a half, two Ford 427 gasoline engines of 350 hp with a
	/// Jacuzzi water jet each, a crew of three with six SEALs, two M60s and a .50, over 30 knots). The jets are of the same make as the
	/// PBR's, and are taken to move as much water with the same efficiency. That would take the boat faster than its speed, so it is held
	/// to that.</para>
	/// <para>Estimates: the engine speed of the highest power.</para>
	/// <para>Model: it has no guns, but sockets for them. The M60s are in the front two, and the .50 is the patrol boat's on its stand. The
	/// model is 33 ft long, where the real one has 24, but it is much as long at the waterline, and floats as deep with the real
	/// weight.</para>
	/// </remarks>
	static VehicleDefinition Lssc => new()
	{
		Name = "boat_lssc",
		Title = "LSSC SEAL Boat",

		Shape = new()
		{
			Path = $"{DrivableModels}/light_seal_support_craft.mdl",
			Pieces = ModelPieces( "light_seal_support_craft", [""] ),
			Yaw = 90,
			// Puts the keel on the ground.
			Offset = new( 0, 0, 23.43f ),

			Mass = 4536,
			// The game has no health for this boat. The real hull was aluminum, with ceramic armor and nylon round the crew.
			Health = 1500,
			BulletDamageScale = 0.35f,
			Wreck = CharredWreck( "light_seal_support_craft" ),

			GroundClearance = 0,
			// The Sandbox game's vehicle needs four wheels. A boat has tiny ones inside its hull, where nobody sees them.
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
				// The two big round openings low in the transom.
				Nozzles = [new( -232, 32.9f, 18.65f ), new( -232, -32.9f, 18.65f )],
				Intake = new( -185, 0, 1 )
			},

			Mounts =
			[
				// An M60 in the socket at each front corner of the cockpit.
				CreatePintleM60( $"{DrivableModels}/light_seal_support_craft_m60_left.mdl", new( 56.95f, 48.26f, 82 ), 90 ),
				CreatePintleM60( $"{DrivableModels}/light_seal_support_craft_m60_right.mdl", new( 56.95f, -48.26f, 82 ), -90 ),
				// The .50 at the stern, with the feet of its stand on the engine hatches.
				CopyPbrSternMount( $"{DrivableModels}/light_seal_support_craft_m2.mdl", new( -2.2f, 0, 34.4f ) )
			],

			SteeringWheel = new( 44.85f, 0.15f, 67.55f ),
			SteeringColumn = new( 0.85f, 0, -0.53f ),
			SteeringWheelRadius = 12.5f
		},

		MassCenter = new( -108, 0, 30 ),
		Horsepower = 700,
		MaxRpm = 4800,
		ShiftRpm = 4800,
		Cylinders = 8,

		TopSpeedMph = 35,
		ReverseSpeedMph = 8,
		DragArea = 4,
		TurningCircleFeet = 24,

		Jets = Pbr.Jets with { DraftFeet = 1.5f },

		// The top of the radar, below the aerials.
		RoofHeight = 120,
		IsOpenTopped = true,
		// Whoever gets up goes to the open floor behind the seat. There is no room under the dashboard, or next to the guns at the front
		// corners.
		Driver = Seat.On( 24, 0, 45.5f, 26.9f ) with { Exit = new( -22, 0, 27.9f ) },
		Passengers =
		[
			// On the benches along the sides, and on the one at the back of the cockpit.
			.. SeatPair( Seat.On( -30, 41.5f, 51.4f, 26.9f, yaw: -90 ) ),
			.. SeatPair( Seat.On( 2, 41.5f, 51.4f, 26.9f, yaw: -90 ) ),
			Seat.On( -80, 0, 51.4f, 26.9f )
		],

		Mounts =
		[
			new()
			{
				Name = "Left M60",
				PitchRange = new( -15, 45 ),
				YawRange = new( -5, 120 ),
				Gunner = StandingSeat( 31.7f, 48.3f, 26.9f ) with { Exit = new( -32, 14, 27.9f ) },
				ArmLength = 12,
				GunnerFloor = Box( new( 26, 17, 26.4f ), new( 46, 48, 27.4f ) ),
				MainGun = M60MachineGun( 1000 )
			},
			new()
			{
				Name = "Right M60",
				PitchRange = new( -15, 45 ),
				YawRange = new( -120, 5 ),
				Gunner = StandingSeat( 31.7f, -48.3f, 26.9f ) with { Exit = new( -32, -14, 27.9f ) },
				ArmLength = 12,
				GunnerFloor = Box( new( 26, -48, 26.4f ), new( 46, -17, 27.4f ) ),
				MainGun = M60MachineGun( 1000 )
			},
			new()
			{
				Name = "Stern gun",
				PitchRange = new( -20, 60 ),
				// Nearer to the bow, the gun would fire into the cockpit and the radar.
				YawRange = new( 40, 320 ),
				Gunner = StandingSeat( -193.8f, 0.35f, 74.8f ) with { Exit = new( -130, 30, 75.2f ) },
				ArmLength = 15,
				GunnerFloor = Box( new( -191, -48, 74.3f ), new( -126, 48, 75.3f ) ),
				MainGun = BrowningMachineGun( 1000 )
			}
		],

		// The model has no lamps. These are on the front of the cockpit.
		Headlight = new( 95, 18, 82 ),
		// One of the outer two of the four small openings above the jets.
		Exhaust = new( new( -228.5f, 45, 25.05f ), new( -1, 0, 0 ) )
	};

	/// <summary>
	/// An M60 on a pintle: in a socket at the edge of an open boat, on a post with a cradle on top. Until somebody takes it, it points out
	/// to its side. It goes up and down about the front of its receiver, and its gunner has a hand on its grip and one on top of its stock.
	/// </summary>
	/// <remarks>The game has no such mount, so its parts are those of the swivel under the patrol boat's stern gun, made smaller.</remarks>
	/// <param name="path">Where the finished model is in the mount.</param>
	/// <param name="facing">Degrees to the left of ahead that the gun points until somebody takes it.</param>
	static MountShape CreatePintleM60( string path, Vector3 socket, float facing )
	{
		var trunnion = socket + Vector3.Up * 9.8f;
		// The gun's model points along -y.
		var modelPivot = new Vector3( 0, -5, 0 );
		Vector3 AtRest( Vector3 point ) => trunnion + Rotation.FromYaw( facing + 90 ) * (point - modelPivot);
		Vector3 PointingAhead( Vector3 point ) => trunnion + Rotation.FromYaw( 90 ) * (point - modelPivot);
		// Moves a point of the patrol boat's model to a position on this one, and uses only what is in a box around it.
		VehicleShape.Piece SwivelPiece( Vector3 point, Vector3 scale, Vector3 position, BBox box ) =>
			new( PbrModel, Yaw: facing, IsSolid: false, Position: position - Rotation.FromYaw( facing ) * (point * scale), Scale: scale )
			{
				ExcludedMaterial = BuiltInBrowningMaterial,
				IncludedBoxes = [box + position]
			};
		return new()
		{
			Path = path,
			Piece = new( "models/weapons/w_m60.mdl", facing + 90, Position: AtRest( Vector3.Zero ) ),
			ModelYaw = facing,
			Pivot = trunnion.WithZ( trunnion.z - 4 ),
			Trunnion = trunnion,
			Muzzle = PointingAhead( new( 0, -27.6f, 1 ) ),
			ElevatingParts = [BBox.FromPoints( Box( new( -6, -28.5f, -11 ), new( 7, 17.5f, 5 ) ).Corners.Select( AtRest ) )],
			TraversingPieces =
			[
				SwivelPiece( new( 162.8f, 0, 57.05f ), new( 0.55f, 0.55f, 1.15f ), socket,
					Box( new( -1.5f, -1.5f, -0.3f ), new( 1.5f, 1.5f, 7.8f ) ) ),
				SwivelPiece( new( 162.6f, 0, 65.35f ), new( 0.5f, 0.42f, 0.5f ), trunnion - Vector3.Up * 1.45f,
					Box( new( -2.6f, -2.6f, -1.1f ), new( 2.6f, 2.6f, 1.9f ) ) )
			],
			LeftHand = PointingAhead( new( -0.6f, 9, 1.6f ) ),
			RightHand = PointingAhead( new( 0, 3.5f, -3.5f ) ),
			Ejector = PointingAhead( new( -1.5f, 0, 0 ) )
		};
	}
}
