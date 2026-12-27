using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>How far the keel is below the origin of the sampan's model, in inches.</summary>
	const float SampanKeelDepth = 18.66f;

	/// <summary>
	/// A sampan: a wooden river boat with a roof of woven bamboo over its middle, as the Viet Cong moved troops and supplies in through the
	/// delta. It is 37 ft long and 8 ft wide.
	/// </summary>
	/// <remarks>
	/// <para>Nothing in the game makes it go, so it is rowed as many were: by one who stands at the stern and faces ahead, pushing two
	/// crossed oars.</para>
	/// <para>Estimates, as no figures for these boats were found: the power is what a rower keeps up, the speed what that makes of a heavy
	/// hull this long, and the weight that of its planks and load.</para>
	/// </remarks>
	static VehicleDefinition Sampan => new()
	{
		Name = "boat_sampan",
		Title = "Sampan",

		Shape = new()
		{
			Path = $"{DrivableModels}/vietnam_wood_boat.mdl",
			// The last two are the pins that the oars rest on.
			Pieces = [.. ModelPieces( "vietnam_wood_boat", [""] ), TholePin( 35.9f ), TholePin( -35.9f )],
			// The higher end, with the post, is the bow. The lower and wider one is the stern.
			Offset = new( 0, 0, SampanKeelDepth ),

			Mass = 1100,
			// Bullets go through the planks.
			Health = 600,
			BulletDamageScale = 1,
			Wreck = CharredWreck( "vietnam_wood_boat" ),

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
					new( -192, 18.9f, 7, 23 ),
					new( -160, 5.7f, 29, 23.3f ),
					new( -128, 1.9f, 39, 27 ),
					new( -96, 0.7f, 39, 25.3f ),
					new( -64, 0.7f, 39, 24.8f ),
					new( -32, 0.7f, 37, 22 ),
					new( 0, 0.6f, 37, 21.5f ),
					new( 32, 0.6f, 37, 21.4f ),
					new( 64, 0.9f, 39, 25.4f ),
					new( 96, 1.7f, 39, 26.8f ),
					new( 128, 3.2f, 37, 27.9f ),
					new( 160, 6.1f, 29, 24.8f ),
					new( 192, 10.9f, 17, 22.2f ),
					new( 224, 23.8f, 3, 25.6f )
				],
				Nozzles = [],
				Intake = Vector3.Zero,
				// Long and slim, with a round bottom and no keel.
				IsPlaningHull = false,
				LateralDragScale = 0.4f
			},

			Oars = new()
			{
				Path = $"{DrivableModels}/vietnam_wood_boat_oar.mdl",
				// The shaft is the pole along the top of the roof, and the blade a plank of the deck at the stern. These boxes fit the two
				// closely, as the oar is laid out by them.
				Shaft = Box( new( -51.25f, -0.87f, 88.3f ), new( 104.75f, 1.53f, 90.83f ) ),
				Blade = Box( new( -189.41f, -24.705f, 35.695f ), new( -151.81f, -16.46f, 36.468f ) ),
				Thole = new( -173.5f, 35.9f, 53 ),
				Handle = new( -170.5f, -7.5f, 86 ),
				RightHandOffset = new( -5, 0, -2 )
			},

			// In the air between the rower's hands. There is no steering wheel.
			SteeringWheel = new( -176, 0, 80 ),
			SteeringWheelRadius = 0.5f
		},

		MassCenter = new( -5, 0, 24 ),
		Horsepower = 0.2f,
		MaxRpm = 30,
		ShiftRpm = 30,

		// What one rower makes of this hull. Going backwards, that is a third.
		TopSpeedMph = 3,
		ReverseSpeedMph = 1,
		// Most of the drag is the roof's.
		DragArea = 3,
		TurningCircleFeet = 0,

		Oars = new() { PowerWatts = 150, StrokeRate = 30, Sweep = 10, Lift = 15, DraftFeet = 1 },

		RoofHeight = 91,
		IsOpenTopped = true,
		// On the deck at the stern, just behind the pole across it, which is as low as the rower's shins.
		Driver = StandingSeat( -182, 0, 36.46f ),
		Passengers =
		[
			// On the floor under the roof and behind it, with their backs to the sides.
			.. new[] { -25f, 25, 75, -100 }.SelectMany( x => SeatPair( Seat.OnFloor( x, 28, 19.9f, -90 ) ) ),
			// On the edge of the deck at the bow, facing back.
			Seat.On( 162, 0, 32.2f, 19.9f, yaw: 180 )
		],

		Headlight = new( 200, 0, 40 ),
		HasNoLights = true
	};

	/// <summary>
	/// The sampan with a long-tail motor on a post at its stern, as the Mekong's boats came to have: an engine that swings round to steer,
	/// with its propeller on a long shaft out behind, just under the surface (https://en.wikipedia.org/wiki/Long-tail_boat).
	/// </summary>
	/// <remarks>
	/// <para>Real ones were built from whatever engine there was. The game has none for a boat, so this one is a moped's, made bigger, with
	/// a fan's blades for the propeller.</para>
	/// <para>Estimates: 7 hp, which small long-tail motors have, and the speed that it makes of this hull.</para>
	/// </remarks>
	static VehicleDefinition LongTailSampan => Sampan with
	{
		Name = "boat_sampan_longtail",
		Title = "Sampan (long-tail)",

		Shape = Sampan.Shape with
		{
			Path = $"{DrivableModels}/vietnam_wood_boat_longtail.mdl",
			Pieces =
			[
				.. ModelPieces( "vietnam_wood_boat", [""] ),
				SampanPiece( "models/props_mekong/wood_beam_128.mdl", anchor: Vector3.Zero,
					scale: new Vector3( 0.6f, 0.6f, 0.27755f ),
					angles: default, position: new( -184, 0, 0.5f ) ),
				// The fuel can, with its cap toward the motor.
				SampanPiece( "models/props_industrial/jerrycan_1.mdl", anchor: new( 0, 0.042f, -15.009f ), scale: Vector3.One,
					angles: new( 0, -90, 0 ), position: new( -150, 24, 0.5f ) ) with { IsSolid = false }
			],

			Mass = 1180,
			Hull = Sampan.Shape.Hull with { Nozzles = [LongTailPropellerHub], Intake = LongTailPropellerHub },
			Oars = null,

			LongTailMotor = new()
			{
				Path = $"{DrivableModels}/vietnam_wood_boat_longtail_motor.mdl",
				PropellerPath = $"{DrivableModels}/vietnam_wood_boat_longtail_propeller.mdl",
				// The engine with its crankshaft out the back, the shaft from there at 25 degrees down, the tiller, its grip, and the plate
				// that all of these turn on.
				Pieces =
				[
					SampanPiece( "models/props_industrial/workshop_moped_engine.mdl", anchor: new( -4.25f, 3.3f, -2.25f ), scale: 1.6f,
						angles: new( 0, 90, -25 ), position: new( -186, 0, 42 ) ),
					SampanPiece( "models/props_vehicles/workshop_vehicle_parts_06.mdl", anchor: new( -24.544f, 0.078f, 1.305f ),
						scale: new Vector3( 2.62295f, 0.7f, 0.7f ),
						angles: new( 25, 180, 0 ), position: new( -187.813f, 0, 41.155f ) ),
					SampanPiece( "models/props_mekong/wood_beam_128.mdl", anchor: Vector3.Zero,
						scale: new Vector3( 0.28f, 0.28f, 0.328125f ),
						angles: new( 0, 90, 65 ), position: new( -176.429f, 0, 46.463f ) ),
					SampanPiece( "models/props_mekong/wood_beam_128.mdl", anchor: new( 0, 0, 64 ),
						scale: new Vector3( 0.25f, 0.25f, 0.109375f ),
						angles: new( 0, 0, -90 ), position: new( -139.271f, 0, 63.79f ) ),
					SampanPiece( "models/props_vehicles/workshop_vehicle_parts_09.mdl", anchor: new( 0, 0, 12.711f ), scale: 0.22f,
						angles: default, position: new( -184, 0, 38.781f ) )
				],
				Propeller = SampanPiece( "models/props_interior/table_rotating_fan.mdl", anchor: new( -0.15f, 1, 5.05f ), scale: 0.95f,
					angles: new( 0, 90, -25 ), position: new( -302.007f, 0, -12.095f ), bone: "Bone001" ),
				Pivot = new( -184, 0, 38.781f + SampanKeelDepth ),
				PropellerCenter = LongTailPropellerHub,
				ShaftDirection = new( -0.9063f, 0, -0.4226f ),
				LeftHand = new( -139.27f, 5, 63.79f + SampanKeelDepth ),
				RightHand = new( -139.27f, -5, 63.79f + SampanKeelDepth ),
				// From under the back of the cylinder, where a carburetor would be, to the can's cap. It is black rubber, 3/4 in across.
				FuelHose = new(
					Start: new( -181.32f, 9.23f, 50.7f + SampanKeelDepth ),
					StartDirection: new( -0.27f, -0.769f, 0.579f ),
					End: new( -156.39f, 22.46f, 27.87f + SampanKeelDepth ),
					EndDirection: new( -0.447f, 0, 0.894f ),
					Length: 42,
					Thickness: 0.75f,
					Color: new Color( 0.05f, 0.05f, 0.048f ) )
			}
		},

		MassCenter = new( -12, 0, 25 ),
		Horsepower = 7,
		MaxRpm = 3600,
		ShiftRpm = 3600,
		IdleRpm = 1000,
		Cylinders = 1,

		TopSpeedMph = 6.5f,
		ReverseSpeedMph = 2,

		// There is no gear for going astern. Swung across, the propeller still pulls the boat back a little.
		Jets = new()
		{
			EngineCount = 1,
			PumpFlow = 0.3f,
			PumpEfficiency = 0.6f,
			MaxDeflection = 30,
			AsternThrustFraction = 0.3f,
			DraftFeet = 1,
			CanTurnInPlace = false,
			DriveFact = "A propeller on a long shaft, swung round to steer",
			StoppingFact = "A few boat lengths",
			TurningFact = "In about one and a half of its lengths"
		},

		Oars = null,

		// Beside the tiller, on the deck at the stern. The driver walks the tiller round there.
		Driver = StandingSeat( -156, -12, 36.46f ),

		// The port on the front of the engine's cylinder, which stands out to the left of the post.
		Exhaust = new( new( -182.15f, 16.43f, 47.41f + SampanKeelDepth ), new( 0.283f, 0.779f, -0.56f ) )
	};

	/// <summary>On the boat, whose keel is at a height of zero.</summary>
	static readonly Vector3 LongTailPropellerHub = new( -302.007f, 0, -12.095f + SampanKeelDepth );

	/// <summary>A pin for an oar to rest on, standing on the post at the end of the pole across the stern.</summary>
	static VehicleShape.Piece TholePin( float y ) => SampanPiece( "models/props_mekong/wood_beam_128.mdl", anchor: Vector3.Zero,
		scale: new Vector3( 0.25f, 0.25f, 6 / 128f ),
		angles: default, position: new( -173.5f, y, 45.8f - SampanKeelDepth ) ) with { IsSolid = false };

	/// <summary>A model from elsewhere in the game, put on the sampan by one point of it.</summary>
	/// <param name="anchor">Point of the model that goes to the position, and that it is turned and scaled about.</param>
	/// <param name="position">In the space of the sampan's own model, whose origin is above the keel.</param>
	/// <param name="bone">The only bone whose parts are used, or null for the whole model.</param>
	static VehicleShape.Piece SampanPiece(
		string path, Vector3 anchor, Vector3 scale, Angles angles, Vector3 position, string bone = null ) => new(
		path,
		Position: position + Vector3.Up * SampanKeelDepth - angles.ToRotation() * (anchor * scale),
		Orientation: angles,
		Scale: scale,
		IncludedBones: bone is null ? null : [bone] );
}
