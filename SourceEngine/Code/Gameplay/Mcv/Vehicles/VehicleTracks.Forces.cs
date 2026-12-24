using System;

namespace Source1.Mcv;

/// <summary>Works out how hard the ground pushes the belts of a tracked vehicle, and with them the body.</summary>
public sealed partial class VehicleTracks
{
	/// <summary>
	/// How much of their grip along themselves the belts have sideways. Their pads bend as they turn on the spot, or it would take the grip
	/// of both belts to do so.
	/// </summary>
	const float SideGrip = 0.7f;
	/// <summary>
	/// How much of the bouncing the shock absorbers take out, where 1 is all of it, and the share of that at each end of the vehicle. The
	/// shock absorbers are on the first and last wheels, and rubbing does the rest.
	/// </summary>
	const float Damping = 0.5f, EndShare = 0.35f;
	/// <summary>How many times <see cref="Solve"/> goes over all pushes.</summary>
	const int Iterations = 12;
	/// <summary>
	/// How far the vehicle can be from where it was parked before it counts as parked in the new place, in inches, and how fast it goes
	/// back, in inches per second.
	/// </summary>
	const float ParkedRange = 1, ParkedSpeed = 3;

	/// <summary>Where the vehicle was parked, by its center of mass.</summary>
	Vector3? _parked;

	/// <summary>How the body moves, with everything that has pushed it in this tick.</summary>
	/// <param name="body">The vehicle's body.</param>
	/// <param name="velocity">Velocity that it starts with, in inches per second.</param>
	sealed class Motion( PhysicsBody body, Vector3 velocity )
	{
		readonly Vector3 _center = body.MassCenter, _inertia = body.Inertia;
		readonly Rotation _axes = body.Rotation * body.InertiaRotation;
		readonly float _mass = body.Mass;
		Vector3 _velocity = velocity, _spin = body.AngularVelocity;

		/// <summary>How much faster the body turns from a torque.</summary>
		Vector3 Turn( Vector3 torque )
		{
			var about = _axes.Inverse * torque;
			return _axes * new Vector3( about.x / _inertia.x, about.y / _inertia.y, about.z / _inertia.z );
		}

		/// <summary>Velocity of the center of mass, in inches per second.</summary>
		public Vector3 Velocity => _velocity;

		/// <summary>Velocity of a point in the world that moves with the body, in inches per second.</summary>
		public Vector3 At( Vector3 point ) => _velocity + _spin.Cross( point - _center );

		/// <summary>How much faster a point gets in a direction from a push of one there in that direction.</summary>
		public float Give( Vector3 point, Vector3 direction )
		{
			var torque = (point - _center).Cross( direction );
			return 1 / _mass + Turn( torque ).Dot( torque );
		}

		/// <summary>Pushes the body at a point.</summary>
		public void Push( Vector3 point, Vector3 impulse )
		{
			_velocity += impulse / _mass;
			_spin += Turn( (point - _center).Cross( impulse ) );
		}

		/// <summary>How fast the body turns about an axis, in radians per second.</summary>
		public float SpinAbout( Vector3 axis ) => _spin.Dot( axis );
		/// <summary>How much faster the body turns about an axis from a twist of one about it.</summary>
		public float GiveSpin( Vector3 axis ) => Turn( axis ).Dot( axis );
		/// <summary>Twists the body.</summary>
		public void Twist( Vector3 impulse ) => _spin += Turn( impulse );
	}

	/// <summary>Has the springs and shock absorbers of the road wheels push the body up.</summary>
	/// <param name="motion">How the body moves.</param>
	/// <param name="gravity">The pull of gravity in inches per second squared.</param>
	/// <param name="weight">Weight of the vehicle.</param>
	/// <param name="dt">Length of the tick in seconds.</param>
	void Spring( Motion motion, Vector3 gravity, float weight, float dt )
	{
		var count = RoadWheels.Count;
		// The speed already has some of this tick's fall in it. That the ground takes this away again isn't a bounce.
		var falling = gravity * dt;
		var stiffness = weight / (count * 2 * Sag);
		var damping = Damping * MathF.Sqrt( gravity.Length / Sag ) * weight / gravity.Length;
		var end = damping * EndShare;
		var rest = damping * (1 - 2 * EndShare) / Math.Max( count - 2, 1 );
		var soft = _contacts.Where( contact => !contact.IsHard ).ToArray();
		foreach ( var contact in soft )
		{
			var push = stiffness * (contact.Offset + Sag);
			// The wheel meets the hull, or the end of its arm.
			if ( contact.Offset > Jounce ) push += stiffness * 8 * (contact.Offset - Jounce);
			var damper = contact.IsEnd ? end : rest;
			// A shock absorber does no more than would stop the wheel in this tick.
			damper /= 1 + damper * dt * motion.Give( contact.Point, contact.Normal );
			push -= damper * (motion.At( contact.Point ) - falling - contact.GroundSpeed).Dot( contact.Normal );
			contact.Load = MathF.Max( push, 0 ) * dt;
		}
		foreach ( var contact in soft ) motion.Push( contact.Point, contact.Normal * contact.Load );
	}

	/// <summary>
	/// Holds a vehicle with locked belts together where it was parked. <see cref="Solve"/> starts from these pushes. A belt weighs so
	/// little against the rest that going over them would never quite arrive at this, and the vehicle would creep down a hill.
	/// </summary>
	/// <param name="motion">How the body moves.</param>
	/// <param name="physics">The vehicle's body.</param>
	/// <param name="beltMass">Mass that the engine feels of a belt, in kilograms.</param>
	/// <param name="dt">Length of the tick in seconds.</param>
	void Hold( Motion motion, PhysicsBody physics, float beltMass, float dt )
	{
		if ( _parked is not { } parked || parked.Distance( physics.MassCenter ) > ParkedRange
			|| _contacts.Any( contact => contact.GroundSpeed.Length > 1 ) )
			_parked = parked = physics.MassCenter;
		var back = ((parked - physics.MassCenter) * (0.2f / dt)).ClampLength( ParkedSpeed );
		foreach ( var contact in _contacts ) contact.GroundSpeed += back - contact.Normal * back.Dot( contact.Normal );

		var velocity = motion.Velocity;
		var load = _contacts.Sum( contact => contact.Load );
		foreach ( var contact in _contacts.Where( contact => contact.Load > 0 ) )
		{
			var stop = (contact.GroundSpeed - velocity) * (physics.Mass * contact.Load / load);
			(contact.Pulled, contact.Held) = WithinGrip( contact, stop.Dot( contact.Along ), stop.Dot( contact.Across ) );
			motion.Push( contact.Point, contact.Along * contact.Pulled + contact.Across * contact.Held );
			_speed[contact.Belt] -= contact.Pulled / beltMass;
		}
	}

	/// <summary>Makes the pushes along a belt and across it as small as its grip at a place allows.</summary>
	static (float Pulled, float Held) WithinGrip( Contact contact, float pulled, float held )
	{
		var most = contact.Load * contact.Friction;
		var total = MathF.Sqrt( pulled * pulled + held * held / (SideGrip * SideGrip) );
		return total > most ? (pulled * most / total, held * most / total) : (pulled, held);
	}

	/// <summary>
	/// Finds pushes that agree with each other, by going over all of them a few times: those of brakes that hold a belt, of steering gears
	/// that tie one belt to the other, and of the ground, which a belt neither goes into nor slides over as far as its grip goes.
	/// </summary>
	/// <param name="motion">How the body moves.</param>
	/// <param name="beltMass">Mass that the engine feels of a belt, in kilograms.</param>
	/// <param name="brake">The most that the brake of each belt can push in this tick.</param>
	/// <param name="gears">
	/// What the speed of each belt is multiplied by to come out the same for both, if the belts run as the steering gears have them, and
	/// the most that these gears can push.
	/// </param>
	/// <param name="mostTwist">The most that the belts can twist the body in this tick.</param>
	/// <returns>The twist about the vehicle's upright axis that turns the body.</returns>
	float Solve( Motion motion, float beltMass, float[] brake, (float Left, float Right, float Most) gears, float mostTwist )
	{
		foreach ( var contact in _contacts )
		{
			contact.GiveOut = motion.Give( contact.Point, contact.Normal );
			contact.GiveAlong = motion.Give( contact.Point, contact.Along ) + 1 / beltMass;
			contact.GiveAcross = motion.Give( contact.Point, contact.Across );
		}

		Span<float> braked = stackalloc float[2];
		var (geared, twisted) = (0f, 0f);
		var givesGears = (gears.Left * gears.Left + gears.Right * gears.Right) / beltMass;
		var tread = RoadWheels[0].y * 2;
		var givesTwist = motion.GiveSpin( WorldRotation.Up ) + 2 / (beltMass * tread * tread);
		for ( var pass = 0; pass < Iterations; pass++ )
		{
			SolveBrakes( brake, braked, beltMass );
			if ( gears.Most > 0 ) SolveGears( gears, givesGears, beltMass, ref geared );
			if ( mostTwist > 0 ) SolveTwist( motion, mostTwist, givesTwist, beltMass, ref twisted );
			foreach ( var contact in _contacts ) SolveContact( motion, contact, beltMass );
		}
		return twisted;
	}

	/// <summary>Has the brakes stop the belts, as far as they can.</summary>
	/// <param name="brake">The most that the brake of each belt can push in this tick.</param>
	/// <param name="braked">What each brake has pushed.</param>
	/// <param name="beltMass">Mass that the engine feels of a belt, in kilograms.</param>
	void SolveBrakes( float[] brake, Span<float> braked, float beltMass )
	{
		for ( var belt = 0; belt < 2; belt++ )
		{
			var was = braked[belt];
			braked[belt] = (was - _speed[belt] * beltMass).Clamp( -brake[belt], brake[belt] );
			_speed[belt] += (braked[belt] - was) / beltMass;
		}
	}

	/// <summary>Has the steering gears make one belt as much faster than the other as the driver steers, as far as they can.</summary>
	/// <param name="gears">What the belts' speeds are multiplied by to come out the same, and the most that the gears can push.</param>
	/// <param name="gives">How much faster the belts get against each other from a push of one.</param>
	/// <param name="beltMass">Mass that the engine feels of a belt, in kilograms.</param>
	/// <param name="geared">What the gears have pushed.</param>
	void SolveGears( (float Left, float Right, float Most) gears, float gives, float beltMass, ref float geared )
	{
		var was = geared;
		geared = (was - (gears.Left * _speed[0] - gears.Right * _speed[1]) / gives).Clamp( -gears.Most, gears.Most );
		_speed[0] += gears.Left * (geared - was) / beltMass;
		_speed[1] -= gears.Right * (geared - was) / beltMass;
	}

	/// <summary>Has the body turn as fast as the belts make it, as far as their grip can do that.</summary>
	/// <param name="motion">How the body moves.</param>
	/// <param name="most">The most that the belts can twist the body in this tick.</param>
	/// <param name="gives">How much faster the body turns against the belts from a twist of one.</param>
	/// <param name="beltMass">Mass that the engine feels of a belt, in kilograms.</param>
	/// <param name="twisted">What the body has been twisted by.</param>
	void SolveTwist( Motion motion, float most, float gives, float beltMass, ref float twisted )
	{
		var (up, tread) = (WorldRotation.Up, RoadWheels[0].y * 2);
		var was = twisted;
		twisted = (was - (motion.SpinAbout( up ) - (_speed[1] - _speed[0]) / tread) / gives).Clamp( -most, most );
		motion.Twist( up * (twisted - was) );
		_speed[0] += (twisted - was) / (tread * beltMass);
		_speed[1] -= (twisted - was) / (tread * beltMass);
	}

	/// <summary>Has the ground keep a belt from going into it, and from sliding over it as far as the belt's grip goes.</summary>
	void SolveContact( Motion motion, Contact contact, float beltMass )
	{
		if ( contact.IsHard )
		{
			var was = contact.Load;
			var parting = (motion.At( contact.Point ) - contact.GroundSpeed).Dot( contact.Normal );
			contact.Load = MathF.Max( 0, was + (contact.Parting - parting) / contact.GiveOut );
			motion.Push( contact.Point, contact.Normal * (contact.Load - was) );
		}

		var slide = motion.At( contact.Point ) - contact.GroundSpeed;
		var (pulled, held) = WithinGrip( contact,
			contact.Pulled - (slide.Dot( contact.Along ) - _speed[contact.Belt]) / contact.GiveAlong,
			contact.Held - slide.Dot( contact.Across ) / contact.GiveAcross );
		motion.Push( contact.Point, contact.Along * (pulled - contact.Pulled) + contact.Across * (held - contact.Held) );
		_speed[contact.Belt] -= (pulled - contact.Pulled) / beltMass;
		(contact.Pulled, contact.Held) = (pulled, held);
	}
}
