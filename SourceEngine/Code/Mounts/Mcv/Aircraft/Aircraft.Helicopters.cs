using Source1.Mcv;

namespace Source1.Mcv;

/// <summary>The helicopters that an addon can make fly.</summary>
public sealed partial class MilitaryConflictVietnam
{
	const string CobraModel = $"{VehicleModels}/military_helicopter_ah1_cobra.mdl";

	/// <summary>
	/// The UH-1 Huey, a helicopter, with its doors open. The game's files call it a UH-2. Its blades are as long as the real one's.
	/// </summary>
	static AircraftShape Huey => new()
	{
		Whole = Airframe( $"{Flyable}/uh1.mdl", 90, 0.56f, 2365,
			new VehicleShape.Piece( $"{VehicleModels}/military_helicopter_uh2_base_open.mdl" ) ),

		Rotors =
		[
			new( "rotor_main", new( 52.7f, 0, 167 ),
				// The blades and the bar over them, the mast, and the links down to the plate that tilts the blades.
				new( new Vector3( -241.2f, -62, 132.85f ), new Vector3( 347, 62, 177 ) ),
				new( new Vector3( 49.5f, -3.4f, 99 ), new Vector3( 56, 3.4f, 175 ) ),
				new( new Vector3( 44, -10, 121.2f ), new Vector3( 61.1f, 10, 177 ) ) ),
			new( "rotor_tail", new( -292.9f, 15.8f, 148.6f ),
				new BBox( new Vector3( -346, 12.7f, 129 ), new Vector3( -240, 20.1f, 168 ) ) )
		],

		Parts =
		[
			Hub( "rotor_main", 52.7f, 0, 35, 70 ),
			Blade( 1, 52.7f, -100, 400, 100 ),
			Blade( 2, -300, -100, 52.7f, 100 ),
			new( "tail_rotor", "rotor_tail" ),
			.. Skids( -40, 24, 180, 70, 14 ),
			BodyPart( "stab_l", -240, 14, 55, -160, 80, 90 ),
			BodyPart( "stab_r", -240, -80, 55, -160, -14, 90 ),
			BodyPart( "tail", -400, -30, 40, -230, 30, 175 ),
			BodyPart( "boom", -230, -30, 20, -88, 30, 100 )
		]
	};

	/// <summary>
	/// Where the two miniguns are under the nose of the Cobra's model. They are left out of the Cobra here, and have a model of their own.
	/// </summary>
	static readonly BBox[] ChinGuns = [Box( 147, 6.5f, 17.5f, 183, 12.5f, 33.6f ), Box( 147, -12.5f, 17.5f, 183, -6.5f, 33.6f )];

	/// <summary>The AH-1G Cobra, a helicopter. Its model is about a tenth bigger than the real one.</summary>
	static AircraftShape Cobra => new()
	{
		Whole = Airframe( $"{Flyable}/ah1.mdl", -90, 0, 2635, new( CobraModel ),
			Glass( "military_helicopter_ah1_cobra_glass" ) ) with { Omitted = ChinGuns },

		Rotors =
		[
			new( "rotor_main", new( 0, 0, 158 ), Box( -292, -22.5f, 132.5f, 292, 22.5f, 168 ) ),
			new( "rotor_tail", new( -364.6f, -18.7f, 123.1f ), Box( -414, -24, 81, -315, -16.9f, 166 ) )
		],

		Parts =
		[
			Hub( "rotor_main", 0, 0, 40, 40 ),
			Blade( 1, 0, -100, 400, 100 ),
			Blade( 2, -400, -100, 0, 100 ),
			new( "tail_rotor", "rotor_tail" ),
			.. Skids( -60, 22, 110, 60, 14 ),
			BodyPart( "wing_l", -70, 25, 14, 60, 90, 74 ),
			BodyPart( "wing_r", -70, -90, 14, 60, -25, 74 ),
			BodyPart( "stab_l", -265, 10, 35, -200, 60, 60 ),
			BodyPart( "stab_r", -265, -60, 35, -200, -10, 60 ),
			BodyPart( "tail", -450, -40, 20, -300, 40, 170 ),
			BodyPart( "boom", -300, -40, 15, -90, 40, 105 )
		]
	};

	/// <summary>The OH-6A Cayuse, a helicopter.</summary>
	static AircraftShape Cayuse => new()
	{
		Whole = Airframe( $"{Flyable}/oh6.mdl", -90, 1.65f, 557, new( $"{VehicleModels}/military_helicopter_oh6_base.mdl" ),
			Glass( "military_helicopter_oh6_glass" ) ),

		Rotors =
		[
			new( "rotor_main", new( 0, 0.2f, 110.8f ),
				Box( -179, -179, 108.2f, 179, 179, 116.2f ),
				Box( -12, -12, 99.4f, 12, 12, 116.2f ) ),
			new( "rotor_tail", new( -209.25f, 13, 69.2f ), Box( -238, 8.3f, 46, -180, 16.2f, 92 ) )
		],

		Parts =
		[
			Hub( "rotor_main", 0, 0, 16, 16 ),
			Blade( 1, 16, -45, 190, 45 ),
			Blade( 2, -45, -190, 45, -16 ),
			Blade( 3, -190, -45, -16, 45 ),
			Blade( 4, -45, 16, 45, 190 ),
			new( "tail_rotor", "rotor_tail" ),
			.. Skids( -70, 24, 95, 50, 14 ),
			BodyPart( "tail", -260, -80, 25, -188, 40, 135 ),
			BodyPart( "boom", -188, -30, 25, -80, 30, 105 )
		]
	};

	/// <summary>
	/// The CH-47 Chinook, a helicopter with two rotors. They lean ahead, the front one further. The model file has the middle of the
	/// helicopter four inches to the left.
	/// </summary>
	static AircraftShape Chinook => new()
	{
		Whole = Airframe( $"{Flyable}/ch47.mdl", 0, 0.66f, 9000, new( $"{VehicleModels}/military_helicopter_ch47_base.mdl" ),
			Glass( "military_helicopter_ch47_glass" ) ) with { Offset = new( 0, -4.1f, 0.66f ) },

		Rotors =
		[
			new( "rotor_front", new( 306.65f, 0, 168 ),
				Box( 270, -62, 160, 345, 62, 184.5f ),
				Box( 323, -309, 135.5f, 496, -31, 176 ),
				Box( 323, 31, 135.5f, 496, 309, 176 ),
				Box( -36, -15, 175.5f, 270, 23, 209.5f ) ),
			new( "rotor_rear", new( -141.1f, 0, 204.5f ),
				Box( -192, -62, 197, -100, 62, 217.5f ),
				Box( -127, -309, 187, 51, -31, 212 ),
				Box( -127, 31, 187, 51, 309, 212 ),
				Box( -486, -15, 208, -180, 23, 217.5f ) ),
			Wheel( "wheel_fl", 161, 57.9f, 13.8f, 13.5f, 9.5f ),
			Wheel( "wheel_fr", 161, -58.1f, 13.8f, 13.5f, 9.5f ),
			Wheel( "wheel_rl", -96.2f, 56.3f, 13.5f, 13.5f, 6 ),
			Wheel( "wheel_rr", -96.2f, -56.5f, 13.5f, 13.5f, 6 )
		],

		Parts =
		[
			Hub( "rotor_front", 306.65f, 0, 45, 45 ),
			Blade( 1, 300, 10, 520, 320, "rotor_front" ),
			Blade( 2, 300, -320, 520, -10, "rotor_front" ),
			Blade( 3, -60, -100, 300, 100, "rotor_front" ),
			new( "hub_rear", "rotor_rear", Box( -190, -45, 0, -96, 45, 300 ) ),
			Blade( 4, -141, 10, 80, 320, "rotor_rear" ),
			Blade( 5, -141, -320, 80, -10, "rotor_rear" ),
			Blade( 6, -520, -100, -141, 100, "rotor_rear" ),
			new( "gear_fl", "wheel_fl" ),
			new( "gear_fr", "wheel_fr" ),
			new( "gear_rl", "wheel_rl" ),
			new( "gear_rr", "wheel_rr" ),
			BodyPart( "pylon", -300, -80, 116, -36, 80, 215 ),
			BodyPart( "rear", -300, -90, 0, 60, 90, 215 )
		]
	};

	/// <summary>The Mi-4, a helicopter. Its rotor turns clockwise, unlike those of the American ones.</summary>
	static AircraftShape Mi4 => new()
	{
		Whole = Airframe( $"{Flyable}/mi4.mdl", 0, 0.09f, 5100, new( $"{VehicleModels}/military_helicopter_mi4_base.mdl" ),
			Glass( "military_helicopter_mi4_glass" ) ) with { Omitted = [GondolaGun] },

		Rotors =
		[
			new( "rotor_main", new( 57.3f, -0.2f, 171 ),
				Box( 18, -40, 156.8f, 98, 40, 186 ),
				Box( 121, -80, 136, 489, 10, 171.5f ),
				Box( -23, -432, 157, 67, -63, 175 ),
				Box( -374, -10, 171, -6, 80, 181.5f ),
				Box( 48, 63, 151, 137, 432, 174 ) ),
			new( "rotor_tail", new( -427.5f, -32.6f, 167.3f ), Box( -492, -38.4f, 96, -411, -29.3f, 204 ) ),
			Wheel( "wheel_fl", 177.2f, 28, 7.85f, 7.85f, 3.6f ),
			Wheel( "wheel_fr", 177.2f, -28, 7.85f, 7.85f, 3.6f ),
			Wheel( "wheel_rl", 25, 74.6f, 13.7f, 13.6f, 5.5f ),
			Wheel( "wheel_rr", 25, -74.6f, 13.7f, 13.6f, 5.5f )
		],

		Parts =
		[
			Hub( "rotor_main", 57.3f, 0, 42, 42 ),
			Blade( 1, 99, -100, 520, 60 ),
			Blade( 2, -60, -460, 99, -42 ),
			Blade( 3, -400, -60, 15, 100 ),
			Blade( 4, 15, 42, 180, 460 ),
			new( "tail_rotor", "rotor_tail" ),
			new( "wheel_fl", "wheel_fl" ),
			new( "wheel_fr", "wheel_fr" ),
			new( "gear_l", "wheel_rl" ),
			new( "gear_r", "wheel_rr" ),
			BodyPart( "strut_l", -10, 47, 0, 80, 90, 80 ),
			BodyPart( "strut_r", -10, -90, 0, 80, -47, 80 ),
			BodyPart( "tail", -460, -40, 55, -372, 40, 215 ),
			BodyPart( "boom", -380, -50, 60, -110, 50, 215 )
		]
	};

	/// <summary>
	/// Where the gun in the gondola under the Mi-4 is. It is left out of the helicopter here, and has a model of its own.
	/// </summary>
	static BBox GondolaGun => Box( 157.5f, -1.2f, 25.5f, 193, 1.2f, 30 );
}
