namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	const string CobraModel = $"{VehicleModels}/military_helicopter_ah1_cobra.mdl";

	/// <summary>The UH-1 Huey with its doors open. The game's files call it a UH-2. Its blades are as long as the real one's.</summary>
	static AircraftShape Huey => new()
	{
		Airframe = BareAirframe with
		{
			Path = $"{FlyableModels}/uh1.mdl",
			Pieces = [new( $"{VehicleModels}/military_helicopter_uh2_base_open.mdl" )],
			Yaw = 90,
			Offset = new( 0, 0, 0.56f ),
			Mass = 2365
		},

		SpinningParts =
		[
			new( "rotor_main", new( 52.7f, 0, 167 ),
				// The blades and the bar over them, the mast, and the links down to the swashplate.
				Box( new( -241.2f, -62, 132.85f ), new( 347, 62, 177 ) ),
				Box( new( 49.5f, -3.4f, 99 ), new( 56, 3.4f, 175 ) ),
				Box( new( 44, -10, 121.2f ), new( 61.1f, 10, 177 ) ) ),
			new( "rotor_tail", new( -292.9f, 15.8f, 148.6f ),
				Box( new( -346, 12.7f, 129 ), new( -240, 20.1f, 168 ) ) )
		],

		BreakawayParts =
		[
			HubPart( "hub", "rotor_main", x: 52.7f, y: 0, halfLength: 35, halfWidth: 70 ),
			BladePart( 1, 52.7f, -100, 400, 100 ),
			BladePart( 2, -300, -100, 52.7f, 100 ),
			new( "tail_rotor", "rotor_tail" ),
			.. BodyPartPair( "skid", new( -40, 24, -2 ), new( 180, 70, 14 ) ),
			.. BodyPartPair( "stab", new( -240, 14, 55 ), new( -160, 80, 90 ) ),
			BodyPart( "tail", new( -400, -30, 40 ), new( -230, 30, 175 ) ),
			BodyPart( "boom", new( -230, -30, 20 ), new( -88, 30, 100 ) )
		]
	};

	/// <summary>The AH-1G Cobra. Its model is about a tenth bigger than the real one.</summary>
	static AircraftShape Cobra => new()
	{
		Airframe = BareAirframe with
		{
			Path = $"{FlyableModels}/ah1.mdl",
			Pieces = [new( CobraModel ), GlassPiece( "military_helicopter_ah1_cobra_glass" )],
			ExcludedBoxes = CobraChinGunBoxes,
			Yaw = -90,
			Mass = 2635
		},

		SpinningParts =
		[
			new( "rotor_main", new( 0, 0, 158 ), Box( new( -292, -22.5f, 132.5f ), new( 292, 22.5f, 168 ) ) ),
			new( "rotor_tail", new( -364.6f, -18.7f, 123.1f ), Box( new( -414, -24, 81 ), new( -315, -16.9f, 166 ) ) )
		],

		BreakawayParts =
		[
			HubPart( "hub", "rotor_main", x: 0, y: 0, halfLength: 40, halfWidth: 40 ),
			BladePart( 1, 0, -100, 400, 100 ),
			BladePart( 2, -400, -100, 0, 100 ),
			new( "tail_rotor", "rotor_tail" ),
			.. BodyPartPair( "skid", new( -60, 22, -2 ), new( 110, 60, 14 ) ),
			.. BodyPartPair( "wing", new( -70, 25, 14 ), new( 60, 90, 74 ) ),
			.. BodyPartPair( "stab", new( -265, 10, 35 ), new( -200, 60, 60 ) ),
			BodyPart( "tail", new( -450, -40, 20 ), new( -300, 40, 170 ) ),
			BodyPart( "boom", new( -300, -40, 15 ), new( -90, 40, 105 ) )
		]
	};

	/// <summary>The two miniguns under the nose. They are left out of the Cobra, and have a model of their own.</summary>
	static readonly BBox[] CobraChinGunBoxes =
		MirrorBoxes( Box( new( 147, 6.5f, 17.5f ), new( 183, 12.5f, 33.6f ) ) );

	/// <summary>The OH-6A Cayuse.</summary>
	static AircraftShape Cayuse => new()
	{
		Airframe = BareAirframe with
		{
			Path = $"{FlyableModels}/oh6.mdl",
			Pieces = [new( $"{VehicleModels}/military_helicopter_oh6_base.mdl" ), GlassPiece( "military_helicopter_oh6_glass" )],
			Yaw = -90,
			Offset = new( 0, 0, 1.65f ),
			Mass = 557
		},

		SpinningParts =
		[
			new( "rotor_main", new( 0, 0.2f, 110.8f ),
				Box( new( -179, -179, 108.2f ), new( 179, 179, 116.2f ) ),
				Box( new( -12, -12, 99.4f ), new( 12, 12, 116.2f ) ) ),
			new( "rotor_tail", new( -209.25f, 13, 69.2f ), Box( new( -238, 8.3f, 46 ), new( -180, 16.2f, 92 ) ) )
		],

		BreakawayParts =
		[
			HubPart( "hub", "rotor_main", x: 0, y: 0, halfLength: 16, halfWidth: 16 ),
			BladePart( 1, 16, -45, 190, 45 ),
			BladePart( 2, -45, -190, 45, -16 ),
			BladePart( 3, -190, -45, -16, 45 ),
			BladePart( 4, -45, 16, 45, 190 ),
			new( "tail_rotor", "rotor_tail" ),
			.. BodyPartPair( "skid", new( -70, 24, -2 ), new( 95, 50, 14 ) ),
			BodyPart( "tail", new( -260, -80, 25 ), new( -188, 40, 135 ) ),
			BodyPart( "boom", new( -188, -30, 25 ), new( -80, 30, 105 ) )
		]
	};

	/// <summary>
	/// The CH-47 Chinook. Its two rotors lean ahead, the front one further. The model file has the middle of the helicopter four inches to
	/// the left.
	/// </summary>
	static AircraftShape Chinook => new()
	{
		Airframe = BareAirframe with
		{
			Path = $"{FlyableModels}/ch47.mdl",
			Pieces = [new( $"{VehicleModels}/military_helicopter_ch47_base.mdl" ), GlassPiece( "military_helicopter_ch47_glass" )],
			Offset = new( 0, -4.1f, 0.66f ),
			Mass = 9000
		},

		SpinningParts =
		[
			new( "rotor_front", new( 306.65f, 0, 168 ),
				Box( new( 270, -62, 160 ), new( 345, 62, 184.5f ) ),
				Box( new( 323, -309, 135.5f ), new( 496, -31, 176 ) ),
				Box( new( 323, 31, 135.5f ), new( 496, 309, 176 ) ),
				Box( new( -36, -15, 175.5f ), new( 270, 23, 209.5f ) ) ),
			new( "rotor_rear", new( -141.1f, 0, 204.5f ),
				Box( new( -192, -62, 197 ), new( -100, 62, 217.5f ) ),
				Box( new( -127, -309, 187 ), new( 51, -31, 212 ) ),
				Box( new( -127, 31, 187 ), new( 51, 309, 212 ) ),
				Box( new( -486, -15, 208 ), new( -180, 23, 217.5f ) ) ),
			SpinningWheel( "wheel_fl", new( 161, 57.9f, 13.8f ), radius: 13.5f, halfWidth: 9.5f ),
			SpinningWheel( "wheel_fr", new( 161, -58.1f, 13.8f ), radius: 13.5f, halfWidth: 9.5f ),
			SpinningWheel( "wheel_rl", new( -96.2f, 56.3f, 13.5f ), radius: 13.5f, halfWidth: 6 ),
			SpinningWheel( "wheel_rr", new( -96.2f, -56.5f, 13.5f ), radius: 13.5f, halfWidth: 6 )
		],

		BreakawayParts =
		[
			HubPart( "hub_front", "rotor_front", x: 306.65f, y: 0, halfLength: 45, halfWidth: 45 ),
			BladePart( 1, 300, 10, 520, 320, "rotor_front" ),
			BladePart( 2, 300, -320, 520, -10, "rotor_front" ),
			BladePart( 3, -60, -100, 300, 100, "rotor_front" ),
			new( "hub_rear", "rotor_rear", Box( new( -190, -45, 0 ), new( -96, 45, RotorCeiling ) ) ),
			BladePart( 4, -141, 10, 80, 320, "rotor_rear" ),
			BladePart( 5, -141, -320, 80, -10, "rotor_rear" ),
			BladePart( 6, -520, -100, -141, 100, "rotor_rear" ),
			new( "gear_fl", "wheel_fl" ),
			new( "gear_fr", "wheel_fr" ),
			new( "gear_rl", "wheel_rl" ),
			new( "gear_rr", "wheel_rr" ),
			BodyPart( "pylon", new( -300, -80, 116 ), new( -36, 80, 215 ) ),
			BodyPart( "rear", new( -300, -90, 0 ), new( 60, 90, 215 ) )
		]
	};

	/// <summary>The Mi-4. Its rotor turns clockwise, unlike those of the American helicopters.</summary>
	static AircraftShape Mi4 => new()
	{
		Airframe = BareAirframe with
		{
			Path = $"{FlyableModels}/mi4.mdl",
			Pieces = [new( $"{VehicleModels}/military_helicopter_mi4_base.mdl" ), GlassPiece( "military_helicopter_mi4_glass" )],
			ExcludedBoxes = [GondolaGunBox],
			Offset = new( 0, 0, 0.09f ),
			Mass = 5100
		},

		SpinningParts =
		[
			new( "rotor_main", new( 57.3f, -0.2f, 171 ),
				Box( new( 18, -40, 156.8f ), new( 98, 40, 186 ) ),
				Box( new( 121, -80, 136 ), new( 489, 10, 171.5f ) ),
				Box( new( -23, -432, 157 ), new( 67, -63, 175 ) ),
				Box( new( -374, -10, 171 ), new( -6, 80, 181.5f ) ),
				Box( new( 48, 63, 151 ), new( 137, 432, 174 ) ) ),
			new( "rotor_tail", new( -427.5f, -32.6f, 167.3f ), Box( new( -492, -38.4f, 96 ), new( -411, -29.3f, 204 ) ) ),
			SpinningWheel( "wheel_fl", new( 177.2f, 28, 7.85f ), radius: 7.85f, halfWidth: 3.6f ),
			SpinningWheel( "wheel_fr", new( 177.2f, -28, 7.85f ), radius: 7.85f, halfWidth: 3.6f ),
			SpinningWheel( "wheel_rl", new( 25, 74.6f, 13.7f ), radius: 13.6f, halfWidth: 5.5f ),
			SpinningWheel( "wheel_rr", new( 25, -74.6f, 13.7f ), radius: 13.6f, halfWidth: 5.5f )
		],

		BreakawayParts =
		[
			HubPart( "hub", "rotor_main", x: 57.3f, y: 0, halfLength: 42, halfWidth: 42 ),
			BladePart( 1, 99, -100, 520, 60 ),
			BladePart( 2, -60, -460, 99, -42 ),
			BladePart( 3, -400, -60, 15, 100 ),
			BladePart( 4, 15, 42, 180, 460 ),
			new( "tail_rotor", "rotor_tail" ),
			new( "wheel_fl", "wheel_fl" ),
			new( "wheel_fr", "wheel_fr" ),
			new( "gear_l", "wheel_rl" ),
			new( "gear_r", "wheel_rr" ),
			.. BodyPartPair( "strut", new( -10, 47, 0 ), new( 80, 90, 80 ) ),
			BodyPart( "tail", new( -460, -40, 55 ), new( -372, 40, 215 ) ),
			BodyPart( "boom", new( -380, -50, 60 ), new( -110, 50, 215 ) )
		]
	};

	/// <summary>The gun in the gondola under the Mi-4. It is left out of the helicopter, and has a model of its own.</summary>
	static BBox GondolaGunBox => Box( new( 157.5f, -1.2f, 25.5f ), new( 193, 1.2f, 30 ) );
}
