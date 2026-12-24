using System;

namespace Source1.Mcv;

/// <summary>Adds what is heard and seen of a vehicle's engine, and its lamps.</summary>
internal sealed partial record VehicleDefinition
{
	/// <summary>
	/// Adds the Sandbox game's sounds of a vehicle, without those of its engine. That is a racing engine that bangs whenever it shifts up
	/// or slows down. Here, only <see cref="VehicleExhaust"/> makes bangs. Belts and water don't screech as tires do.
	/// </summary>
	Part AddSounds( GameObject root, GameObject stock, Part vehicle ) => new Part( root, Sounds )
		.CopyFrom( stock, HasTyres ? ["States"] : ["States", "SkidSound"] )
		.Set( "Vehicle", vehicle.Component )
		.Set( "Exhaust", root )
		.Set( "ShiftPops", false )
		.Set( "LimiterRate", 0f )
		.Set( "CrackleRate", 0f );

	/// <summary>Adds the sound of the engine, and of the tracks.</summary>
	void AddEngine( GameObject root, string mount, Part vehicle, VehicleHull hull )
	{
		var engine = root.AddComponent<VehicleEngine>();
		engine.Vehicle = vehicle.Component;
		engine.Hull = hull;
		engine.MountName = mount;
		engine.MaxRpm = MaxRpm;
		engine.IdleRpm = IdleRpm > 0 ? IdleRpm : MathF.Max( MaxRpm * (IsDiesel ? 0.24f : 0.18f), IsDiesel ? 450 : 600 );
		// How many times the cylinders fire in a second at most. A big engine has two pipes, with half of its cylinders in each.
		var beats = MaxRpm * Cylinders / (IsTwoStroke ? 60 : 120);
		while ( beats > 190 ) beats /= 2;
		engine.Beats = beats;
		engine.Kind = EngineKind;
		engine.Volume = MathF.Pow( Horsepower / 100, 0.2f ).Clamp( 0.5f, 1.3f );
		engine.HasTracks = Shape.Tracks is not null;
	}

	/// <summary>The kind of engine that this one sounds the most like.</summary>
	VehicleEngine.Kinds EngineKind
	{
		get
		{
			if ( Cylinders == 1 ) return IsTwoStroke ? VehicleEngine.Kinds.TwoStroke : VehicleEngine.Kinds.Single;
			if ( IsDiesel ) return VehicleEngine.Kinds.Diesel;
			return Cylinders > 4 ? VehicleEngine.Kinds.Truck : VehicleEngine.Kinds.Car;
		}
	}

	/// <summary>Where an exhaust pipe ends.</summary>
	/// <param name="End">Center of the open end of the pipe.</param>
	/// <param name="Direction">Direction that the pipe points in there.</param>
	public readonly record struct Pipe( Vector3 End, Vector3 Direction );

	/// <summary>Adds the smoke and the bangs of the exhaust.</summary>
	/// <param name="root">The vehicle.</param>
	/// <param name="mount">Name of the mount.</param>
	/// <param name="pipe">The end of the exhaust pipe.</param>
	/// <param name="vehicle">What drives the vehicle.</param>
	/// <param name="sounds">What makes the bangs.</param>
	/// <param name="hull">What drives a boat.</param>
	/// <param name="motor">A motor that swings around, and the pipe with it, or null.</param>
	void AddExhaust( GameObject root, string mount, Pipe pipe, Part vehicle, Part sounds, VehicleHull hull, GameObject motor )
	{
		var exhaust = root.AddComponent<VehicleExhaust>();
		exhaust.Vehicle = vehicle.Component;
		exhaust.Sounds = sounds.Component;
		exhaust.Hull = hull;
		var origin = motor is null ? Vector3.Zero : Shape.Motor.Pivot;
		exhaust.Pipe = AddPoint( motor ?? root, "exhaust", new( pipe.End - origin, Rotation.LookAt( pipe.Direction ) ) );
		exhaust.MountName = mount;
		exhaust.IsDiesel = IsDiesel;
		exhaust.MaxRpm = MaxRpm;
		exhaust.Size = MathF.Sqrt( Horsepower / 60 ).Clamp( 0.7f, 1.6f );
		sounds.Set( "Exhaust", exhaust.Pipe );
	}

	/// <summary>Adds the headlights, with their low and high beams.</summary>
	void AddLights( GameObject root, GameObject stock, Part vehicle ) => new Part( root, Lights )
		.CopyFrom( stock )
		.Set( "Vehicle", vehicle.Component )
		.Set( "LowBeams", AddHeadlights( root, "headlight", shadows: true ) )
		.Set( "HighBeams", AddHeadlights( root, "high_beam", shadows: false ) );

	/// <summary>Adds the light of the left and the right headlight.</summary>
	List<SpotLight> AddHeadlights( GameObject root, string name, bool shadows ) => new[] { 1, -1 }.Select( side =>
	{
		var place = side < 0 && OtherHeadlight is { } other ? other : Headlight.WithY( Headlight.y * side );
		var lamp = AddPoint( root, $"{name}_{(side > 0 ? 'l' : 'r')}", new( place ) );
		lamp.Tags.Add( "light_spot", "light" );
		var light = lamp.AddComponent<SpotLight>();
		light.Shadows = shadows;
		return light;
	} ).ToList();
}
