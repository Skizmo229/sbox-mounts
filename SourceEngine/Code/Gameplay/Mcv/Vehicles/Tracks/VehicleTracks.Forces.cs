using System;

namespace Source1.Mcv;

/// <summary>
/// Works out the impulses of a tick: first the suspension, and then brakes, steering gear and contacts with a sequential impulse solver.
/// </summary>
public sealed partial class VehicleTracks
{
	/// <summary>Sideways grip relative to that along the belt. The pads bend, or turning would take all the grip of both belts.</summary>
	const float LateralGripFraction = 0.7f;
	/// <summary>Fraction of critical damping.</summary>
	const float DampingRatio = 0.5f;
	/// <summary>Fraction of the damping at each end, where the shock absorbers are. The rest is friction in the other wheels.</summary>
	const float EndDampingFraction = 0.35f;
	const int SolverIterations = 12;
	/// <summary>Beyond this distance from where it was parked, the vehicle counts as parked in the new place, in inches.</summary>
	const float ParkedTolerance = 1;
	/// <summary>Speed at which it goes back within that distance, in inches per second.</summary>
	const float ParkedReturnSpeed = 3;

	/// <summary>Ties the speeds of both belts together. Each speed times its factor gives the same.</summary>
	readonly record struct SteeringGear( float LeftFactor, float RightFactor, float MaxImpulse );

	/// <summary>Center of mass where the vehicle was parked.</summary>
	Vector3? _parkedPosition;

	/// <summary>Pushes the body up with the springs and shock absorbers of the road wheels.</summary>
	void ApplySuspension( SolverBody solverBody, Vector3 gravity, float weight, float dt )
	{
		var count = RoadWheels.Count;
		// The gravity of this tick is no bounce, so the shock absorbers don't work against it.
		var gravityStep = gravity * dt;
		var stiffness = weight / (count * 2 * Sag);
		var damping = DampingRatio * MathF.Sqrt( gravity.Length / Sag ) * weight / gravity.Length;
		var endDamping = damping * EndDampingFraction;
		var middleDamping = damping * (1 - 2 * EndDampingFraction) / Math.Max( count - 2, 1 );
		var wheelContacts = _contacts.Where( contact => !contact.IsRigid ).ToArray();
		foreach ( var contact in wheelContacts )
		{
			var force = stiffness * (contact.WheelOffset + Sag);
			// The wheel has hit its stop.
			if ( contact.WheelOffset > Jounce ) force += stiffness * 8 * (contact.WheelOffset - Jounce);
			var damper = contact.HasShockAbsorber ? endDamping : middleDamping;
			// Implicit damping: no more than what stops the wheel within the tick.
			damper /= 1 + damper * dt * solverBody.InverseEffectiveMass( contact.Point, contact.Normal );
			force -= damper * (solverBody.VelocityAt( contact.Point ) - gravityStep - contact.GroundVelocity).Dot( contact.Normal );
			contact.NormalImpulse = MathF.Max( force, 0 ) * dt;
		}
		foreach ( var contact in wheelContacts ) solverBody.ApplyImpulseAt( contact.Point, contact.Normal * contact.NormalImpulse );
	}

	/// <summary>
	/// Holds a vehicle with locked belts in place, as a first guess for <see cref="SolveImpulses"/>. The belts are so light that the solver
	/// alone doesn't converge, and the vehicle would creep downhill.
	/// </summary>
	void HoldParked( SolverBody solverBody, PhysicsBody physics, float beltMass, float dt )
	{
		if ( _parkedPosition is not { } parked || parked.Distance( physics.MassCenter ) > ParkedTolerance
			|| _contacts.Any( contact => contact.GroundVelocity.Length > 1 ) )
			_parkedPosition = parked = physics.MassCenter;
		var returnVelocity = ((parked - physics.MassCenter) * (0.2f / dt)).ClampLength( ParkedReturnSpeed );
		foreach ( var contact in _contacts )
			contact.GroundVelocity += returnVelocity - contact.Normal * returnVelocity.Dot( contact.Normal );

		var velocity = solverBody.Velocity;
		var totalLoad = _contacts.Sum( contact => contact.NormalImpulse );
		foreach ( var contact in _contacts.Where( contact => contact.NormalImpulse > 0 ) )
		{
			var stopImpulse = (contact.GroundVelocity - velocity) * (physics.Mass * contact.NormalImpulse / totalLoad);
			(contact.ForwardImpulse, contact.LateralImpulse) =
				ClampToGrip( contact, stopImpulse.Dot( contact.Forward ), stopImpulse.Dot( contact.Lateral ) );
			solverBody.ApplyImpulseAt( contact.Point, contact.Forward * contact.ForwardImpulse + contact.Lateral * contact.LateralImpulse );
			_beltSpeed[contact.Belt] -= contact.ForwardImpulse / beltMass;
		}
	}

	/// <summary>Scales the impulses along and across a belt down to its friction ellipse at a contact.</summary>
	static (float Forward, float Lateral) ClampToGrip( Contact contact, float forward, float lateral )
	{
		var maxImpulse = contact.NormalImpulse * contact.Friction;
		var total = MathF.Sqrt( forward * forward + lateral * lateral / (LateralGripFraction * LateralGripFraction) );
		return total > maxImpulse ? (forward * maxImpulse / total, lateral * maxImpulse / total) : (forward, lateral);
	}

	/// <summary>
	/// Goes over all constraints until they agree: brakes stop the belts, the steering gear ties them together, and contacts keep them out
	/// of the ground and from sliding, as far as their grip goes.
	/// </summary>
	/// <param name="beltMass">Mass that the engine feels of a belt, in kilograms.</param>
	/// <param name="maxTwist">Highest angular impulse of the belts on the body.</param>
	/// <returns>The angular impulse on the body about the vehicle's up axis.</returns>
	float SolveImpulses(
		SolverBody solverBody,
		float beltMass,
		float[] maxBrakeImpulse,
		SteeringGear steeringGear,
		float maxTwist )
	{
		foreach ( var contact in _contacts )
		{
			contact.InverseMassNormal = solverBody.InverseEffectiveMass( contact.Point, contact.Normal );
			contact.InverseMassForward = solverBody.InverseEffectiveMass( contact.Point, contact.Forward ) + 1 / beltMass;
			contact.InverseMassLateral = solverBody.InverseEffectiveMass( contact.Point, contact.Lateral );
		}

		Span<float> brakeImpulse = stackalloc float[2];
		var (gearImpulse, twistImpulse) = (0f, 0f);
		var (left, right) = (steeringGear.LeftFactor, steeringGear.RightFactor);
		var gearInverseMass = (left * left + right * right) / beltMass;
		var tread = RoadWheels[0].y * 2;
		var twistInverseInertia = solverBody.InverseInertiaAbout( WorldRotation.Up ) + 2 / (beltMass * tread * tread);
		for ( var pass = 0; pass < SolverIterations; pass++ )
		{
			SolveBrakes( maxBrakeImpulse, brakeImpulse, beltMass );
			if ( steeringGear.MaxImpulse > 0 ) SolveGears( steeringGear, gearInverseMass, beltMass, ref gearImpulse );
			if ( maxTwist > 0 ) SolveTwist( solverBody, maxTwist, twistInverseInertia, beltMass, ref twistImpulse );
			foreach ( var contact in _contacts ) SolveContact( solverBody, contact, beltMass );
		}
		return twistImpulse;
	}

	void SolveBrakes( float[] maxBrakeImpulse, Span<float> brakeImpulse, float beltMass )
	{
		for ( var belt = 0; belt < 2; belt++ )
		{
			var previous = brakeImpulse[belt];
			brakeImpulse[belt] = (previous - _beltSpeed[belt] * beltMass).Clamp( -maxBrakeImpulse[belt], maxBrakeImpulse[belt] );
			_beltSpeed[belt] += (brakeImpulse[belt] - previous) / beltMass;
		}
	}

	/// <summary>Keeps the belts at the speed difference that the driver steers for.</summary>
	/// <param name="inverseMass">Relative speed that the belts gain from a unit impulse.</param>
	void SolveGears( SteeringGear steeringGear, float inverseMass, float beltMass, ref float gearImpulse )
	{
		var (left, right, maxImpulse) = steeringGear;
		var previous = gearImpulse;
		gearImpulse = (previous - (left * _beltSpeed[0] - right * _beltSpeed[1]) / inverseMass).Clamp( -maxImpulse, maxImpulse );
		_beltSpeed[0] += left * (gearImpulse - previous) / beltMass;
		_beltSpeed[1] -= right * (gearImpulse - previous) / beltMass;
	}

	/// <summary>Makes the body turn at the rate that the difference of the belts' speeds asks for.</summary>
	/// <param name="inverseInertia">Angular speed that the body gains against the belts from a unit angular impulse.</param>
	void SolveTwist( SolverBody solverBody, float maxTwist, float inverseInertia, float beltMass, ref float twistImpulse )
	{
		var (up, tread) = (WorldRotation.Up, RoadWheels[0].y * 2);
		var previous = twistImpulse;
		twistImpulse = (previous - (solverBody.AngularSpeedAbout( up ) - (_beltSpeed[1] - _beltSpeed[0]) / tread) / inverseInertia)
			.Clamp( -maxTwist, maxTwist );
		solverBody.ApplyAngularImpulse( up * (twistImpulse - previous) );
		_beltSpeed[0] += (twistImpulse - previous) / (tread * beltMass);
		_beltSpeed[1] -= (twistImpulse - previous) / (tread * beltMass);
	}

	/// <summary>Keeps a belt out of the ground, and from sliding over it.</summary>
	void SolveContact( SolverBody solverBody, Contact contact, float beltMass )
	{
		if ( contact.IsRigid )
		{
			var previous = contact.NormalImpulse;
			var separationSpeed = (solverBody.VelocityAt( contact.Point ) - contact.GroundVelocity).Dot( contact.Normal );
			contact.NormalImpulse =
				MathF.Max( 0, previous + (contact.TargetSeparationSpeed - separationSpeed) / contact.InverseMassNormal );
			solverBody.ApplyImpulseAt( contact.Point, contact.Normal * (contact.NormalImpulse - previous) );
		}

		var slipVelocity = solverBody.VelocityAt( contact.Point ) - contact.GroundVelocity;
		var (forward, lateral) = ClampToGrip( contact,
			contact.ForwardImpulse - (slipVelocity.Dot( contact.Forward ) - _beltSpeed[contact.Belt]) / contact.InverseMassForward,
			contact.LateralImpulse - slipVelocity.Dot( contact.Lateral ) / contact.InverseMassLateral );
		solverBody.ApplyImpulseAt( contact.Point,
			contact.Forward * (forward - contact.ForwardImpulse) + contact.Lateral * (lateral - contact.LateralImpulse) );
		_beltSpeed[contact.Belt] -= (forward - contact.ForwardImpulse) / beltMass;
		(contact.ForwardImpulse, contact.LateralImpulse) = (forward, lateral);
	}
}
