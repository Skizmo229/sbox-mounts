using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

public sealed partial class MilitaryConflictVietnam
{
	/// <summary>How far to either side of a bike's wheels the Sandbox game's vehicle feels for the ground, in inches.</summary>
	const float BikeContactOffset = 3.5f;

	/// <summary>Turns of the cranks for each turn of the driven wheel: 44 teeth at the cranks and 18 at the wheel.</summary>
	const float RoadsterGearRatio = 18f / 44;

	/// <summary>
	/// The game's moped: an early Motobecane Mobylette such as the AV3, with a tubular frame, the tank on its top tube, a rigid fork,
	/// pedals and a rack.
	/// </summary>
	/// <remarks>
	/// <para>Sources: Musee de l'Aventure Industrielle, musee-malartre.com, "Cyclomoteur Motobecane AV3" (49 cc two-stroke, 1.2 hp at 5,000
	/// rpm, 28 kg, 40 km/h, driven straight through a belt and a chain, rod brakes, no suspension). The AV3's tires are 600 mm
	/// across.</para>
	/// <para>It has no clutch, so its rider pedals to pull away, and helps along uphill. In Vietnam a passenger rode on the rack.</para>
	/// <para>Estimates: the overall ratio, which has the engine just short of its highest speed at top speed, brakes, drag, turning circle,
	/// center of mass.</para>
	/// <para>Model: about a third bigger than the AV3.</para>
	/// </remarks>
	static VehicleDefinition Moped => new()
	{
		Name = "moped",
		Title = "Moped",
		PictureZoom = 1.32f,

		Shape = new()
		{
			Path = $"{DrivableModels}/motobike_moped.mdl",
			Pieces = [new( $"{VehicleModels}/motobike_moped.mdl" )],
			Offset = new( 8.66f, 0, 22.69f ),
			Paint = new( "moped1" ),

			Mass = 28,
			// The tank holds 1.6 liters. Health and blast are estimates, as nothing of the game's this small can be blown up.
			Health = 250,

			GroundClearance = 9,
			FrontWheel = new( 29.13f, BikeContactOffset, 15.59f ),
			RearWheel = new( -29.13f, BikeContactOffset, 15.59f ),
			WheelRadius = 15.59f,
			WheelWidth = 2.68f,

			Bike = new()
			{
				SteeringHead = new( 18.08f, 0, 36.63f ),
				SteeringAxis = new( -0.342f, 0, 0.94f ),
				// The handlebars, the lamp, the fork with its mudguard, and the stays that hold the mudguard.
				Fork =
				[
					Box( new( 12.9f, -14, 39.2f ), new( 18.4f, 14, 49 ) ),
					Box( new( 19.1f, -14, -2 ), new( 46, 14, 44.7f ) ),
					Box( new( 17.1f, -3.4f, 34.1f ), new( 22.7f, 3.4f, 40.2f ) ),
					Box( new( 10.6f, -2.3f, 14.6f ), new( 46, 2.3f, 33.6f ) )
				],
				LeftGrip = new( 14.2f, 10.7f, 47.4f ),
				RightGrip = new( 14.2f, -10.7f, 47.4f ),
				WheelHalfWidth = 4.34f,
				CrankCenter = new( -3.28f, 0, 18.02f ),
				Cranks = [Box( new( -8, -5, 10 ), new( 2, 5, 26 ) )],
				Pedals =
				[
					Box( new( -1.5f, 4.5f, 11.5f ), new( 2.6f, 10.5f, 12.8f ) ),
					Box( new( -9.5f, -10, 23.4f ), new( -5.7f, -4, 24.7f ) )
				],
				// Puts the cranks level, with the left foot ahead.
				CrankRestAngle = -55,
				// The model has its stand down. This folds it back, up under the rack.
				FoldedParts = [new( Box( new( -6.6f, -5, 0 ), new( -4.9f, 5, 14.3f ) ), new( -5.6f, 0, 13.79f ), Vector3.Left, 80 )],
				BlastDamage = 40,
				BlastRadius = 150
			},

			SteeringWheel = new( 18.08f, 0, 36.63f ),
			SteeringColumn = new( 0.342f, 0, -0.94f ),
			SteeringWheelRadius = 10.7f
		},

		MassCenter = new( -2, 0, 20 ),
		// An estimate, above the real 1.2. The Sandbox game's engine has the same torque at any speed as at its highest power. A small
		// two-stroke has about a quarter more at lower speeds, where a moped spends its time. With 1.2, 20 mph took half a minute, and the
		// moped never got to its 25.
		Horsepower = 1.5f,
		MaxRpm = 5000,
		ShiftRpm = 5000,
		IdleRpm = 1400,
		Cylinders = 1,
		IsTwoStroke = true,
		AxleRatio = 13,
		HasFrontDrive = false,
		DriveWheelRadius = 11.8f,

		TopSpeedMph = 25,
		// There is no reverse gear. The rider walks the moped back.
		ReverseSpeedMph = 2,
		TurningCircleFeet = 13,
		Braking = 0.3f,
		DragArea = 0.6f,
		WheelMass = 1.5f,

		Bike = new()
		{
			PowerFact = "1.2 hp at 5,000 rpm, 49 cc two-stroke",
			GearsFact = "None, no clutch",
			DriveFact = "Rear wheel, by a belt and a chain, and by its pedals",
			// The pedals turn the same wheel as the engine. Estimates: what a rider keeps up for a minute or so, and the gearing, at which
			// the legs go round 80 times a minute at 13 mph.
			PedalPower = 400,
			CrankRatio = 0.55f,
			FootDown = new( 0, 14, 0 ),
			RestLean = 12,
			StandingShift = new( 2, 1.5f, -2 ),
			RiderTilt = 8,
			SmokeScale = 0.35f
		},

		IsOpenTopped = true,
		Driver = new( new( -10, 0, 43 ), new( -3.3f, 0, 21.5f ) ),
		Passengers = [new( new( -29, 0, 38.4f ), new( -22, 0, 12 ) )],

		Headlight = new( 25.8f, 0, 37.3f ),
		Exhaust = new( new( -19.6f, -4.56f, 14.48f ), new( -1, 0, 0 ) )
	};

	/// <summary>
	/// The game's scooter: a Vespa 150 of the early 1960s, the VBB, with its headlight on the handlebars, a single saddle and a spare wheel
	/// behind the left leg shield.
	/// </summary>
	/// <remarks>
	/// <para>Sources: motorradundreisen.de on the VBB (5.5 PS at 5,000 rpm, 93 kg ready to ride, 87 km/h, four gears of 4.385, 3.59, 2.182
	/// and 1.556 with 4.737 overall in top, which makes 3.044 from the gearbox to the wheel, 3.50-8 tires); moto-data.net and
	/// motorcyclespecs.co.za have the same for the Vespa 150 (5.4 hp, 90 km/h, four gears on the left grip).</para>
	/// <para>Estimates: the rpm of the highest power, drag, tire size, drum brakes, turning circle, center of mass. The Sandbox game's
	/// engine pulls as hard as ever up to those rpm, so top speed is a little short of them, and the drag is what holds the scooter to 87
	/// km/h there.</para>
	/// <para>Model: only the lower half of the rear tire is there, where it shows below the engine cover. The model's builder turns that
	/// half round to make the rest.</para>
	/// </remarks>
	static VehicleDefinition Scooter => new()
	{
		Name = "scooter",
		Title = "Motor Scooter",
		PictureZoom = 1.3f,

		Shape = new()
		{
			Path = $"{DrivableModels}/scooter.mdl",
			Pieces = [new( $"{VehicleModels}/scooter.mdl" )],
			Yaw = 90,
			Offset = new( -2.785f, 0, 0.23f ),
			Paint = new( "scooter1" ),

			Mass = 93,
			Health = 350,

			GroundClearance = 5,
			FrontWheel = new( 25.795f, BikeContactOffset, 7.93f ),
			RearWheel = new( -25.795f, BikeContactOffset, 7.93f ),
			WheelRadius = 7.93f,
			WheelWidth = 4.53f,

			Bike = new()
			{
				SteeringHead = new( 19.56f, 0, 27.17f ),
				SteeringAxis = new( -0.38f, 0, 0.925f ),
				// The front wheel's arm and mudguard, the steering column, and the handlebars with the lamp. The horn on the leg shield
				// doesn't turn.
				Fork =
				[
					Box( new( 14, -6, -1 ), new( 36, 6, 21.1f ) ),
					Box( new( 13.5f, -3.5f, 18.5f ), new( 23.2f, 3.5f, 39.5f ) ),
					Box( new( 7, -13, 36.5f ), new( 18, 13, 44.5f ) )
				],
				LeftGrip = new( 12, 10, 40.1f ),
				RightGrip = new( 12, -10, 40.1f ),
				WheelHalfWidth = 5.27f,
				HalfTires = [Box( new( -35, -3, -1 ), new( -16, 3, 10 ) )],
				// The model has its stand down. This folds it up under the floorboard.
				FoldedParts = [new( Box( new( -3.5f, -8.5f, 0 ), new( -2, 8.5f, 6.3f ) ), new( -2.8f, 0, 6.1f ), Vector3.Left, 80 )],
				// The tank holds 7.7 liters.
				BlastDamage = 60,
				BlastRadius = 180
			},

			SteeringWheel = new( 19.56f, 0, 27.17f ),
			SteeringColumn = new( 0.38f, 0, -0.925f ),
			SteeringWheelRadius = 10
		},

		MassCenter = new( -6, 0, 14 ),
		Horsepower = 5.4f,
		MaxRpm = 6500,
		ShiftRpm = 6000,
		IdleRpm = 1300,
		Cylinders = 1,
		IsTwoStroke = true,
		Gears = [4.385f, 3.59f, 2.182f, 1.556f],
		AxleRatio = 3.044f,
		HasFrontDrive = false,
		DriveWheelRadius = 7.3f,

		TopSpeedMph = 54,
		ReverseSpeedMph = 2,
		TurningCircleFeet = 12,
		Braking = 0.45f,
		DragArea = 0.3f,
		WheelMass = 2.5f,

		Bike = new()
		{
			PowerFact = "5.5 PS (5.4 hp) at 5,000 rpm, two-stroke",
			GearsFact = "4 forward, changed on the left grip",
			DriveFact = "Rear wheel, straight from the gearbox",
			LeftFootRest = new( 1.5f, 5, 11.5f ),
			FootDown = new( 3, 14, 0 ),
			RiderTilt = 4,
			SmokeScale = 0.5f
		},

		IsOpenTopped = true,
		Driver = Seat.On( -10, 0, 33.4f, 7 ),

		Headlight = new( 17, 0, 41.6f ),
		Exhaust = new( new( -27.6f, -4.8f, 5 ), new( -0.7f, 0, -0.7f ) )
	};

	/// <summary>
	/// The game's bicycle: a heavy roadster with 28 inch wheels, rod brakes and one gear, like the Peugeots and Chinese Flying Pigeons that
	/// carried loads down the Ho Chi Minh trail. It has nowhere for a passenger to sit.
	/// </summary>
	/// <remarks>
	/// <para>Sources: cyclingweekly.com (some 250 W for an hour is the most that a fit rider keeps up); Wikipedia, "Bicycle performance"
	/// (town riding at about 15 km/h).</para>
	/// <para>Estimates: weight (such bikes have some 20 kg), three times the 250 W for a few seconds to pull away, 18 mph, which is near
	/// the most for such a heavy bike, 44 teeth at the cranks and 18 at the wheel, as on such roadsters, brakes, drag, turning
	/// circle.</para>
	/// </remarks>
	static VehicleDefinition Bicycle => new()
	{
		Name = "bicycle",
		Title = "Bicycle",
		PictureZoom = 1.38f,

		Shape = new()
		{
			Path = $"{DrivableModels}/bicycle1a.mdl",
			Pieces = [new( $"{VehicleModels}/bicycle1a.mdl" )],
			Offset = new( 2.145f, 0, 21.39f ),
			Paint = new( "bicycle01" ),

			Mass = 20,
			Health = 200,

			GroundClearance = 8,
			FrontWheel = new( 24.385f, BikeContactOffset, 14.86f ),
			RearWheel = new( -24.385f, BikeContactOffset, 14.86f ),
			WheelRadius = 14.86f,
			WheelWidth = 1.7f,

			Bike = new()
			{
				SteeringHead = new( 15.39f, 0, 34.22f ),
				SteeringAxis = new( -0.28f, 0, 0.96f ),
				// The handlebars, and the fork with its mudguard and brake rods.
				Fork = [Box( new( 9, -14.2f, 38.2f ), new( 15.8f, 14.2f, 42.5f ) ), Box( new( 7.6f, -2.6f, -1 ), new( 40, 2.6f, 31 ) )],
				LeftGrip = new( 11.3f, 11.8f, 40.2f ),
				RightGrip = new( 11.3f, -11.8f, 40.2f ),
				WheelHalfWidth = 3.85f,
				CrankCenter = new( -1.925f, 0, 12.01f ),
				Cranks = [Box( new( -7, -4, 3 ), new( 3, 4, 21 ) )],
				Pedals =
				[
					Box( new( -6.6f, 3.7f, 3.5f ), new( -2.9f, 9.1f, 5.5f ) ),
					Box( new( -1, -8.5f, 18.6f ), new( 2.6f, -3.1f, 20.6f ) )
				],
				CrankRestAngle = -110.6f
			},

			SteeringWheel = new( 15.39f, 0, 34.22f ),
			SteeringColumn = new( 0.28f, 0, -0.96f ),
			SteeringWheelRadius = 11.8f
		},

		MassCenter = new( 0, 0, 20 ),
		// What the rider's legs can do. The rpm are those of the cranks.
		Horsepower = 1,
		MaxRpm = 90,
		ShiftRpm = 90,
		AxleRatio = RoadsterGearRatio,
		HasFrontDrive = false,
		DriveWheelRadius = 14,

		TopSpeedMph = 18,
		ReverseSpeedMph = 2,
		TurningCircleFeet = 11,
		Braking = 0.3f,
		DragArea = 0.6f,
		WheelMass = 1,

		Bike = new()
		{
			PowerFact = "About 250 W kept up, 750 W (1 hp) to pull away",
			GearsFact = "One, 44 by 18, with a freewheel",
			DriveFact = "Rear wheel, by a chain",
			IsPedalDriven = true,
			CrankRatio = RoadsterGearRatio,
			FootDown = new( 2, 15, 0 ),
			RestLean = 14,
			StandingShift = new( 2, 2, -3.5f ),
			RiderTilt = 6
		},

		IsOpenTopped = true,
		Driver = new( new( -8, 0, 45.3f ), new( -1.9f, 0, 15.5f ) ),

		Headlight = new( 26, 0, 30 ),
		HasNoLights = true
	};
}
