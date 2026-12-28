using System;

namespace Source1.Mcv;

/// <summary>Turns the steered wheels no farther than a vehicle can take at its speed. Narrow ones would tip over or slide.</summary>
/// <remarks>
/// The Sandbox game's vehicle steers less the faster it goes, in a straight line between a slow and a fast speed. That line lies above what
/// such a vehicle can do, so this keeps moving its fast end to the current speed.
/// </remarks>
internal sealed class CorneringLimit
{
	/// <summary>Speed that the steering was last limited for.</summary>
	float _speedMph;

	/// <summary>Sets the limit for the current speed. Called on the host in every tick.</summary>
	/// <param name="vehicle">The Sandbox game's component that drives the vehicle.</param>
	/// <param name="wheelbase">Distance between the axles, in inches.</param>
	/// <param name="maxCorneringG">Highest lateral acceleration, in g.</param>
	internal void Apply( Component vehicle, Rigidbody body, float wheelbase, float maxCorneringG )
	{
		if ( wheelbase <= 0 || !vehicle.IsValid() ) return;
		if ( Game.TypeLibrary.GetPropertyValue( vehicle, "Steering" ) is not { } steering ) return;
		if ( Game.TypeLibrary.GetPropertyValue( steering, "SpeedSlow" ) is not float slow ) return;
		if ( Game.TypeLibrary.GetPropertyValue( steering, "DegreesSlow" ) is not float maxDegrees ) return;
		var forwardSpeed = MathF.Abs( body.Velocity.Dot( vehicle.WorldRotation.Forward ) );
		var speed = MathF.Max( forwardSpeed / Units.InchesPerSecondPerMph, slow + 0.5f );
		if ( MathF.Abs( speed - _speedMph ) < 0.25f ) return;
		_speedMph = speed;
		var inches = speed * Units.InchesPerSecondPerMph;
		var angle = MathF.Atan( wheelbase * maxCorneringG * Units.Gravity / (inches * inches) ).RadianToDegree();
		// Negative for wheels at the back, which turn the other way.
		var degrees = MathF.CopySign( MathF.Min( angle, MathF.Abs( maxDegrees ) ), maxDegrees );
		Game.TypeLibrary.SetProperty( steering, "SpeedFast", speed );
		Game.TypeLibrary.SetProperty( steering, "DegreesFast", degrees );
		Game.TypeLibrary.SetProperty( steering, "DegreesBoost", degrees );
	}
}
