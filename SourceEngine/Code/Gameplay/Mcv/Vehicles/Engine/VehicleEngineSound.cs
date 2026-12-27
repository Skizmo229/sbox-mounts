using System;

namespace Source1.Mcv;

/// <summary>The sound of a vehicle's engine, and of its tracks if it has any. Every machine makes its own.</summary>
[Title( "Vehicle Engine Sound" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleEngineSound : Component
{
	/// <summary>Highest increase of the engine's speed per second, as a fraction of <see cref="MaxRpm"/>.</summary>
	const float SpinUpRate = 1.5f;
	/// <summary>The same for a decrease.</summary>
	const float SpinDownRate = 0.8f;
	/// <summary>Duration of starting the engine, in seconds. It revs up once it catches, and then settles.</summary>
	const float StartTime = 1.1f;
	/// <summary>How much of that the starter turns the engine over, in seconds.</summary>
	const float CrankingTime = 0.45f;
	/// <summary>Distance that a tank goes between two clanks of its tracks, in inches.</summary>
	const float ClankSpacing = 24;

	/// <summary>What the engine sounds like. Cast to <see cref="EngineSynthesizer.EngineKind"/>, so both have the same order.</summary>
	public enum EngineKind { Car, Truck, Diesel, TwoStroke, Single }

	/// <summary>The Sandbox game's component that drives the vehicle.</summary>
	[Property] public Component Vehicle { get; set; }
	/// <summary>For a boat: the hull, which has the engine's speed.</summary>
	[Property] public VehicleHull Hull { get; set; }
	/// <summary>Name of the mount that has the game's sounds.</summary>
	[Property] public string MountName { get; set; }
	/// <summary>What the engine sounds like.</summary>
	[Property] public EngineKind Kind { get; set; }
	/// <summary>Highest engine speed in rpm.</summary>
	[Property] public float MaxRpm { get; set; } = 4000;
	/// <summary>Idle speed in rpm.</summary>
	[Property] public float IdleRpm { get; set; } = 700;
	/// <summary>Cylinders firing per second into one exhaust pipe at the highest engine speed.</summary>
	[Property] public float MaxFiringRate { get; set; } = 130;
	/// <summary>Volume of the engine. 1 is that of 100 horsepower.</summary>
	[Property] public float Volume { get; set; } = 1;
	/// <summary>Whether to play the sound of tracks too.</summary>
	[Property] public bool HasTracks { get; set; }

	readonly LayeredSound _engineSound = new(), _trackSound = new();
	Rigidbody _body;
	float _rpm;
	/// <summary>From 0 to 1.</summary>
	float _load;
	/// <summary>In inches per second.</summary>
	float _trackSpeed;
	bool _wasOn;
	TimeSince _sinceStart;

	protected override void OnUpdate()
	{
		if ( Application.IsHeadless ) return;
		if ( Sandbox.Mounting.Directory.Get( MountName ) is not SourceGameMount { IsMounted: true } mount ) return;
		UpdateSpeed();
		var revs = _rpm / MathF.Max( MaxRpm, 1 );
		var volume = Volume * (0.4f + 0.6f * MathF.Pow( revs.Clamp( 0, 1 ), 0.8f )) * (0.7f + 0.3f * _load);
		// Fades out as the engine stops.
		if ( !_wasOn ) volume *= (_rpm / IdleRpm).Clamp( 0, 1 );
		_engineSound.Play( GameObject, (EngineSynthesizer.EngineKind)(int)Kind, mount, revs * MaxFiringRate, volume, _load );

		if ( !HasTracks ) return;
		_body ??= GetComponent<Rigidbody>();
		var speed = _body.IsValid() ? MathF.Abs( _body.Velocity.Dot( WorldRotation.Forward ) ) : 0;
		_trackSpeed = _trackSpeed.LerpTo( speed, MathF.Min( Time.Delta * 8, 1 ) );
		var trackVolume = 0.9f * (_trackSpeed / 300).Clamp( 0, 1 );
		_trackSound.Play( GameObject, EngineSynthesizer.EngineKind.Tracks, mount, _trackSpeed / ClankSpacing, trackVolume, load: 1 );
	}

	protected override void OnDisabled()
	{
		_engineSound.Stop();
		_trackSound.Stop();
	}

	void UpdateSpeed()
	{
		var isOn = Vehicle.Read<bool>( "IsEngineOn" );
		if ( isOn && !_wasOn ) _sinceStart = 0;
		_wasOn = isOn;
		var isPulling = isOn && Vehicle.Read<bool>( "ThrottleDown" );
		_load = _load.Approach( isPulling ? 1 : 0, Time.Delta * (isPulling ? 5 : 3) );

		var wanted = isOn ? MathF.Max( SandboxVehicle.ReadRpm( Vehicle, Hull ), IdleRpm ).Clamp( 0, MaxRpm * 1.05f ) : 0;
		if ( isOn && _sinceStart < StartTime )
		{
			if ( _sinceStart < CrankingTime ) wanted = _rpm = IdleRpm * (0.3f + 0.06f * MathF.Sin( _sinceStart * 40 ));
			else wanted = MathF.Max( wanted, IdleRpm * 1.7f );
		}
		_rpm = _rpm.Approach( wanted, MaxRpm * Time.Delta * (wanted > _rpm ? SpinUpRate : SpinDownRate) );
	}
}
