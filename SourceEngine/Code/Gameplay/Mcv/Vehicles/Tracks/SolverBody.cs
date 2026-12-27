namespace Source1.Mcv;

/// <summary>
/// A copy of a physics body's velocity that a solver changes until its impulses are final. In inches, kilograms and seconds.
/// </summary>
internal sealed class SolverBody( PhysicsBody body, Vector3 velocity )
{
	readonly Vector3 _center = body.MassCenter, _inertia = body.Inertia;
	readonly Rotation _inertiaRotation = body.Rotation * body.InertiaRotation;
	readonly float _mass = body.Mass;
	Vector3 _velocity = velocity, _angularVelocity = body.AngularVelocity;

	public Vector3 Velocity => _velocity;

	public Vector3 VelocityAt( Vector3 point ) => _velocity + _angularVelocity.Cross( point - _center );

	public float AngularSpeedAbout( Vector3 axis ) => _angularVelocity.Dot( axis );

	/// <summary>Speed that a point gains in a direction from a unit impulse there.</summary>
	public float InverseEffectiveMass( Vector3 point, Vector3 direction )
	{
		var torque = (point - _center).Cross( direction );
		return 1 / _mass + ApplyInverseInertia( torque ).Dot( torque );
	}

	public float InverseInertiaAbout( Vector3 axis ) => ApplyInverseInertia( axis ).Dot( axis );

	public void ApplyImpulseAt( Vector3 point, Vector3 impulse )
	{
		_velocity += impulse / _mass;
		_angularVelocity += ApplyInverseInertia( (point - _center).Cross( impulse ) );
	}

	public void ApplyAngularImpulse( Vector3 impulse ) => _angularVelocity += ApplyInverseInertia( impulse );

	Vector3 ApplyInverseInertia( Vector3 torque )
	{
		var local = _inertiaRotation.Inverse * torque;
		return _inertiaRotation * new Vector3( local.x / _inertia.x, local.y / _inertia.y, local.z / _inertia.z );
	}
}
