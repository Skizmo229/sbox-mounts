using System;

namespace Source1.Mcv;

/// <summary>How a vehicle drives: its settings in the Sandbox game, and the gears, tracks, spade and forks that this mount adds.</summary>
internal sealed partial record VehicleDefinition
{
	/// <summary>The sideways pull that tires hold on a dry road, and that they keep up while they slide, as shares of gravity.</summary>
	const float Grip = 0.75f, SlidingGrip = 0.55f;
	/// <summary>Friction of most ground, which is multiplied by that of a tire.</summary>
	const float GroundFriction = 0.8f;
	/// <summary>
	/// Gravity in inches per second squared. The Sandbox game's vehicles fall faster than anything real, and no real engine could pull that
	/// uphill.
	/// </summary>
	const float Gravity = 386.1f;
	/// <summary>
	/// Stiffness of the springs in newtons per meter, for each kilogram on them. Four of them bounce a little under twice a second, as a
	/// truck's leaf springs do.
	/// </summary>
	const float Springs = 30;
	/// <summary>
	/// How far the torsion bars of a tracked vehicle give under its weight, and how much further its wheels can go up, in inches.
	/// </summary>
	const float TrackSag = 3, TrackJounce = 6;

	/// <summary>How hard the engine pulls in a gear of 1 to 1, in meters per second squared.</summary>
	float Pull
	{
		get
		{
			// Power is turning force times speed. One horsepower is 745.7 watts, and there are 39.37 inches to a meter.
			var torque = Horsepower * WheelPower * 745.7f / (MaxRpm / 60 * MathF.Tau);
			return torque * AxleRatio / (TyreRadius / 39.37f) / Shape.Mass;
		}
	}

	/// <summary>Degrees that the front wheels turn for the turning circle.</summary>
	float SteeringAngle
	{
		get
		{
			var wheelbase = Shape.FrontWheel.x - Shape.RearWheel.x;
			var outer = TurningCircle * 12 / 2;
			var middle = MathF.Sqrt( outer * outer - wheelbase * wheelbase ) - Shape.FrontWheel.y;
			return MathF.Atan2( wheelbase, middle ).RadianToDegree();
		}
	}

	/// <summary>Gives the Sandbox game's vehicle the settings of this one.</summary>
	void AddTuning( Part vehicle )
	{
		// Steering wheels at the back turn the other way.
		var behind = Shape.FrontWheel.x < Shape.RearWheel.x ? -1 : 1;
		var rearWheelMass = Shape.Tandem > 0 ? WheelMass * 2 : WheelMass;
		vehicle.Set( "Gravity", Gravity )
			.Set( "Body.AddGravity", 0f )
			.Set( "Body.MassOverride", Shape.Mass - 2 * (WheelMass + rearWheelMass) )
			.Set( "Body.MassCenterOverride", MassCenter )
			.Set( "Engine.Horsepower", Horsepower * WheelPower )
			.Set( "Engine.MaxRpm", MaxRpm )
			.Set( "Engine.GearRatios", Gears.ToList() )
			.Set( "Engine.AxleRatio", AxleRatio * Shape.WheelRadius / TyreRadius )
			.Set( "Engine.ShiftUpRpm", ShiftRpm )
			.Set( "Engine.ShiftDownRpm", ShiftRpm * 0.45f )
			.Set( "Engine.MaxSpeed", TopSpeed )
			.Set( "Engine.MaxReverseSpeed", ReverseSpeed )
			// There is no turbo. The settings show the first two of these whatever there is.
			.Set( "Engine.BoostMaxSpeed", 0f )
			.Set( "Engine.BoostForce", 0f )
			.Set( "Engine.BoostDuration", 0f )
			.Set( "Engine.BoostDelay", 0f )
			// When the vehicle goes fast, the tires slide long before the wheels are turned all the way.
			.Set( "Steering.DegreesSlow", SteeringAngle )
			.Set( "Steering.DegreesFast", 8f * behind )
			.Set( "Steering.DegreesBoost", 8f * behind )
			.Set( "Steering.SpeedSlow", 10f )
			.Set( "Steering.SpeedFast", 35f )
			// The handbrake only locks the wheels. Nothing else swings the vehicle around.
			.Set( "Steering.PowerSlideAccel", 0f )
			.Set( "Steering.BurnoutSpinAccel", 0f )
			.Set( "WheelObstacleCollisions", true );

		// The drag of all tires is at the back. When the front ones slide sideways in a tight turn, the road can't keep them rolling
		// against any drag, and they would stand still.
		const float tireDrag = 0.02f;
		var onRear = ((Shape.FrontWheel.x - MassCenter.x) / (Shape.FrontWheel.x - Shape.RearWheel.x)).Clamp( 0.25f, 1 );
		vehicle.Set( "FrontAxle.RollingResistance", 0f ).Set( "RearAxle.RollingResistance", tireDrag / onRear );

		var pull = FrontDrive ? 0.5f : 0;
		TuneAxle( vehicle, "FrontAxle", Shape.FrontWheelRadius, Shape.WheelWidth, WheelMass, pull, Braking * 0.55f );
		TuneAxle( vehicle, "RearAxle", Shape.WheelRadius, Shape.RearWheelWidth, rearWheelMass, 1 - pull, Braking * 0.45f );
		if ( !HasTyres ) FreeWheels( vehicle );
	}

	/// <summary>Gives one axle of the Sandbox game's vehicle its settings.</summary>
	/// <param name="vehicle">What drives the vehicle.</param>
	/// <param name="axle">Name of the property that holds the axle's settings.</param>
	/// <param name="radius">Radius of its tires in inches.</param>
	/// <param name="width">Width of its tires in inches.</param>
	/// <param name="mass">Mass of one of its wheels in kilograms.</param>
	/// <param name="drive">Share of the engine's pull that the axle gets.</param>
	/// <param name="braking">How hard the axle brakes the vehicle, as a share of gravity.</param>
	void TuneAxle( Part vehicle, string axle, float radius, float width, float mass, float drive, float braking )
	{
		// The springs rest where the model has its wheels, so they are longer by as much as they give under the vehicle's weight.
		var sag = Gravity / (4 * Springs * Stiffness);
		var damping = 1.5f * MathF.Sqrt( Stiffness );
		vehicle.Set( $"{axle}.WheelRadius", radius )
			.Set( $"{axle}.TyreWidth", width )
			.Set( $"{axle}.WheelMass", mass )
			.Set( $"{axle}.Friction", Grip / GroundFriction )
			.Set( $"{axle}.BrakeFriction", SlidingGrip / GroundFriction )
			.Set( $"{axle}.SkidFriction", SlidingGrip / GroundFriction )
			.Set( $"{axle}.TorqueFactor", drive )
			.Set( $"{axle}.BrakeFactor", braking )
			.Set( $"{axle}.SpringAdditionalLength", sag )
			.Set( $"{axle}.MaximumCompression", 5f )
			.Set( $"{axle}.SpringConstant", Springs * Stiffness )
			.Set( $"{axle}.SpringDamping", damping )
			.Set( $"{axle}.SpringDampingCompression", damping )
			.Set( $"{axle}.StabilizerConstant", 4f );
	}

	/// <summary>
	/// Lets the Sandbox game's wheels do nothing that can be felt, for a vehicle on tracks or a boat. On tracks, they weigh nothing and are
	/// only pressed down by a few newtons, so they just roll along, and the game knows from them how fast the engine turns and when to
	/// shift gears. On a boat they don't touch anything.
	/// </summary>
	void FreeWheels( Part vehicle )
	{
		foreach ( var axle in new[] { "FrontAxle", "RearAxle" } )
			vehicle.Set( $"{axle}.WheelMass", 0f )
				.Set( $"{axle}.TorqueFactor", 0f )
				.Set( $"{axle}.BrakeFactor", 0f )
				.Set( $"{axle}.RollingResistance", 0f )
				.Set( $"{axle}.SpringAdditionalLength", TrackSag )
				.Set( $"{axle}.MaximumCompression", TrackJounce )
				.Set( $"{axle}.SpringConstant", 0.02f )
				.Set( $"{axle}.SpringDamping", 0f )
				.Set( $"{axle}.SpringDampingCompression", 0f )
				.Set( $"{axle}.StabilizerConstant", 0f );
		// The steering keys count the same at any speed. The tracks know how tight a turn they can take.
		foreach ( var degrees in new[] { "DegreesSlow", "DegreesFast", "DegreesBoost" } )
			vehicle.Set( $"Steering.{degrees}", VehicleTracks.SteeringDegrees );
		vehicle.Set( "Steering.SteeringExponent", 1f )
			.Set( "Steering.SteeringRateFast", 3f )
			.Set( "Steering.SteeringRestRateFast", 4f )
			.Set( "Body.MassOverride", Shape.Mass )
			.Set( "WheelObstacleCollisions", false );
	}

	/// <summary>Adds what the Sandbox game's vehicles lack on wheels, such as low gears.</summary>
	void AddRunningGear( GameObject root, Part vehicle )
	{
		var gear = root.AddComponent<VehicleRunningGear>();
		gear.Vehicle = vehicle.Component;
		gear.DragArea = DragArea;
		gear.Gears = Gears.ToList();
		gear.LowRange = LowRange;
		gear.FrontDrive = FrontDrive;
		gear.Pull = Pull;
		var wheelbase = Shape.FrontWheel.x - Shape.RearWheel.x;
		gear.FrontLoad = (MassCenter.x - Shape.RearWheel.x) / wheelbase;
		gear.Height = MassCenter.z / wheelbase;
	}

	/// <summary>Adds the tracks that move the vehicle.</summary>
	void AddTracks( GameObject root, Part vehicle, string mount )
	{
		var shape = Shape.Tracks;
		var belts = AddRenderer( AddPoint( root, "tracks", Transform.Zero ), ModelPath( mount, shape.Path ) );
		var tracks = root.AddComponent<VehicleTracks>();
		tracks.Vehicle = vehicle.Component;
		tracks.Belts = belts;
		tracks.RoadWheels = shape.RoadWheels.ToList();
		tracks.RoadWheelRadius = Shape.WheelRadius;
		tracks.BeltWidth = shape.BeltWidth;
		tracks.Sprocket = shape.Sprocket;
		tracks.SprocketRadius = shape.SprocketRadius;
		tracks.SprocketTeeth = shape.SprocketTeeth;
		tracks.Idler = shape.Idler ?? shape.RoadWheels[^1];
		tracks.IsIdlerSprung = shape.Idler is null;
		// The belt is as thick around the idler as it is under the road wheels.
		tracks.IdlerRadius = shape.Idler is null ? Shape.WheelRadius : shape.IdlerRadius + Shape.WheelRadius - shape.RoadWheelRadius;
		tracks.Sag = TrackSag;
		tracks.Jounce = TrackJounce;
		tracks.Pull = Pull;
		tracks.Horsepower = Horsepower * WheelPower;
		tracks.Stall = Stall;
		tracks.Gears = Gears.ToList();
		tracks.TopSpeed = TopSpeed;
		tracks.RollingResistance = RollingResistance;
		tracks.Braking = Braking;
		tracks.Grip = Grip;
		tracks.DragArea = DragArea;

		AddTrackTargets( root, tracks );
	}

	/// <summary>
	/// Adds boxes around the belts for shots to hit. Nothing solid is there, as it would catch on the ground. At both ends the belts are
	/// off the ground, so the boxes are too.
	/// </summary>
	void AddTrackTargets( GameObject root, VehicleTracks tracks )
	{
		var shape = Shape.Tracks;
		var (front, rear, radius, half) = (Shape.FrontWheel, Shape.RearWheel, Shape.WheelRadius, shape.BeltWidth / 2);
		var top = MathF.Max( shape.Sprocket.z + shape.SprocketRadius, tracks.Idler.z + tracks.IdlerRadius );
		var first = MathF.Max( shape.Sprocket.x + shape.SprocketRadius, tracks.Idler.x + tracks.IdlerRadius );
		var last = MathF.Min( shape.Sprocket.x - shape.SprocketRadius, tracks.Idler.x - tracks.IdlerRadius );
		foreach ( var y in new[] { front.y, -front.y } )
		{
			AddTarget( root, new( new Vector3( rear.x - radius, y - half, 0 ), new Vector3( front.x + radius, y + half, top ) ) );
			AddTarget( root, new( new Vector3( last, y - half, radius ), new Vector3( first, y + half, top ) ) );
		}
	}

	/// <summary>Adds the spade that holds the vehicle to the ground while it fires.</summary>
	void AddSpade( GameObject root, Part vehicle, VehicleCrew crew, string mount )
	{
		var shape = Shape.Spade;
		var moving = AddMovingModel( root, "spade", shape.Bones, ModelPath( mount, shape.Path ) );
		var spade = root.AddComponent<VehicleSpade>();
		(spade.MountName, spade.Vehicle, spade.Crew, spade.Blade) = (mount, vehicle.Component, crew, moving.Bones[SpadeShape.Blade]);
		spade.Tubes = [.. SpadeShape.Tubes.Select( bone => moving.Bones[bone] )];
		spade.Rods = [.. SpadeShape.Rods.Select( bone => moving.Bones[bone] )];
		(spade.Hinge, spade.Cylinder, spade.Pin) = (shape.Hinge, shape.Cylinder, shape.Pin);
		(spade.Angle, spade.Edge) = (shape.Angle, shape.Edge);
		foreach ( var part in shape.Solids )
		{
			AddTarget( root, part, spade.Blade, shape.Hinge );
			var solid = AddPoint( root, "spade_solid", new( part.Center ) ).AddComponent<BoxCollider>();
			solid.Scale = part.Size;
			spade.Solids.Add( solid );
		}
		if ( Own<VehicleTurret>( root ) is { } turret ) (spade.Turret, turret.Spade) = (turret, spade);
		if ( Own<VehicleTracks>( root ) is { } tracks ) tracks.Spade = spade;
	}

	/// <summary>Adds the forks of a forklift, and what raises them.</summary>
	void AddLift( GameObject root, VehicleCrew crew, string mount )
	{
		var shape = Shape.Lift;
		var moving = AddMovingModel( root, "lift", shape.Bones, ModelPath( mount, shape.Path ) );
		var lift = root.AddComponent<VehicleLift>();
		lift.Crew = crew;
		lift.Forks = moving.Bones[LiftShape.ForkBone];
		lift.Mast = moving.Bones[LiftShape.MastBone];
		lift.Most = shape.Most;
		// All solid boxes but the last one are the tines. A load is right on top of them.
		var tines = BBox.FromPoints( shape.Solids.SkipLast( 1 ).SelectMany( part => part.Corners ) );
		lift.Load = new( tines.Mins.WithZ( tines.Maxs.z ), tines.Maxs + Vector3.Up * 3 );
		foreach ( var part in shape.Solids )
			moving.AddPoint( LiftShape.ForkBone, "fork_solid", part.Center ).AddComponent<BoxCollider>().Scale = part.Size;
	}
}
