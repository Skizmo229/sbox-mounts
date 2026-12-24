using Source1.Mcv;
using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

/// <summary>The sampan, rowed and with a long-tail motor.</summary>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>
	/// A sampan: a wooden river boat with a roof of woven bamboo over its middle, as the Viet Cong moved troops and supplies in through the
	/// delta. It is 37 ft long and 8 ft wide.
	/// </summary>
	/// <remarks>
	/// <para>Nothing in the game makes it go, so it is rowed as many were: by one who stands at the stern and faces ahead, pushing two
	/// crossed oars.</para>
	/// <para>Estimates, as no figures for these boats were found: its power is what a rower keeps up, its speed what that makes of a heavy
	/// hull this long, and its weight that of its planks and load.</para>
	/// </remarks>
	static VehicleDefinition Sampan => new()
	{
		Name = "boat_sampan",
		Title = "Sampan",

		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/vietnam_wood_boat.mdl",
			// The last two are the pins that the oars rest on, on the posts at the ends of the pole across the stern.
			Pieces = [.. Parts( "vietnam_wood_boat", [""] ), Thole( 35.9f ), Thole( -35.9f )],
			// The boat's higher end, with the post, is the bow. The lower and wider one is the stern.
			Offset = new( 0, 0, SampanKeel ),

			Mass = 1100,
			// Bullets go through the planks.
			Health = 600,
			BulletDamage = 1,
			Wreck = Charred( "vietnam_wood_boat" ),

			Clearance = 0,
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
				// The hull is long and slim, with a round bottom and no keel.
				Skims = false,
				Grip = 0.4f
			},

			Oars = new()
			{
				Path = $"{VehicleModels}/drivable/vietnam_wood_boat_oar.mdl",
				// The shaft of an oar is the pole along the top of the roof, and its blade a plank of the deck at the stern. These boxes
				// fit the two closely, as the oar is laid out by them.
				Shaft = new BBox( new Vector3( -51.25f, -0.87f, 88.3f ), new Vector3( 104.75f, 1.53f, 90.83f ) ),
				Blade = new BBox( new Vector3( -189.41f, -24.705f, 35.695f ), new Vector3( -151.81f, -16.46f, 36.468f ) ),
				Thole = new( -173.5f, 35.9f, 53 ),
				Handle = new( -170.5f, -7.5f, 86 ),
				Apart = new( -5, 0, -2 )
			},

			// A sampan has no steering wheel. This is in the air between the rower's hands.
			SteeringWheel = new( -176, 0, 80 ),
			SteeringColumn = new( 1, 0, 0 ),
			SteeringWheelRadius = 0.5f
		},

		MassCenter = new( -5, 0, 24 ),
		Horsepower = 0.2f,
		MaxRpm = 30,
		ShiftRpm = 30,
		Oars = new() { Watts = 150, StrokeRate = 30, Sweep = 10, Lift = 15, Draft = 1 },

		// What one rower makes of this hull. Going backwards, the rower makes a third of that.
		TopSpeed = 3,
		ReverseSpeed = 1,
		// Most of the drag is the roof's.
		DragArea = 3,

		// A boat doesn't use these, but they have to be set.
		Gears = [1],
		AxleRatio = 1,
		TyreRadius = 2,
		TurningCircle = 0,
		Braking = 0,

		Roof = 91,
		IsOpen = true,
		IsDark = true,
		// The rower stands on the deck at the stern, just behind the pole across it, which is as low as the rower's shins.
		Driver = Standing( -182, 0, 36.46f ),

		Passengers =
		[
			// On the floor under the roof and behind it, with their backs to the sides.
			Seat.OnFloor( -25, 28, 19.9f, -90 ),
			Seat.OnFloor( -25, -28, 19.9f, 90 ),
			Seat.OnFloor( 25, 28, 19.9f, -90 ),
			Seat.OnFloor( 25, -28, 19.9f, 90 ),
			Seat.OnFloor( 75, 28, 19.9f, -90 ),
			Seat.OnFloor( 75, -28, 19.9f, 90 ),
			Seat.OnFloor( -100, 28, 19.9f, -90 ),
			Seat.OnFloor( -100, -28, 19.9f, 90 ),
			// On the edge of the deck at the bow, facing back.
			Seat.On( 162, 0, 32.2f, 19.9f, yaw: 180 )
		],

		Headlight = new( 200, 0, 40 )
	};

	/// <summary>
	/// The sampan with a long-tail motor on a post at its stern, as the Mekong's boats came to have: an engine that swings round to steer,
	/// with its propeller on a long shaft out behind, just under the surface (https://en.wikipedia.org/wiki/Long-tail_boat).
	/// </summary>
	/// <remarks>
	/// <para>Real ones were built from whatever engine there was. The game has none for a boat, so this one is a moped's, made bigger, with
	/// a fan's blades for the propeller.</para>
	/// <para>Its 7 hp is what small long-tail motors have, and its speed is what that makes of this hull.</para>
	/// </remarks>
	static VehicleDefinition LongTailSampan => Sampan with
	{
		Name = "boat_sampan_longtail",
		Title = "Sampan (long-tail)",

		Shape = Sampan.Shape with
		{
			Path = $"{VehicleModels}/drivable/vietnam_wood_boat_longtail.mdl",

			Pieces =
			[
				.. Parts( "vietnam_wood_boat", [""] ),
				Kit( "models/props_mekong/wood_beam_128.mdl", point: Vector3.Zero,
					scale: new Vector3( 0.6f, 0.6f, 0.27755f ),
					turn: default, at: new( -184, 0, 0.5f ) ),
				// The fuel can, with its cap toward the motor, which draws from it.
				Kit( "models/props_industrial/jerrycan_1.mdl", point: new( 0, 0.042f, -15.009f ), scale: Vector3.One,
					turn: new( 0, -90, 0 ), at: new( -150, 24, 0.5f ) ) with { Solid = false }
			],

			Mass = 1180,
			Hull = Sampan.Shape.Hull with { Nozzles = [LongTailHub], Intake = LongTailHub },
			Oars = null,

			Motor = new()
			{
				Path = $"{VehicleModels}/drivable/vietnam_wood_boat_longtail_motor.mdl",
				PropellerPath = $"{VehicleModels}/drivable/vietnam_wood_boat_longtail_propeller.mdl",

				// The engine with its crankshaft out the back, the shaft from the crankshaft at 25 degrees down, the tiller, its grip, and
				// the plate that all of these turn on.
				Pieces =
				[
					Kit( "models/props_industrial/workshop_moped_engine.mdl", point: new( -4.25f, 3.3f, -2.25f ), scale: 1.6f,
						turn: new( 0, 90, -25 ), at: new( -186, 0, 42 ) ),
					Kit( "models/props_vehicles/workshop_vehicle_parts_06.mdl", point: new( -24.544f, 0.078f, 1.305f ),
						scale: new Vector3( 2.62295f, 0.7f, 0.7f ),
						turn: new( 25, 180, 0 ), at: new( -187.813f, 0, 41.155f ) ),
					Kit( "models/props_mekong/wood_beam_128.mdl", point: Vector3.Zero,
						scale: new Vector3( 0.28f, 0.28f, 0.328125f ),
						turn: new( 0, 90, 65 ), at: new( -176.429f, 0, 46.463f ) ),
					Kit( "models/props_mekong/wood_beam_128.mdl", point: new( 0, 0, 64 ),
						scale: new Vector3( 0.25f, 0.25f, 0.109375f ),
						turn: new( 0, 0, -90 ), at: new( -139.271f, 0, 63.79f ) ),
					Kit( "models/props_vehicles/workshop_vehicle_parts_09.mdl", point: new( 0, 0, 12.711f ), scale: 0.22f, turn: default,
						at: new( -184, 0, 38.781f ) )
				],

				Propeller = Kit( "models/props_interior/table_rotating_fan.mdl", point: new( -0.15f, 1, 5.05f ), scale: 0.95f,
					turn: new( 0, 90, -25 ), at: new( -302.007f, 0, -12.095f ), bone: "Bone001" ),
				Pivot = new( -184, 0, 38.781f + SampanKeel ),
				Hub = LongTailHub,
				Shaft = new( -0.9063f, 0, -0.4226f ),
				LeftHand = new( -139.27f, 5, 63.79f + SampanKeel ),
				RightHand = new( -139.27f, -5, 63.79f + SampanKeel ),
				// The fuel hose goes from under the back of the cylinder, where a carburetor would be, to the can's cap. It is black
				// rubber, 3/4 in across.
				Fuel = new( Start: new( -181.32f, 9.23f, 50.7f + SampanKeel ), Leaving: new( -0.27f, -0.769f, 0.579f ),
					End: new( -156.39f, 22.46f, 27.87f + SampanKeel ), Entering: new( -0.447f, 0, 0.894f ), Length: 42, Thickness: 0.75f,
					Color: new Color( 0.05f, 0.05f, 0.048f ) )
			}
		},

		MassCenter = new( -12, 0, 25 ),
		Horsepower = 7,
		MaxRpm = 3600,
		Cylinders = 1,
		IdleRpm = 1000,
		ShiftRpm = 3600,
		Oars = null,

		// The motor has no gear for going astern. Swung across, the propeller still pulls the boat back a little.
		Jets = new()
		{
			Engines = 1,
			Flow = 0.3f,
			PumpShare = 0.6f,
			Deflection = 30,
			Draft = 1,
			Astern = 0.3f,
			TurnsWhereItIs = false,
			Kind = "A propeller on a long shaft, swung round to steer",
			Stopping = "A few boat lengths",
			Turning = "In about one and a half of its lengths"
		},

		// What the motor's 7 hp makes of this heavy hull.
		TopSpeed = 6.5f,
		ReverseSpeed = 2,

		// The driver stands beside the tiller, on the deck at the stern, and walks the tiller round there.
		Driver = Standing( -156, -12, 36.46f ),

		// The exhaust port on the front of the engine's cylinder, which stands out to the left of the post.
		Exhaust = new( new( -182.15f, 16.43f, 47.41f + SampanKeel ), new( 0.283f, 0.779f, -0.56f ) )
	};

	/// <summary>How far below the middle of the sampan's model its keel is, in inches.</summary>
	const float SampanKeel = 18.66f;

	/// <summary>The middle of the long-tail motor's propeller, with the sampan's keel at a height of zero.</summary>
	static readonly Vector3 LongTailHub = new( -302.007f, 0, -12.095f + SampanKeel );

	/// <summary>A pin for an oar to rest on, standing on the post at the end of the pole across the sampan's stern.</summary>
	static VehicleShape.Piece Thole( float y ) => Kit( "models/props_mekong/wood_beam_128.mdl", point: Vector3.Zero,
		scale: new Vector3( 0.25f, 0.25f, 6 / 128f ),
		turn: default, at: new( -173.5f, y, 45.8f - SampanKeel ) ) with { Solid = false };

	/// <summary>
	/// A model from elsewhere in the game, put on the sampan. It is turned and made bigger about one point of it, and that point goes to a
	/// place on the sampan.
	/// </summary>
	/// <param name="path">The model's file.</param>
	/// <param name="point">The point of the model that goes to the place.</param>
	/// <param name="scale">How much bigger the model is made along each of its axes.</param>
	/// <param name="turn">How the model is turned.</param>
	/// <param name="at">The place, in the sampan's own model, whose keel is below its middle.</param>
	/// <param name="bone">The only bone whose parts are used, or null to use all of the model.</param>
	static VehicleShape.Piece Kit( string path, Vector3 point, Vector3 scale, Angles turn, Vector3 at, string bone = null ) =>
		new( path, At: at + Vector3.Up * SampanKeel - turn.ToRotation() * (point * scale), Turn: turn, Scale: scale,
			Bones: bone is null ? null : [bone] );

	/// <summary>A model from elsewhere in the game, put on the sampan and made bigger by as much along all of its axes.</summary>
	static VehicleShape.Piece Kit( string path, Vector3 point, float scale, Angles turn, Vector3 at, string bone = null ) =>
		Kit( path, point: point, scale: Vector3.One * scale, turn: turn, at: at, bone: bone );
}
