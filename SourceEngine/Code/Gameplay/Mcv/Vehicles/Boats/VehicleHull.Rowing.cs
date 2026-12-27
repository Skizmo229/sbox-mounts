using System;

namespace Source1.Mcv;

/// <summary>Drives a boat with two oars. Side 0 is the left oar, and side 1 the right one.</summary>
public sealed partial class VehicleHull
{
	/// <summary>The drive: the fraction of a stroke with the blades in the water. A stroke starts with it.</summary>
	internal const float DriveFraction = 0.5f;
	/// <summary>Phase at which the rower waits for the next stroke, with the blades out of the water.</summary>
	internal const float RestPhase = 0.75f;

	/// <summary>
	/// Adds the forces on the blades. The rower keeps up a constant power, so the force falls with the boat's speed. All of it comes in the
	/// drive of each stroke.
	/// </summary>
	void ApplyRowing( HullMotion motion, DriverControls controls, float dt )
	{
		const float OarEfficiency = 0.7f;
		// What is left of that when the oars are rowed backwards.
		const float BackingEfficiency = 0.6f;
		// Below this speed of the boat the blades slip, in meters per second.
		const float BladeSlipSpeed = 0.8f;
		// Drag of a blade held across the flow, in newtons per m/s and per (m/s)². The linear part stops a slow boat soon.
		const float LinearBladeDrag = 150;
		const float QuadraticBladeDrag = 90;
		UpdateStroke( controls, dt );
		var speed = motion.ForwardSpeed;
		for ( var side = 0; side < Math.Min( Blades.Count, 2 ); side++ )
		{
			var arm = motion.ArmTo( Blades[side] / Units.InchesPerMeter );
			var forward = motion.Rotation.Forward.WithZ( 0 ).Normal;
			var hold = side == 0 ? OarHold.x : OarHold.y;
			if ( hold > 0 )
			{
				var bladeSpeed = motion.VelocityAt( arm ).Dot( forward );
				AddForce( arm, forward * (-bladeSpeed * (LinearBladeDrag + QuadraticBladeDrag * MathF.Abs( bladeSpeed )) * hold) );
			}
			var effort = (side == 0 ? OarEffort.x : OarEffort.y) * (1 - hold);
			if ( effort == 0 || StrokePhase >= DriveFraction ) continue;
			// The rower can't push the boat past its top speed, but can always slow it down.
			var topSpeed = MathF.Max( controls.TopSpeedMph, 0.5f ) * Units.MetersPerSecondPerMph;
			var governor = MathF.Sign( effort ) == MathF.Sign( speed ) ? ComputeGovernor( topSpeed, speed ) : 1;
			var averageForce = OarEfficiency * (effort < 0 ? BackingEfficiency : 1) * RowingPower * GetPowerScale( controls ) / 2
				/ MathF.Max( MathF.Abs( speed ), BladeSlipSpeed );
			// Averages 1 over a whole stroke.
			var pulse = MathF.Sin( MathF.PI * StrokePhase / DriveFraction ) * MathF.PI / (2 * DriveFraction);
			AddForce( arm, forward * (effort * averageForce * pulse * governor) );
		}
	}

	/// <summary>Moves the oars on by one tick. One oar rowed backwards turns the boat on the spot, and two held blades stop it.</summary>
	void UpdateStroke( DriverControls controls, float dt )
	{
		var isOn = controls.IsEngineOn;
		var isStopping = isOn && controls.IsLocked;
		var direction = 0;
		if ( isOn && controls.IsThrottleDown && !isStopping ) direction = controls.IsReversing ? -1 : 1;
		var steering = isOn && !isStopping ? controls.Steering : 0;
		OarEffort = new( (direction + steering).Clamp( -1, 1 ), (direction - steering).Clamp( -1, 1 ) );
		// Going ahead, the rower turns by holding the oar on the inside of the turn while the other one pulls on.
		var insideHold = direction > 0 ? MathF.Abs( steering ) : 0;
		if ( isStopping ) OarHold = Vector2.One;
		else OarHold = steering > 0 ? new( 0, insideHold ) : new( insideHold, 0 );
		IsAstern = direction < 0;
		var isRowing = OarEffort.x != 0 || OarEffort.y != 0;
		Thrust = 0;

		// The rower finishes a stroke before they stop, and starts the next one from there.
		var (previousPhase, isMoving) = (StrokePhase, isRowing || MathF.Abs( StrokePhase - RestPhase ) > 0.02f);
		if ( isMoving ) StrokePhase = (StrokePhase + dt * StrokeRate / 60) % 1;
		if ( !isRowing && previousPhase < RestPhase && StrokePhase >= RestPhase ) StrokePhase = RestPhase;
		Rpm = isMoving ? StrokeRate : 0;
	}
}
