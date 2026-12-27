using System;

namespace Source1.Mcv;

/// <summary>The driver's controls as the Sandbox game's vehicle has them, and the power and speed that players have set for it.</summary>
/// <param name="IsEngineOn">The engine runs while there is a driver.</param>
/// <param name="IsLocked">Whether the handbrake or the game itself keeps the wheels from turning.</param>
/// <param name="Steering">From -1 to 1. Right is positive.</param>
/// <param name="Gear">Index of the forward gear.</param>
/// <param name="TopSpeedMph">Ahead or in reverse, whichever the vehicle is in.</param>
internal readonly record struct DriverControls(
	bool IsEngineOn,
	bool IsThrottleDown,
	bool IsReversing,
	bool IsLocked,
	float Brake,
	float Steering,
	int Gear,
	float Horsepower,
	float TopSpeedMph )
{
	/// <param name="vehicle">The Sandbox game's component. Without it, the wheels count as locked.</param>
	internal static DriverControls Read( Component vehicle )
	{
		if ( !vehicle.IsValid() ) return new() { IsLocked = true };
		var engine = vehicle.Read<object>( "Engine" );
		var isReversing = vehicle.Read<bool>( "Reversing" );
		return new(
			IsEngineOn: vehicle.Read<bool>( "IsEngineOn" ),
			IsThrottleDown: vehicle.Read<bool>( "ThrottleDown" ),
			IsReversing: isReversing,
			IsLocked: vehicle.Read<bool>( "WheelsLocked" ),
			Brake: vehicle.Read<float>( "BrakeInput" ),
			Steering: (vehicle.Read<float>( "SteerAngle" ) / VehicleTracks.MaxSteeringDegrees).Clamp( -1, 1 ),
			Gear: vehicle.Read<int>( "Gear" ),
			Horsepower: SandboxVehicle.ReadFrom<float>( engine, "Horsepower" ),
			TopSpeedMph: SandboxVehicle.ReadFrom<float>( engine, isReversing ? "MaxReverseSpeed" : "MaxSpeed" ) );
	}
}
