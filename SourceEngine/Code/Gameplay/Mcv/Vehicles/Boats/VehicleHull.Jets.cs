using System;

namespace Source1.Mcv;

/// <summary>Drives a boat with water jets, or with a propeller or tracks that push it in the same way.</summary>
public sealed partial class VehicleHull
{
	const float IdleRpm = 600;
	/// <summary>Time constant of the engines as they speed up and slow down, in seconds.</summary>
	const float SpoolTime = 0.9f;
	/// <summary>Fraction of the energy of the water that runs into the intake that the pump recovers.</summary>
	const float RamRecovery = 0.7f;

	/// <summary>How far the engines turn above idling, from 0 to 1. A clutch lets nothing turn below that.</summary>
	internal float RevFraction => MaxRpm > IdleRpm ? ((Rpm - IdleRpm) / (MaxRpm - IdleRpm)).Clamp( 0, 1 ) : 0;

	/// <summary>
	/// Adds the thrust: mass flow times the speed that the water gains. To go astern, a bucket turns the jets ahead, which stops the boat
	/// within a few of its lengths.
	/// </summary>
	void ApplyJetThrust( HullMotion motion, DriverControls controls, float intakeDepth, float dt )
	{
		// In meters per second.
		const float StoppedSpeed = 0.3f;
		const float TurnInPlaceThrottle = 0.8f;
		var speed = motion.ForwardSpeed;
		var isStopping = controls.IsEngineOn && controls.IsLocked && MathF.Abs( speed ) > StoppedSpeed;
		var isPulling = controls.IsEngineOn && controls.IsThrottleDown && !controls.IsLocked;
		// With only a steering key held, the buckets are half down, and the jets just push sideways.
		var isTurning = CanTurnInPlace && controls.IsEngineOn && !isPulling && !isStopping && MathF.Abs( controls.Steering ) > 0.1f;
		JetAngle = controls.IsEngineOn ? MaxDeflection * controls.Steering : 0;
		var targetSpool = 0f;
		if ( isPulling || isStopping ) targetSpool = 1;
		else if ( isTurning ) targetSpool = TurnInPlaceThrottle;
		_spool += (targetSpool - _spool) * MathF.Min( 1, dt / SpoolTime );
		IsAstern = isStopping ? speed > 0 : isPulling && controls.IsReversing;

		// The jets suck in air when the intake leaves the water.
		var intakeFill = (intakeDepth / Units.InchesPerMeter / 0.1f).Clamp( 0, 1 );
		Rpm = controls.IsEngineOn ? MathX.Lerp( IdleRpm, MaxRpm, _spool ) : 0;
		Thrust = _spool * intakeFill;
		if ( _spool < 0.01f || intakeFill <= 0 || PumpFlow <= 0 || Nozzles.Count == 0 ) return;

		// Power goes with the cube of the pump's speed. The governor holds a boat with power to spare at its top speed.
		var topSpeed = MathF.Max( WaterSpeedMph > 0 ? WaterSpeedMph : controls.TopSpeedMph, 1 ) * Units.MetersPerSecondPerMph;
		var power = Horsepower * Units.WattsPerHorsepower * PumpEfficiency * GetPowerScale( controls ) * _spool * _spool * _spool
			* ComputeGovernor( topSpeed, speed );
		var massFlow = Units.WaterDensity * PumpFlow * _spool;
		var jetSpeed = MathF.Sqrt( 2 * power / massFlow + RamRecovery * MathF.Max( speed, 0 ) * MathF.Max( speed, 0 ) );
		var angle = (MaxDeflection * controls.Steering).DegreeToRadian();
		var aheadFraction = IsAstern ? -AsternThrustFraction : 1;
		if ( isTurning ) aheadFraction = 0;
		var aheadForce = motion.Rotation.Forward * (massFlow * intakeFill * (jetSpeed * MathF.Cos( angle ) * aheadFraction - speed));
		var sideForce = motion.Rotation.Left
			* (massFlow * intakeFill * jetSpeed * MathF.Sin( angle ) * (IsAstern ? AsternThrustFraction : 1));
		var force = aheadForce + sideForce;
		foreach ( var nozzle in Nozzles ) AddForce( motion.ArmTo( nozzle / Units.InchesPerMeter ), force / Nozzles.Count );
	}

	/// <summary>Power that players have set for the Sandbox game's vehicle, as a fraction of the boat's own.</summary>
	float GetPowerScale( DriverControls controls ) => controls.Horsepower / MathF.Max( Horsepower, 0.01f );

	/// <summary>Fraction of the power that is left at a speed: 1 up to the top speed, and 0 from 5% above it.</summary>
	static float ComputeGovernor( float topSpeed, float speed ) =>
		((topSpeed * 1.05f - MathF.Abs( speed )) / (topSpeed * 0.05f)).Clamp( 0, 1 );
}
