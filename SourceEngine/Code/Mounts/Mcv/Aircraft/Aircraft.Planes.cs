namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	const string PhantomModel = $"{VehicleModels}/plane_f4_phantom_ground.mdl";

	/// <summary>The A-1H Skyraider, a plane with one propeller, at three quarters of its real size.</summary>
	static AircraftShape Skyraider => new()
	{
		Airframe = BareAirframe with
		{
			Path = $"{FlyableModels}/a1.mdl",
			Pieces = [new( $"{VehicleModels}/military_aircraft_a-1_open2.mdl" ), GlassPiece( "military_aircraft_a-1_glass" )],
			Yaw = 180,
			Offset = new( 0, 0, 0.39f ),
			Mass = 5429
		},

		SpinningParts =
		[
			new( "prop", new( 121.5f, 0, 88.2f ), Box( new( 115.8f, -45.5f, 43.6f ), new( 136.2f, 45.5f, 132.6f ) ) ),
			SpinningWheel( "wheel_l", new( 63.3f, 63.2f, 11.15f ), radius: 11.1f, halfWidth: 5.5f ),
			SpinningWheel( "wheel_r", new( 63.3f, -63.2f, 11.15f ), radius: 11.1f, halfWidth: 5.5f ),
			SpinningWheel( "wheel_tail", new( -118.9f, 0, 3.97f ), radius: 3.5f, halfWidth: 2 )
		],

		BreakawayParts =
		[
			new( "prop", "prop" ),
			new( "gear_l", "wheel_l" ),
			new( "gear_r", "wheel_r" ),
			new( "wheel_tail", "wheel_tail" ),
			BodyPart( "nose", new( 70, -28, 45 ), new( 140, 28, 140 ) ),
			.. BodyPartPair( "wing_outer", new( -60, 85, 20 ), new( 90, 240, 110 ) ),
			.. BodyPartPair( "wing", new( -60, 24, 0 ), new( 110, 85, 100 ) ),
			.. BodyPartPair( "stab", new( -215, 15, 35 ), new( -130, 100, 62 ) ),
			BodyPart( "tail", new( -230, -20, 0 ), new( -140, 20, 120 ) ),
			BodyPart( "boom", new( -140, -30, 0 ), new( -75, 30, 125 ) )
		]
	};

	/// <summary>The F-4 Phantom, somewhat smaller than the real one.</summary>
	static AircraftShape Phantom => new()
	{
		Airframe = BareAirframe with
		{
			Path = $"{FlyableModels}/f4.mdl",
			Pieces = [new( PhantomModel )],
			Offset = new( 0, 0, 0.47f ),
			Mass = 13757
		},

		SpinningParts =
		[
			SpinningWheel( "wheel_l", new( -122.8f, 97.8f, 14.2f ), radius: 14.1f, halfWidth: 5.2f ),
			SpinningWheel( "wheel_r", new( -122.8f, -97.8f, 14.2f ), radius: 14.1f, halfWidth: 5.2f ),
			new( "wheel_nose", new( 147.4f, 0, 8.6f ),
				Box( new( 138.8f, -8.5f, 0 ), new( 156, -1.7f, 17.1f ) ),
				Box( new( 138.8f, 1.7f, 0 ), new( 156, 8.5f, 17.1f ) ) )
		],

		BreakawayParts =
		[
			new( "wheel_l", "wheel_l" ),
			new( "wheel_r", "wheel_r" ),
			new( "gear_nose", "wheel_nose" ),
			BodyPart( "nose", new( 150, -40, 30 ), new( 270, 40, 110 ) ),
			.. BodyPartPair( "wing_outer", new( -300, 142, 10 ), new( 60, 230, 85 ) ),
			.. BodyPartPair( "wing", new( -262, 47, 0 ), new( 60, 142, 80 ) ),
			.. BodyPartPair( "stab", new( -430, 20, 60 ), new( -315, 100, 96 ) ),
			BodyPart( "fin", new( -430, -6, 122 ), new( -235, 6, 200 ) ),
			BodyPart( "aft", new( -430, -60, 0 ), new( -175, 60, 200 ) )
		]
	};

	/// <summary>The C-123 Provider, a plane with two propellers.</summary>
	static AircraftShape Provider => new()
	{
		Airframe = BareAirframe with
		{
			Path = $"{FlyableModels}/c123.mdl",
			Pieces = [new( $"{VehicleModels}/plane_c123b.mdl" ), GlassPiece( "plane_c123b_glass" )],
			Yaw = 180,
			Mass = 16042
		},

		SpinningParts =
		[
			new( "prop_l", new( 112.5f, 192.5f, 134.4f ), Box( new( 107, 100, 42 ), new( 128.6f, 285, 227 ) ) ),
			new( "prop_r", new( 112.5f, -192.5f, 134.4f ), Box( new( 107, -285, 42 ), new( 128.6f, -100, 227 ) ) ),
			SpinningWheel( "wheel_l", new( -78.5f, 70.5f, 18.3f ), radius: 18.3f, halfWidth: 7.5f ),
			SpinningWheel( "wheel_r", new( -78.5f, -70.5f, 18.3f ), radius: 18.3f, halfWidth: 7.5f ),
			new( "wheel_nose", new( 215.6f, 0, 11.9f ),
				Box( new( 203.4f, -12.2f, 0 ), new( 227.8f, -2.9f, 24.2f ) ),
				Box( new( 203.4f, 2.9f, 0 ), new( 227.8f, 12.2f, 24.2f ) ) )
		],

		BreakawayParts =
		[
			new( "prop_l", "prop_l" ),
			new( "prop_r", "prop_r" ),
			new( "gear_l", "wheel_l" ),
			new( "gear_r", "wheel_r" ),
			new( "gear_nose", "wheel_nose" ),
			.. BodyPartPair( "wing_outer", new( -230, 290, 60 ), new( 130, 680, 210 ) ),
			.. BodyPartPair( "wing", new( -230, 88, 40 ), new( 130, 290, 215 ) ),
			.. BodyPartPair( "stab", new( -680, 14, 165 ), new( -465, 230, 205 ) ),
			BodyPart( "tail", new( -680, -60, 80 ), new( -430, 60, 380 ) ),
			BodyPart( "aft", new( -430, -100, 0 ), new( -125, 100, 380 ) )
		]
	};
}
