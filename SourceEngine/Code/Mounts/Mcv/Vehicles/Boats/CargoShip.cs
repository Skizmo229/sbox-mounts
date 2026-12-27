using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>
	/// A small coastal freighter, 167 ft long and 48 wide, with its bridge at the bow and its two diesels under the funnels at the stern,
	/// as on the lakes. Its helmsman is on the bridge, and others ride on the edge of the hold.
	/// </summary>
	/// <remarks>
	/// Estimates: all of its figures, from what a ship of its size and shape had: its weight with the hold empty and ballast in (1000
	/// tonnes, which floats it 5 ft deep), its engines, its 10 knots and how it stops and turns. Such a blunt hull takes about 1000 hp for
	/// 10 knots. The game only has this ship far off, and nothing says what it was made after.
	/// </remarks>
	static VehicleDefinition CargoShip => new()
	{
		Name = "ship_cargo",
		Title = "Cargo Ship",

		Shape = new()
		{
			Path = $"{DrivableModels}/cargo_ship.mdl",
			Pieces = ModelPieces( "cargo_ship", [""] ),
			Yaw = 180,
			// Puts the keel on the ground.
			Offset = new( 0, 0, 176 ),
			// The deckhouses and bulwarks. They are strips of a texture that has the hull and the deck as well.
			Paint = new( "cargo_ship_tile" ) { Panels = [(new( 0, 0, 1, 0.25f ), 0), (new( 0, 0.44f, 1, 0.5f ), 0)] },

			Mass = 1000000,
			// The hull is steel, which bullets hardly harm and which takes many rockets.
			Health = 12000,
			BulletDamageScale = 0.05f,
			Wreck = CharredWreck( "cargo_ship" ),

			GroundClearance = 0,
			// The Sandbox game's vehicle needs four wheels. A boat has tiny ones inside its hull, where nobody sees them.
			FrontWheel = new( 500, 100, 30 ),
			RearWheel = new( -500, 100, 30 ),
			WheelRadius = 2,
			WheelWidth = 2,

			Hull = new()
			{
				Sections =
				[
					new( -994.4f, 0.5f, 251.7f, 27 ),
					new( -930.4f, 0, 289.2f, 7.9f ),
					new( -866.4f, 0, 290.2f, 7.6f ),
					new( -802.4f, 0, 290.2f, 7.6f ),
					new( -738.4f, 0, 290.2f, 7.6f ),
					new( -674.4f, 0, 290.2f, 7.6f ),
					new( -610.4f, 0, 290.2f, 7.6f ),
					new( -546.4f, 0, 290.2f, 7.6f ),
					new( -482.4f, 0, 290.2f, 7.6f ),
					new( -418.4f, 0, 290.2f, 7.6f ),
					new( -354.4f, 0, 290.2f, 7.6f ),
					new( -290.4f, 0, 290.2f, 7.6f ),
					new( -226.4f, 0, 290.2f, 7.6f ),
					new( -162.4f, 0, 290.2f, 7.6f ),
					new( -98.4f, 0, 290.2f, 7.6f ),
					new( -34.4f, 0, 290.2f, 7.6f ),
					new( 29.6f, 0, 290.2f, 7.6f ),
					new( 93.6f, 0, 290.2f, 7.6f ),
					new( 157.6f, 0, 290.2f, 7.6f ),
					new( 221.6f, 0, 290.2f, 7.6f ),
					new( 285.6f, 0, 290.2f, 7.6f ),
					new( 349.6f, 0, 290.2f, 7.6f ),
					new( 413.6f, 0, 290.2f, 7.6f ),
					new( 477.6f, 0, 290.2f, 7.6f ),
					new( 541.6f, 0, 290.2f, 7.6f ),
					new( 605.6f, 0, 288.9f, 8.1f ),
					new( 669.6f, 0, 284.8f, 9.7f ),
					new( 733.6f, 0, 277.1f, 15.9f ),
					new( 797.6f, 0, 256.1f, 29.5f ),
					new( 861.6f, 0, 211, 58.9f ),
					new( 925.6f, 20.5f, 131.2f, 125.6f )
				],
				// The model has no propellers. They would turn here, under the funnels and ahead of the stern.
				Nozzles = [new( -980, 115, 30 ), new( -980, -115, 30 )],
				Intake = new( -900, 0, 1 ),
				IsPlaningHull = false,
				LateralDragScale = 0.12f,
				FormDragScale = 0.15f,
				// It holds the ship all along its length, against what the rudders push at the stern.
				HasKeel = true
			},

			SteeringWheel = new( 780, 0, 315 ),
			SteeringColumn = new( 0.85f, 0, -0.53f ),
			SteeringWheelRadius = 12
		},

		// With the weight here, it floats level.
		MassCenter = new( -87.5f, 0, 110 ),
		Horsepower = 1200,
		MaxRpm = 1500,
		ShiftRpm = 1500,
		IdleRpm = 400,
		Cylinders = 6,
		IsDiesel = true,

		TopSpeedMph = 11.5f,
		ReverseSpeedMph = 7,
		DragArea = 60,
		TurningCircleFeet = 500,

		// Propellers move much more water than jets do, and make it only a little faster. The rudders turn only part of that water, and by
		// less than they are turned themselves.
		Jets = new()
		{
			EngineCount = 2,
			PumpFlow = 25,
			PumpEfficiency = 0.85f,
			MaxDeflection = 25,
			AsternThrustFraction = 0.6f,
			DraftFeet = 5,
			CanTurnInPlace = false,
			DriveFact = "Two propellers, with a rudder behind each",
			StoppingFact = "About one and a half of its lengths",
			TurningFact = "In about three of its lengths"
		},

		// The top of the mast.
		RoofHeight = 590,
		// Behind the middle of the bridge's windows. Whoever leaves goes out onto the walkway in front of them.
		Driver = Seat.On( 765, 0, 300, 276 ) with { Periscope = new( 787, 0, 346 ), Exit = new( 802, 0, 274 ) },
		// On the coaming of the hold, facing out over the walkway, two to each of its quarters.
		Passengers = [.. new[] { -400f, -150, 100, 350 }.SelectMany( x => SeatPair( Seat.OnRoof( x, 221, 176 ) ) )],

		// The lamp at the top of the mast, which isn't lit.
		Headlight = new( 671.7f, 0, 584.6f ),
		HasNoLights = true,
		Exhaust = new( new( -630.8f, 115.2f, 520 ), Vector3.Up )
	};
}
