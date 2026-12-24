using System;
using Source1.Mcv;
using Seat = Source1.Mcv.VehicleDefinition.Seat;

namespace Source1.Mcv;

/// <summary>The moped, the scooter, the bicycle and the cyclo, which is half a bicycle behind a platform on two wheels.</summary>
public sealed partial class MilitaryConflictVietnam
{
	/// <summary>
	/// The game's moped: an early Motobecane Mobylette such as the AV3. It has a tubular frame with the tank on its top tube, a rigid fork,
	/// pedals and a rack.
	/// </summary>
	/// <remarks>
	/// <para>Its engine, weight and top speed are the AV3's, from the Musee de l'Aventure Industrielle (musee-malartre.com, "Cyclomoteur
	/// Motobecane AV3"): 49 cc two-stroke, 1.2 hp at 5,000 rpm, 28 kg, 40 km/h, driven straight through a belt and a chain, rod brakes and
	/// no suspension. The AV3's tires are 600 mm across. The model is about a third bigger than that.</para>
	/// <para>The moped has no clutch, so its rider pedals to pull away, and helps along uphill. In Vietnam a passenger rode on the
	/// rack.</para>
	/// <para>Estimates: the overall ratio, which has the engine just short of its highest speed at top speed, the brakes, the drag, the
	/// turning circle and where its weight is.</para>
	/// </remarks>
	static VehicleDefinition Moped => new()
	{
		Name = "moped",
		PictureZoom = 1.32f,
		Title = "Moped",

		Shape = new()
		{
			Path = "models/props_vehicles/drivable/motobike_moped.mdl",
			Paint = new( "moped1" ),
			Pieces = [new( $"{VehicleModels}/motobike_moped.mdl" )],
			Offset = new( 8.66f, 0, 22.69f ),

			Mass = 28,
			// The tank holds 1.6 liters. The health and the blast are estimates, as nothing of the game's this small can be blown up.
			Health = 250,

			Clearance = 9,
			FrontWheel = new( 29.13f, ContactOffset, 15.59f ),
			RearWheel = new( -29.13f, ContactOffset, 15.59f ),
			WheelRadius = 15.59f,
			WheelWidth = 2.68f,

			SteeringWheel = new( 18.08f, 0, 36.63f ),
			SteeringColumn = new( 0.342f, 0, -0.94f ),
			SteeringWheelRadius = 10.7f,

			Bike = new()
			{
				Head = new( 18.08f, 0, 36.63f ),
				HeadAxis = new( -0.342f, 0, 0.94f ),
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
				HalfWidth = 4.34f,
				Crank = new( -3.28f, 0, 18.02f ),
				Cranks = [Box( new( -8, -5, 10 ), new( 2, 5, 26 ) )],
				Pedals =
				[
					Box( new( -1.5f, 4.5f, 11.5f ), new( 2.6f, 10.5f, 12.8f ) ),
					Box( new( -9.5f, -10, 23.4f ), new( -5.7f, -4, 24.7f ) )
				],
				// This puts the cranks level, with the left foot ahead.
				CrankTurn = -55,
				// The model has its stand down. This folds the stand back, up under the rack.
				Folded = [new( Box( new( -6.6f, -5, 0 ), new( -4.9f, 5, 14.3f ) ), new( -5.6f, 0, 13.79f ), Vector3.Left, 80 )],
				Blast = 40,
				BlastRadius = 150
			}
		},

		MassCenter = new( -2, 0, 20 ),
		// An estimate, above the real 1.2. The Sandbox game's engine pulls as hard at any speed as it does at its most power. A small
		// two-stroke pulls about a quarter harder than that at lower speeds, where a moped spends its time. With 1.2 here the moped took
		// half a minute to 20 mph and never got to its 25.
		Horsepower = 1.5f,
		MaxRpm = 5000,
		Cylinders = 1,
		IsTwoStroke = true,
		IdleRpm = 1400,
		ShiftRpm = 5000,
		Gears = [1],
		AxleRatio = 13,
		FrontDrive = false,
		TyreRadius = 11.8f,

		TopSpeed = 25,
		// The moped has no reverse gear. Its rider walks it back.
		ReverseSpeed = 2,
		TurningCircle = 13,
		Braking = 0.3f,
		DragArea = 0.6f,
		WheelMass = 1.5f,

		IsOpen = true,
		Driver = new( new( -10, 0, 43 ), new( -3.3f, 0, 21.5f ) ),
		Passengers = [new( new( -29, 0, 38.4f ), new( -22, 0, 12 ) )],

		Headlight = new( 25.8f, 0, 37.3f ),
		Exhaust = new( new( -19.6f, -4.56f, 14.48f ), new( -1, 0, 0 ) ),

		Bike = new()
		{
			Power = "1.2 hp at 5,000 rpm, 49 cc two-stroke",
			Gearing = "None, no clutch",
			Drive = "Rear wheel, by a belt and a chain, and by its pedals",
			// The pedals and the engine turn the same wheel. Estimates: what a rider can keep up for a minute or so, and the gearing, at
			// which the rider's legs go round 80 times a minute at 13 mph.
			PedalPower = 400,
			CrankRatio = 0.55f,
			FootDown = new( -6, 12, 4.5f ),
			Tilt = 8,
			Smoke = 0.35f
		}
	};

	/// <summary>
	/// The game's scooter: a Vespa 150 of the early 1960s, the VBB, with its headlight on the handlebars, a single saddle and a spare wheel
	/// behind the left leg shield.
	/// </summary>
	/// <remarks>
	/// <para>From motorradundreisen.de's data on the VBB: 5.5 PS at 5,000 rpm, 93 kg ready to ride, 87 km/h, four gears of 4.385, 3.59,
	/// 2.182 and 1.556 with 4.737 overall in top, which makes 3.044 from the gearbox to the wheel, and 3.50-8 tires. moto-data.net and
	/// motorcyclespecs.co.za have the same for the Vespa 150 (5.4 hp, 90 km/h, four gears on the left grip).</para>
	/// <para>Estimates: the rpm at which the engine has all its power, the drag, the size of the tires, the drum brakes, the turning circle
	/// and where the weight is. The Sandbox game's engine has as much power at every speed up to those rpm, so top speed is a little short
	/// of them. The drag is what has the scooter go 87 km/h then.</para>
	/// <para>Model: only the lower half of the rear tire is there, where it shows below the engine cover. The model's builder turns that
	/// half round to make the rest.</para>
	/// </remarks>
	static VehicleDefinition Scooter => new()
	{
		Name = "scooter",
		PictureZoom = 1.3f,
		Title = "Motor Scooter",

		Shape = new()
		{
			Path = "models/props_vehicles/drivable/scooter.mdl",
			Paint = new( "scooter1" ),
			Pieces = [new( $"{VehicleModels}/scooter.mdl" )],
			Yaw = 90,
			Offset = new( -2.785f, 0, 0.23f ),

			Mass = 93,
			Health = 350,

			Clearance = 5,
			FrontWheel = new( 25.795f, ContactOffset, 7.93f ),
			RearWheel = new( -25.795f, ContactOffset, 7.93f ),
			WheelRadius = 7.93f,
			WheelWidth = 4.53f,

			SteeringWheel = new( 19.56f, 0, 27.17f ),
			SteeringColumn = new( 0.38f, 0, -0.925f ),
			SteeringWheelRadius = 10,

			Bike = new()
			{
				Head = new( 19.56f, 0, 27.17f ),
				HeadAxis = new( -0.38f, 0, 0.925f ),
				// The front wheel's arm and mudguard, the steering column, and the handlebars with the lamp. The horn on the leg shield
				// isn't in here, as it doesn't turn.
				Fork =
				[
					Box( new( 14, -6, -1 ), new( 36, 6, 21.1f ) ),
					Box( new( 13.5f, -3.5f, 18.5f ), new( 23.2f, 3.5f, 39.5f ) ),
					Box( new( 7, -13, 36.5f ), new( 18, 13, 44.5f ) )
				],
				LeftGrip = new( 12, 10, 40.1f ),
				RightGrip = new( 12, -10, 40.1f ),
				HalfWidth = 5.27f,
				Halves = [Box( new( -35, -3, -1 ), new( -16, 3, 10 ) )],
				// The model has its stand down. This folds the stand up under the floorboard.
				Folded = [new( Box( new( -3.5f, -8.5f, 0 ), new( -2, 8.5f, 6.3f ) ), new( -2.8f, 0, 6.1f ), Vector3.Left, 80 )],
				// The tank holds 7.7 liters.
				Blast = 60,
				BlastRadius = 180
			}
		},

		MassCenter = new( -6, 0, 14 ),
		Horsepower = 5.4f,
		MaxRpm = 6500,
		Cylinders = 1,
		IsTwoStroke = true,
		IdleRpm = 1300,
		ShiftRpm = 6000,
		Gears = [4.385f, 3.59f, 2.182f, 1.556f],
		AxleRatio = 3.044f,
		FrontDrive = false,
		TyreRadius = 7.3f,

		TopSpeed = 54,
		ReverseSpeed = 2,
		TurningCircle = 12,
		Braking = 0.45f,
		DragArea = 0.3f,
		WheelMass = 2.5f,

		IsOpen = true,
		Driver = Seat.On( -10, 0, 33.4f, 7 ),

		Headlight = new( 17, 0, 41.6f ),
		Exhaust = new( new( -27.6f, -4.8f, 5 ), new( -0.7f, 0, -0.7f ) ),

		Bike = new()
		{
			Power = "5.5 PS (5.4 hp) at 5,000 rpm, two-stroke",
			Gearing = "4 forward, changed on the left grip",
			Drive = "Rear wheel, straight from the gearbox",
			Foot = new( 1.5f, 5, 11.5f ),
			FootDown = new( -2, 13, 4.5f ),
			Tilt = 4,
			Smoke = 0.5f
		}
	};

	/// <summary>
	/// The game's bicycle: a heavy roadster with 28 inch wheels, rod brakes and one gear, as the Peugeots and Chinese Flying Pigeons that
	/// carried loads down the Ho Chi Minh trail were. It has nowhere for a passenger to sit.
	/// </summary>
	/// <remarks>
	/// <para>Estimates, from what such bikes weigh (some 20 kg) and what a rider can do: some 250 W for an hour, the most that a fit rider
	/// keeps up (cyclingweekly.com), and three times that for a few seconds to pull away. Town riding goes at about 15 km/h (Wikipedia's
	/// "Bicycle performance"), and 18 mph is near the most that such a heavy bike goes.</para>
	/// <para>The gears are 44 teeth at the cranks and 18 at the wheel, as on such roadsters. The brakes, the drag and the turning circle
	/// are estimates as well.</para>
	/// </remarks>
	static VehicleDefinition Bicycle => new()
	{
		Name = "bicycle",
		PictureZoom = 1.38f,
		Title = "Bicycle",

		Shape = new()
		{
			Path = "models/props_vehicles/drivable/bicycle1a.mdl",
			Paint = new( "bicycle01" ),
			Pieces = [new( $"{VehicleModels}/bicycle1a.mdl" )],
			Offset = new( 2.145f, 0, 21.39f ),

			Mass = 20,
			Health = 200,

			Clearance = 8,
			FrontWheel = new( 24.385f, ContactOffset, 14.86f ),
			RearWheel = new( -24.385f, ContactOffset, 14.86f ),
			WheelRadius = 14.86f,
			WheelWidth = 1.7f,

			SteeringWheel = new( 15.39f, 0, 34.22f ),
			SteeringColumn = new( 0.28f, 0, -0.96f ),
			SteeringWheelRadius = 11.8f,

			Bike = new()
			{
				Head = new( 15.39f, 0, 34.22f ),
				HeadAxis = new( -0.28f, 0, 0.96f ),
				// The handlebars, and the fork with its mudguard and brake rods.
				Fork = [Box( new( 9, -14.2f, 38.2f ), new( 15.8f, 14.2f, 42.5f ) ), Box( new( 7.6f, -2.6f, -1 ), new( 40, 2.6f, 31 ) )],
				LeftGrip = new( 11.3f, 11.8f, 40.2f ),
				RightGrip = new( 11.3f, -11.8f, 40.2f ),
				HalfWidth = 3.85f,
				Crank = new( -1.925f, 0, 12.01f ),
				Cranks = [Box( new( -7, -4, 3 ), new( 3, 4, 21 ) )],
				Pedals =
				[
					Box( new( -6.6f, 3.7f, 3.5f ), new( -2.9f, 9.1f, 5.5f ) ),
					Box( new( -1, -8.5f, 18.6f ), new( 2.6f, -3.1f, 20.6f ) )
				],
				CrankTurn = -110.6f
			}
		},

		MassCenter = new( 0, 0, 20 ),
		// What the rider's legs can do. The rpm are those of the cranks.
		Horsepower = 1,
		MaxRpm = 90,
		ShiftRpm = 90,
		Gears = [1],
		AxleRatio = 18f / 44,
		FrontDrive = false,
		TyreRadius = 14,

		TopSpeed = 18,
		ReverseSpeed = 2,
		TurningCircle = 11,
		Braking = 0.3f,
		DragArea = 0.6f,
		WheelMass = 1,

		IsOpen = true,
		Driver = new( new( -9.5f, 0, 46.6f ), new( -1.9f, 0, 15.5f ) ),

		Headlight = new( 26, 0, 30 ),
		IsDark = true,

		Bike = new()
		{
			Power = "About 250 W kept up, 750 W (1 hp) to pull away",
			Gearing = "One, 44 by 18, with a freewheel",
			Drive = "Rear wheel, by a chain",
			IsPedalled = true,
			CrankRatio = 18f / 44,
			FootDown = new( -4, 12, 4.5f ),
			Tilt = 6
		}
	};

	/// <summary>
	/// A cyclo for cargo: a platform with a roof on two wheels, and half a bicycle behind it. Two can sit on the platform, or what is put
	/// there rides along.
	/// </summary>
	/// <remarks>
	/// <para>Its rider steers by pushing the platform round, so the whole bicycle half swings on the platform's axle. To the Sandbox game
	/// it is a car whose steering wheels are at the back, both in the same place.</para>
	/// <para>Estimates: what it weighs, with its rider, and how fast it goes.</para>
	/// </remarks>
	static VehicleDefinition Cyclo => new()
	{
		Name = "cyclo",
		Title = "Cyclo",

		Shape = new()
		{
			Path = $"{VehicleModels}/drivable/bicycle2a.mdl",
			Pieces = [new( $"{VehicleModels}/bicycle2a.mdl" )],
			Offset = new( 0, 0, 21.39f ),

			Mass = 130,
			Health = 300,

			Clearance = 8,
			FrontWheel = new( -26.53f, 0.5f, 14.86f ),
			RearWheel = new( 30.21f, 16.58f, 14.86f ),
			WheelRadius = 14.86f,
			WheelWidth = 1.7f,

			Cycle = new()
			{
				Path = $"{VehicleModels}/drivable/bicycle2a_rear.mdl",
				// All of the bicycle half, and its tube under the platform to the axle.
				Parts =
				[
					Box( new( -41.5f, -9.2f, -0.1f ), new( 1.2f, 9.2f, 39.6f ) ),
					Box( new( -3.9f, -0.7f, 14 ), new( 30.6f, 0.7f, 15.7f ) )
				],
				Pivot = new( 30.21f, 0, 14.86f ),
				Hub = new( -26.53f, 0, 14.86f ),
				Radius = 15.1f,
				HalfWidth = 3.3f,
				Crank = new( -4.07f, 0, 14.8f ),

				Cranks =
				[
					Box( new( -8.9f, 2.3f, 10 ), new( 0.9f, 2.8f, 19.7f ) ),
					Box( new( -5.5f, 3.1f, 13.4f ), new( -2.7f, 4, 16.2f ) ),
					Box( new( -5.5f, -3.4f, 13.4f ), new( -2.7f, -2.5f, 16.2f ) ),
					Box( new( -7.3f, 3.2f, 6.8f ), new( -3.1f, 3.9f, 15.2f ) ),
					Box( new( -5.1f, -3.3f, 14.4f ), new( -0.8f, -2.6f, 22.8f ) ),
					Box( new( -5, -2.8f, 13.8f ), new( -3.2f, 3.6f, 15.7f ) )
				],

				Pedals =
				[
					Box( new( -8.6f, 3.7f, 6.2f ), new( -5, 9.1f, 8.3f ) ),
					Box( new( -3.1f, -8.5f, 21.3f ), new( 0.5f, -3, 23.4f ) )
				],
				CrankRatio = 18f / 44,
				LeftGrip = new( 7.4f, 9, 42 )
			},

			// A cyclo has no steering wheel. This is the middle of the bar that the rider pushes.
			SteeringWheel = new( 7.9f, 0, 40.4f ),
			SteeringColumn = new( 0, 0, -1 ),
			SteeringWheelRadius = 9
		},

		MassCenter = new( 4, 0, 22 ),
		// What the rider's legs can do. The rpm are those of the cranks.
		Horsepower = 1,
		MaxRpm = 90,
		ShiftRpm = 90,
		Gears = [1],
		AxleRatio = 18f / 44,
		FrontDrive = false,
		TyreRadius = 14,

		TopSpeed = 12,
		ReverseSpeed = 2,
		TurningCircle = 22,
		Braking = 0.3f,
		DragArea = 1.3f,
		WheelMass = 2,
		// A cyclo has no springs, only its tires.
		Stiffness = 6,

		IsOpen = true,
		Driver = new( new( -10, 0, 44 ), new( -4, 0, 17 ) ),
		Passengers = [Seat.OnFloor( 24, 7.3f, 16.4f, 0 ), Seat.OnFloor( 24, -7.3f, 16.4f, 0 )],

		Headlight = new( 52, 0, 34 ),
		IsDark = true
	};

	/// <summary>A box, from its lowest corner to its highest.</summary>
	static BBox Box( Vector3 mins, Vector3 maxs ) => new( mins, maxs );

	/// <summary>How far to either side of a bike's wheels the Sandbox game's vehicle feels for the ground, in inches.</summary>
	const float ContactOffset = 3.5f;
}
