using System;

namespace Source1.Mcv;

/// <summary>Works out the forces on a trailer: of its wheels, of a gun's spread legs, and of a drawbar that swings.</summary>
public sealed partial class VehicleTrailer
{
	/// <summary>Compression of the springs under the trailer's own weight, in inches.</summary>
	const float Sag = 2;
	/// <summary>Travel of a wheel above that, in inches.</summary>
	const float Jounce = 5;
	/// <summary>Friction coefficient of the wheels.</summary>
	const float Grip = 0.8f;
	/// <summary>As a fraction of the load on a wheel.</summary>
	const float RollingResistance = 0.015f;
	/// <summary>How far a drawbar that swings steers the front wheels, in degrees. Those of other trailers turn half as far.</summary>
	const float MaxSteeringAngle = 65;

	/// <summary>Pushes the trailer up with the spring of a wheel, and keeps the wheel from sliding.</summary>
	/// <param name="carriedMass">Mass that the wheel carries, in kilograms.</param>
	/// <param name="isTowed">Whether the wheel rolls freely. The wheels of a parked trailer are braked.</param>
	void ApplyWheelForces( PhysicsBody body, int wheel, float carriedMass, bool isTowed, float dt )
	{
		// However hard the trailer lands, its wheels throw it up no faster than this, in inches per second.
		const float MaxLiftSpeed = 60;
		if ( FindGround( wheel ) is not { } ground ) return;
		var stiffness = carriedMass * Units.Gravity / Sag;
		var damping = 2 * 0.35f * MathF.Sqrt( stiffness * carriedMass );
		var offset = _wheelOffsets[wheel];
		var point = ToWorld( WheelCenter( wheel ) ) + WorldRotation.Up * (offset - WheelRadius);
		var speed = body.GetVelocityAtPoint( point )
			- (ground.Body.IsValid() ? ground.Body.GetVelocityAtPoint( point ) : Vector3.Zero);
		var inverseMass = InverseEffectiveMass( body, point, ground.Normal );
		// The spring is much harder past the end of the wheel's travel.
		var force = stiffness * (offset + Sag) + (offset > Jounce ? stiffness * 8 * (offset - Jounce) : 0)
			- damping / (1 + damping * dt * inverseMass) * speed.Dot( ground.Normal );
		var maxImpulse = MathF.Max( MaxLiftSpeed - speed.Dot( ground.Normal ), 0 ) / (inverseMass * Axles.Count);
		var normalImpulse = MathF.Min( MathF.Max( force, 0 ) * dt, maxImpulse );
		body.ApplyImpulseAt( point, ground.Normal * normalImpulse );

		var forward = WorldRotation * Rotation.FromYaw( wheel < 2 && Axles.Count > 1 ? SteeringAngle : 0 ).Forward;
		forward = (forward - ground.Normal * forward.Dot( ground.Normal )).Normal;
		var lateral = ground.Normal.Cross( forward );
		// All wheels work on the same slide, so each only stops its share of it.
		var lateralImpulse = -speed.Dot( lateral ) * 0.7f / (InverseEffectiveMass( body, point, lateral ) * WheelCount);
		var forwardImpulse = -speed.Dot( forward ) * 0.7f / (InverseEffectiveMass( body, point, forward ) * WheelCount);
		if ( isTowed ) forwardImpulse = forwardImpulse.Clamp( -normalImpulse * RollingResistance, normalImpulse * RollingResistance );
		var impulse = lateral * lateralImpulse + forward * forwardImpulse;
		body.ApplyImpulseAt( point, impulse.ClampLength( normalImpulse * Grip ) );
	}

	/// <summary>Finds the ground under a wheel and sets the wheel's offset.</summary>
	/// <returns>The ground, or null for a wheel in the air.</returns>
	SceneTraceResult? FindGround( int wheel )
	{
		var up = WorldRotation.Up;
		var hub = ToWorld( WheelCenter( wheel ) );
		_wheelOffsets[wheel] = -Sag;
		SceneTraceResult From( float above ) => Scene.Trace.Cylinder( WheelWidth, WheelRadius, hub + up * above, hub - up * Sag )
			.Rotated( Rotation.LookAt( WorldRotation.Forward, WorldRotation.Left ) )
			.IgnoreGameObjectHierarchy( GameObject ).WithoutTags( TraceTags.NonGround ).Run();
		var from = Jounce + 4;
		var hit = From( from );
		// After a hard landing, the wheel can be in the ground. The sweep then starts from higher up.
		if ( hit.StartedSolid ) hit = From( from = WheelRadius + Jounce );
		if ( !hit.Hit || hit.StartedSolid || hit.Normal.Dot( up ) < 0.4f ) return null;
		_wheelOffsets[wheel] = MathF.Min( from - hit.Distance, Jounce + 4 );
		return hit;
	}

	/// <summary>Stands a leg of a gun on the ground. It is dug in, so it neither springs nor slides.</summary>
	/// <param name="carriedMass">Mass that the leg carries, in kilograms.</param>
	void ApplyLegForces( PhysicsBody body, int leg, float carriedMass, float dt )
	{
		// Where the ground is looked for around the foot, in inches.
		const float SearchAbove = 12;
		const float SearchBelow = 0.5f;
		// Speed at which a leg comes out of the ground, in inches per second. Any faster, and it would throw the gun.
		const float MaxClimbSpeed = 20;
		var up = WorldRotation.Up;
		var foot = ToWorld( LegFeet[leg] );
		var hit = Scene.Trace.Ray( foot + up * SearchAbove, foot - up * SearchBelow )
			.IgnoreGameObjectHierarchy( GameObject ).WithoutTags( TraceTags.NonGround ).Run();
		if ( !hit.Hit || hit.StartedSolid ) return;
		var speed = body.GetVelocityAtPoint( hit.HitPosition );
		var targetSpeed = MathF.Min( (SearchAbove - hit.Distance) * 0.15f / dt, MaxClimbSpeed );
		// A foot above the ground may close the gap within one tick.
		if ( hit.Distance > SearchAbove ) targetSpeed = (SearchAbove - hit.Distance) / dt;
		var impulse = (targetSpeed - speed.Dot( hit.Normal )) / (InverseEffectiveMass( body, hit.HitPosition, hit.Normal ) * LegFeet.Count);
		body.ApplyImpulseAt( hit.HitPosition, hit.Normal * MathF.Max( impulse, 0 ) );

		speed = body.GetVelocityAtPoint( hit.HitPosition );
		var slide = speed - hit.Normal * speed.Dot( hit.Normal );
		if ( slide.Length <= 0.01f ) return;
		var holdImpulse = -slide * 0.7f / (InverseEffectiveMass( body, hit.HitPosition, slide.Normal ) * (WheelCount + LegFeet.Count));
		body.ApplyImpulseAt( hit.HitPosition, holdImpulse.ClampLength( carriedMass * Units.Gravity * dt * 3 ) );
	}

	/// <summary>Holds the trailer and its tow vehicle at the length of a drawbar that swings, by pushing both along it.</summary>
	void ApplyDrawbarForces( PhysicsBody body, VehicleCrew crew )
	{
		if ( TowVehicle.GetComponent<Rigidbody>() is not { PhysicsBody: { } other } ) return;
		var (from, to) = (ToWorld( Drawbar.LocalPosition ), FindHitchPoint( crew, this ));
		var along = (to - from).Normal;
		var stretch = from.Distance( to ) - (TowEye - Drawbar.LocalPosition).Length;
		var separationSpeed = (other.GetVelocityAtPoint( to ) - body.GetVelocityAtPoint( from )).Dot( along );
		var inverseMass = InverseEffectiveMass( body, from, along ) + InverseEffectiveMass( other, to, along );
		var impulse = along * ((separationSpeed + (stretch * 0.2f / Time.Delta).Clamp( -120, 120 )) / inverseMass);
		body.ApplyImpulseAt( from, impulse );
		other.ApplyImpulseAt( to, -impulse );
	}

	/// <summary>Speed that a point of a body gains in a direction from a unit impulse there.</summary>
	static float InverseEffectiveMass( PhysicsBody body, Vector3 point, Vector3 direction )
	{
		var axes = body.Rotation * body.InertiaRotation;
		var torque = axes.Inverse * (point - body.MassCenter).Cross( direction );
		var inertia = body.Inertia;
		return 1 / body.Mass + torque.x * torque.x / inertia.x + torque.y * torque.y / inertia.y + torque.z * torque.z / inertia.z;
	}

	/// <summary>Yaw of the front wheels in degrees. Without a swinging drawbar, they turn with the tow vehicle, but less.</summary>
	float SteeringAngle
	{
		get
		{
			if ( !TowVehicle.IsValid() || TowVehicle.GetComponent<VehicleCrew>() is not { } crew ) return 0;
			if ( Drawbar.IsValid() ) return DrawbarRotation( crew ).Yaw().Clamp( -MaxSteeringAngle, MaxSteeringAngle );
			if ( Axles.Count < 2 ) return 0;
			var turned = MathX.DeltaDegrees( WorldRotation.Yaw(), crew.WorldRotation.Yaw() );
			return (turned * (Axles[0].x - Axles[^1].x) / (TowEye.x - Axles[^1].x)).Clamp( -MaxSteeringAngle / 2, MaxSteeringAngle / 2 );
		}
	}

	/// <summary>Rotation from a swinging drawbar's hinge to the tow vehicle's hitch, in the trailer's space.</summary>
	Rotation DrawbarRotation( VehicleCrew crew ) =>
		Rotation.LookAt( WorldRotation.Inverse * (FindHitchPoint( crew, this ) - ToWorld( Drawbar.LocalPosition )) );

	Vector3 WheelCenter( int wheel ) => Axles[wheel / 2].WithY( Axles[wheel / 2].y * SideSign( wheel ) );

	/// <summary>1 for a wheel on the left, and -1 for one on the right.</summary>
	float SideSign( int wheel ) => wheel % 2 == 0 ? 1 : -1;
}
