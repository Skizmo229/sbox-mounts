using Source1.Mcv;

namespace Source1.Mcv;

/// <summary>The planes that an addon can make fly.</summary>
public sealed partial class MilitaryConflictVietnam
{
	const string PhantomModel = $"{VehicleModels}/plane_f4_phantom_ground.mdl";

	/// <summary>The A-1H Skyraider, a plane with one propeller, at three quarters of its real size.</summary>
	static AircraftShape Skyraider => new()
	{
		Whole = Airframe( $"{Flyable}/a1.mdl", 180, 0.39f, 5429, new( $"{VehicleModels}/military_aircraft_a-1_open2.mdl" ),
			Glass( "military_aircraft_a-1_glass" ) ),

		Rotors =
		[
			new( "prop", new( 121.5f, 0, 88.2f ), Box( 115.8f, -45.5f, 43.6f, 136.2f, 45.5f, 132.6f ) ),
			Wheel( "wheel_l", 63.3f, 63.2f, 11.15f, 11.1f, 5.5f ),
			Wheel( "wheel_r", 63.3f, -63.2f, 11.15f, 11.1f, 5.5f ),
			Wheel( "wheel_tail", -118.9f, 0, 3.97f, 3.5f, 2 )
		],

		Parts =
		[
			new( "prop", "prop" ),
			new( "gear_l", "wheel_l" ),
			new( "gear_r", "wheel_r" ),
			new( "wheel_tail", "wheel_tail" ),
			BodyPart( "nose", 70, -28, 45, 140, 28, 140 ),
			BodyPart( "wing_outer_l", -60, 85, 20, 90, 240, 110 ),
			BodyPart( "wing_outer_r", -60, -240, 20, 90, -85, 110 ),
			BodyPart( "wing_l", -60, 24, 0, 110, 85, 100 ),
			BodyPart( "wing_r", -60, -85, 0, 110, -24, 100 ),
			BodyPart( "stab_l", -215, 15, 35, -130, 100, 62 ),
			BodyPart( "stab_r", -215, -100, 35, -130, -15, 62 ),
			BodyPart( "tail", -230, -20, 0, -140, 20, 120 ),
			BodyPart( "boom", -140, -30, 0, -75, 30, 125 )
		]
	};

	/// <summary>The F-4 Phantom, a plane, somewhat smaller than the real one.</summary>
	static AircraftShape Phantom => new()
	{
		Whole = Airframe( $"{Flyable}/f4.mdl", 0, 0.47f, 13757, new VehicleShape.Piece( PhantomModel ) ),

		Rotors =
		[
			Wheel( "wheel_l", -122.8f, 97.8f, 14.2f, 14.1f, 5.2f ),
			Wheel( "wheel_r", -122.8f, -97.8f, 14.2f, 14.1f, 5.2f ),
			new( "wheel_nose", new( 147.4f, 0, 8.6f ),
				Box( 138.8f, -8.5f, 0, 156, -1.7f, 17.1f ),
				Box( 138.8f, 1.7f, 0, 156, 8.5f, 17.1f ) )
		],

		Parts =
		[
			new( "wheel_l", "wheel_l" ),
			new( "wheel_r", "wheel_r" ),
			new( "gear_nose", "wheel_nose" ),
			BodyPart( "nose", 150, -40, 30, 270, 40, 110 ),
			BodyPart( "wing_outer_l", -300, 142, 10, 60, 230, 85 ),
			BodyPart( "wing_outer_r", -300, -230, 10, 60, -142, 85 ),
			BodyPart( "wing_l", -262, 47, 0, 60, 142, 80 ),
			BodyPart( "wing_r", -262, -142, 0, 60, -47, 80 ),
			BodyPart( "stab_l", -430, 20, 60, -315, 100, 96 ),
			BodyPart( "stab_r", -430, -100, 60, -315, -20, 96 ),
			BodyPart( "fin", -430, -6, 122, -235, 6, 200 ),
			BodyPart( "aft", -430, -60, 0, -175, 60, 200 )
		]
	};

	/// <summary>The C-123 Provider, a plane with two propellers.</summary>
	static AircraftShape Provider => new()
	{
		Whole = Airframe( $"{Flyable}/c123.mdl", 180, 0, 16042, new( $"{VehicleModels}/plane_c123b.mdl" ), Glass( "plane_c123b_glass" ) ),

		Rotors =
		[
			new( "prop_l", new( 112.5f, 192.5f, 134.4f ), Box( 107, 100, 42, 128.6f, 285, 227 ) ),
			new( "prop_r", new( 112.5f, -192.5f, 134.4f ), Box( 107, -285, 42, 128.6f, -100, 227 ) ),
			Wheel( "wheel_l", -78.5f, 70.5f, 18.3f, 18.3f, 7.5f ),
			Wheel( "wheel_r", -78.5f, -70.5f, 18.3f, 18.3f, 7.5f ),
			new( "wheel_nose", new( 215.6f, 0, 11.9f ),
				Box( 203.4f, -12.2f, 0, 227.8f, -2.9f, 24.2f ),
				Box( 203.4f, 2.9f, 0, 227.8f, 12.2f, 24.2f ) )
		],

		Parts =
		[
			new( "prop_l", "prop_l" ),
			new( "prop_r", "prop_r" ),
			new( "gear_l", "wheel_l" ),
			new( "gear_r", "wheel_r" ),
			new( "gear_nose", "wheel_nose" ),
			BodyPart( "wing_outer_l", -230, 290, 60, 130, 680, 210 ),
			BodyPart( "wing_outer_r", -230, -680, 60, 130, -290, 210 ),
			BodyPart( "wing_l", -230, 88, 40, 130, 290, 215 ),
			BodyPart( "wing_r", -230, -290, 40, 130, -88, 215 ),
			BodyPart( "stab_l", -680, 14, 165, -465, 230, 205 ),
			BodyPart( "stab_r", -680, -230, 165, -465, -14, 205 ),
			BodyPart( "tail", -680, -60, 80, -430, 60, 380 ),
			BodyPart( "aft", -430, -100, 0, -125, 100, 380 )
		]
	};
}
