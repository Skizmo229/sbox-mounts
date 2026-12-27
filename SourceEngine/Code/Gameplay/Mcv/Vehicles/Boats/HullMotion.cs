namespace Source1.Mcv;

/// <summary>How a boat lies and moves in a tick, in meters, seconds and radians.</summary>
/// <param name="Origin">From the center of mass to the boat's origin, in world axes.</param>
internal readonly record struct HullMotion( Rotation Rotation, Vector3 Origin, Vector3 Velocity, Vector3 AngularVelocity )
{
	internal float ForwardSpeed => Velocity.Dot( Rotation.Forward );

	/// <summary>From the center of mass to a point on the boat, in world axes.</summary>
	internal Vector3 ArmTo( Vector3 point ) => Rotation * point + Origin;

	/// <summary>Velocity of the point at the end of an arm.</summary>
	internal Vector3 VelocityAt( Vector3 arm ) => Velocity + AngularVelocity.Cross( arm );
}
