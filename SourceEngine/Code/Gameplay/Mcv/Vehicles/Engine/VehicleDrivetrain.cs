using System;

namespace Source1.Mcv;

/// <summary>Adds what the Sandbox game's vehicles lack on wheels: air drag, locked axles and a low range.</summary>
/// <remarks>A real driver pulls a lever for the low range. Here it engages by itself on a slope that first gear might not climb.</remarks>
[Title( "Vehicle Drivetrain" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleDrivetrain : Component
{
	/// <summary>In meters per second squared.</summary>
	const float Gravity = 9.81f;
	/// <summary>Slope from which the low range engages, in degrees.</summary>
	const float LowRangeEngageSlope = 12;
	/// <summary>Slope below which it disengages, in degrees. Much lower, so that it doesn't toggle on a bumpy slope.</summary>
	const float LowRangeReleaseSlope = 6;
	/// <summary>The low range only engages below this speed, in meters per second.</summary>
	const float MaxLowRangeEngageSpeed = 5;

	/// <summary>The Sandbox game's component that drives the vehicle and has its gears.</summary>
	[Property] public Component Vehicle { get; set; }
	/// <summary>Drag coefficient in air times frontal area, in square meters.</summary>
	[Property] public float DragArea { get; set; }
	/// <summary>Ratios of the forward gears in high range, the lowest gear first.</summary>
	[Property] public List<float> Gears { get; set; } = [];
	/// <summary>How many times lower the gears of the low range are. 1 for a vehicle without one.</summary>
	[Property] public float LowRange { get; set; } = 1;
	/// <summary>Acceleration in a gear with a ratio of 1, in meters per second squared.</summary>
	[Property] public float DirectDriveAcceleration { get; set; }
	/// <summary>Whether the front wheels are driven too.</summary>
	[Property] public bool FrontDrive { get; set; } = true;
	/// <summary>Fraction of the weight on the front wheels on level ground.</summary>
	[Property] public float FrontWeightFraction { get; set; } = 0.5f;
	/// <summary>Height of the center of mass as a fraction of the wheelbase.</summary>
	[Property] public float MassCenterHeightRatio { get; set; }

	/// <summary>Number of low-range gears in use, from the lowest up, or 0 in high range.</summary>
	int _lowGearCount;
	/// <summary>Fraction of the torque that the front axle was last given, or -1 before the first time.</summary>
	float _frontTorqueFraction = -1;

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || GetComponent<Rigidbody>() is not { } body ) return;
		var speed = body.Velocity.Length / Units.InchesPerMeter;
		if ( speed > 1 )
			body.ApplyForce( body.Velocity * (-0.5f * Units.AirDensity * DragArea * speed) );

		if ( Vehicle is null ) return;
		// In radians.
		var climb = MathF.Asin( WorldRotation.Forward.z.Clamp( -1, 1 ) );
		SplitTorque( climb );
		var slope = MathF.Abs( climb ).RadianToDegree();
		var low = 0;
		var isInLowRange = LowRange > 1
			&& (_lowGearCount > 0 ? slope > LowRangeReleaseSlope : slope > LowRangeEngageSlope && speed < MaxLowRangeEngageSpeed);
		// Offers only the gears that can climb this slope. Otherwise, spinning wheels would make it shift up and roll back down.
		if ( isInLowRange )
			low = Math.Max( 1, Gears.Count( gear =>
				gear * LowRange * DirectDriveAcceleration > Gravity * MathF.Sin( slope.DegreeToRadian() ) ) );
		if ( low == _lowGearCount || Game.TypeLibrary.GetPropertyValue( Vehicle, "Engine" ) is not { } engine ) return;
		_lowGearCount = low;
		var gears = low > 0 ? Gears.Take( low ).Select( gear => gear * LowRange ) : Gears;
		Game.TypeLibrary.SetProperty( engine, "GearRatios", gears.ToList() );
	}

	/// <summary>
	/// Splits the torque by the load on each axle, as locked axles do. Without this, the unloaded front wheels would spin on a steep climb
	/// while the rear ones stand still.
	/// </summary>
	/// <param name="climb">Pitch of the vehicle in radians.</param>
	void SplitTorque( float climb )
	{
		var front = FrontDrive ? (FrontWeightFraction - MassCenterHeightRatio * MathF.Tan( climb.Clamp( -1, 1 ) )).Clamp( 0.1f, 0.9f ) : 0;
		if ( MathF.Abs( front - _frontTorqueFraction ) < 0.02f ) return;
		_frontTorqueFraction = front;
		foreach ( var (axle, share) in new[] { ("FrontAxle", front), ("RearAxle", 1 - front) } )
			if ( Game.TypeLibrary.GetPropertyValue( Vehicle, axle ) is { } tuning )
				Game.TypeLibrary.SetProperty( tuning, "TorqueFactor", share );
	}
}
