using System;

namespace Source1.Mcv;

/// <summary>Adds the sounds, the exhaust and the lights.</summary>
internal sealed partial class VehicleBuilder
{
	/// <summary>
	/// Adds the Sandbox game's sounds of a vehicle, without those of its engine. That is a racing engine that bangs whenever it shifts up
	/// or slows down. Here, only <see cref="VehicleExhaust"/> makes bangs. Belts and water don't screech as tires do.
	/// </summary>
	void AddSounds( GameObject stock ) => _sounds = new SandboxComponent( _root, SoundsTypeName )
		.CopyFrom( stock, _definition.HasTires ? ["States"] : ["States", "SkidSound"] )
		.Set( "Vehicle", _vehicle.Component )
		.Set( "Exhaust", _root )
		.Set( "ShiftPops", false )
		.Set( "LimiterRate", 0f )
		.Set( "CrackleRate", 0f );

	/// <summary>Adds the sound of the engine and of the tracks.</summary>
	void AddEngineSound()
	{
		var (maxRpm, isDiesel) = (_definition.MaxRpm, _definition.IsDiesel);
		var engine = _root.AddComponent<VehicleEngineSound>();
		engine.Vehicle = _vehicle.Component;
		engine.Hull = _hull;
		engine.MountName = _mountName;
		engine.MaxRpm = maxRpm;
		engine.IdleRpm = _definition.IdleRpm > 0 ? _definition.IdleRpm
			: MathF.Max( maxRpm * (isDiesel ? 0.24f : 0.18f), isDiesel ? 450 : 600 );
		// Shots of the cylinders per second. A big engine has two pipes, with half of its cylinders in each.
		var firingRate = maxRpm * _definition.Cylinders / (_definition.IsTwoStroke ? 60 : 120);
		while ( firingRate > 190 ) firingRate /= 2;
		engine.MaxFiringRate = firingRate;
		engine.Kind = EngineKind;
		engine.Volume = MathF.Pow( _definition.Horsepower / 100, 0.2f ).Clamp( 0.5f, 1.3f );
		engine.HasTracks = _shape.Tracks is not null;
	}

	/// <summary>The recorded engine that this one sounds the most like.</summary>
	VehicleEngineSound.EngineKind EngineKind
	{
		get
		{
			if ( _definition.Cylinders == 1 )
				return _definition.IsTwoStroke ? VehicleEngineSound.EngineKind.TwoStroke : VehicleEngineSound.EngineKind.Single;
			if ( _definition.IsDiesel ) return VehicleEngineSound.EngineKind.Diesel;
			return _definition.Cylinders > 4 ? VehicleEngineSound.EngineKind.Truck : VehicleEngineSound.EngineKind.Car;
		}
	}

	/// <summary>Adds the smoke and the bangs of the exhaust.</summary>
	void AddExhaust( VehicleDefinition.ExhaustPipe pipe )
	{
		_exhaust = _root.AddComponent<VehicleExhaust>();
		_exhaust.Vehicle = _vehicle.Component;
		_exhaust.Sounds = _sounds.Component;
		_exhaust.Hull = _hull;
		// The pipe of a long-tail boat swings around with its motor.
		var origin = _motor is null ? Vector3.Zero : _shape.LongTailMotor.Pivot;
		_exhaust.Pipe = AddPoint( _motor ?? _root, "exhaust", new( pipe.End - origin, Rotation.LookAt( pipe.Direction ) ) );
		_exhaust.MountName = _mountName;
		_exhaust.IsDiesel = _definition.IsDiesel;
		_exhaust.MaxRpm = _definition.MaxRpm;
		_exhaust.Size = MathF.Sqrt( _definition.Horsepower / 60 ).Clamp( 0.7f, 1.6f );
		_sounds.Set( "Exhaust", _exhaust.Pipe );
	}

	/// <summary>Adds the headlights, with their low and high beams.</summary>
	void AddLights( GameObject stock ) => _lights = new SandboxComponent( _root, LightsTypeName )
		.CopyFrom( stock )
		.Set( "Vehicle", _vehicle.Component )
		.Set( "LowBeams", AddHeadlights( "headlight", shadows: true ) )
		.Set( "HighBeams", AddHeadlights( "high_beam", shadows: false ) );

	/// <summary>Adds the light of the left and the right headlight.</summary>
	List<SpotLight> AddHeadlights( string name, bool shadows ) => new[] { 1, -1 }.Select( side =>
	{
		var left = _definition.Headlight;
		var place = side < 0 && _definition.RightHeadlight is { } right ? right : left.WithY( left.y * side );
		var lamp = AddPoint( _root, $"{name}_{(side > 0 ? 'l' : 'r')}", new( place ) );
		lamp.Tags.Add( "light_spot", "light" );
		var light = lamp.AddComponent<SpotLight>();
		light.Shadows = shadows;
		return light;
	} ).ToList();
}
