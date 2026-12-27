using System;

namespace Source1.Mcv;

/// <summary>Floats a boat or an amphibious vehicle and drives it with water jets, a propeller or oars.</summary>
/// <remarks>
/// The Sandbox game's own vehicle stays on the object for the driver's keys, the lights and the sounds, but its wheels hang in the air
/// inside the hull. The bottom of the hull is cut into panels, each of which is lifted by the water that it displaces and pushed by the
/// flow that meets it. That alone makes a fast hull rise onto the plane, and slam when it falls back. Only the host simulates, in meters,
/// kilograms, seconds and newtons. Points on the boat are in inches.
/// </remarks>
[Title( "Vehicle Hull" )]
[Category( "Military Conflict: Vietnam" )]
public sealed partial class VehicleHull : Component
{
	/// <summary>
	/// The Sandbox game's collision rules let this tag hit everything solid, but no water and no triggers. It keeps the engine's water from
	/// floating the boat by its collision and slowing it down like a crate. Nothing else there uses the tag.
	/// </summary>
	internal const string NoWaterTag = "bullet";
	/// <summary>A boat that is placed at least this much deeper than it floats is lifted to the surface, in inches.</summary>
	const float MinRefloatRise = 12;

	/// <summary>The Sandbox game's component that reads the driver's keys.</summary>
	[Property] public Component Vehicle { get; set; }
	/// <summary>
	/// Cross sections of the hull from stern to bow, in inches: x is the section's distance ahead, y the height of the keel line, z the
	/// half width at the chine, where the bottom meets the side, and w the height of the chine.
	/// </summary>
	[Property] public List<Vector4> Sections { get; set; } = [];
	/// <summary>Points where the jets or the propeller push.</summary>
	[Property] public List<Vector3> Nozzles { get; set; } = [];
	/// <summary>Point where the jets take in water.</summary>
	[Property] public Vector3 Intake { get; set; }

	/// <summary>Power of all engines together, in horsepower.</summary>
	[Property] public float Horsepower { get; set; }
	/// <summary>Engine speed at full power, in rpm.</summary>
	[Property] public float MaxRpm { get; set; } = 2800;
	/// <summary>Water that all jets move together at full power, in cubic meters per second.</summary>
	[Property] public float PumpFlow { get; set; }
	/// <summary>Fraction of the engines' power that ends up in that water.</summary>
	[Property] public float PumpEfficiency { get; set; } = 0.8f;
	/// <summary>Degrees that the jets turn to steer.</summary>
	[Property] public float MaxDeflection { get; set; } = 30;
	/// <summary>Fraction of a jet's thrust that is left when it is turned around to go astern.</summary>
	[Property] public float AsternThrustFraction { get; set; } = 0.45f;
	/// <summary>Whether steering alone turns the boat on the spot. A propeller that swings does little without the throttle.</summary>
	[Property] public bool CanTurnInPlace { get; set; } = true;
	/// <summary>Drag coefficient in air times frontal area, in square meters.</summary>
	[Property] public float DragArea { get; set; }
	/// <summary>
	/// Whether the hull planes. It then has to climb its own bow wave first. A displacement hull hardly makes one below its hull speed, and
	/// bobs less.
	/// </summary>
	[Property] public bool IsPlaningHull { get; set; } = true;
	/// <summary>Resistance to sideslip compared to a deep V hull. A flat bottom slides around.</summary>
	[Property] public float LateralDragScale { get; set; } = 1;
	/// <summary>For a displacement hull: scales the pressure of the flow and the bow wave. A ship's bow parts most of the water.</summary>
	[Property] public float FormDragScale { get; set; } = 1;
	/// <summary>Whether a full-length keel resists sideslip at the stern too, as a ship's does.</summary>
	[Property] public bool HasKeel { get; set; }
	/// <summary>Whether the vehicle also runs on land, on its tracks. The hull does nothing there.</summary>
	[Property] public bool IsAmphibious { get; set; }
	/// <summary>Top speed in the water of an amphibious vehicle, in miles per hour.</summary>
	[Property] public float WaterSpeedMph { get; set; }
	/// <summary>Size of the model compared to the real vehicle. The model's draft is as much bigger as the model is.</summary>
	[Property] public float ModelScale { get; set; } = 1;

	/// <summary>Power that the rower can keep up, in watts. 0 for a boat with engines.</summary>
	[Property] public float RowingPower { get; set; }
	/// <summary>Strokes per minute at that power.</summary>
	[Property] public float StrokeRate { get; set; } = 30;
	/// <summary>Center of each blade in the middle of a stroke, the left one first.</summary>
	[Property] public List<Vector3> Blades { get; set; } = [];

	/// <summary>Speed of the engines in rpm, or of the rower in strokes per minute.</summary>
	[Sync( SyncFlags.FromHost )] public float Rpm { get; private set; }
	/// <summary>Thrust of the jets, from 0 to 1.</summary>
	[Sync( SyncFlags.FromHost )] public float Thrust { get; private set; }
	/// <summary>Whether the boat is pushed astern.</summary>
	[Sync( SyncFlags.FromHost )] public bool IsAstern { get; private set; }
	/// <summary>Degrees that the jets are turned to steer, as the yaw of a motor that swings with them.</summary>
	[Sync( SyncFlags.FromHost )] public float JetAngle { get; private set; }
	/// <summary>How far the rower is through a stroke, from 0 to 1.</summary>
	[Sync( SyncFlags.FromHost )] public float StrokePhase { get; private set; }
	/// <summary>How hard each oar is rowed, from -1 (backwards) to 1. x is the left oar.</summary>
	[Sync( SyncFlags.FromHost )] public Vector2 OarEffort { get; private set; }
	/// <summary>How firmly each blade is held still in the water, from 0 to 1. x is the left oar. A held oar brakes its side.</summary>
	[Sync( SyncFlags.FromHost )] public Vector2 OarHold { get; private set; }

	HullPanel[] _panels = [];
	/// <summary>Throttle that the engines have spooled up to, from 0 to 1.</summary>
	float _spool;
	/// <summary>Sum of the forces in this tick, in newtons.</summary>
	Vector3 _force;
	/// <summary>Sum of the torques about the center of mass in this tick, in newton meters.</summary>
	Vector3 _torque;

	/// <summary>Height of the water around the boat, or null without any. Works on every machine.</summary>
	internal float? WaterLevel => FindSurface()?.Level;

	protected override void OnEnabled() => _panels = HullPanel.Cut( Sections ).ToArray();

	/// <summary>Lifts a boat that was placed on a riverbed to the surface.</summary>
	protected override void OnStart()
	{
		if ( !Networking.IsHost || GetComponent<Rigidbody>() is not { } body || FindSurface() is not { } surface ) return;
		var rise = surface.Level - ComputeDraft( body.MassOverride ) - WorldPosition.z;
		if ( rise < MinRefloatRise ) return;
		WorldPosition += Vector3.Up * rise;
		Transform.ClearInterpolation();
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost || GetComponent<Rigidbody>() is not { PhysicsBody: { } physics } body ) return;
		var controls = DriverControls.Read( Vehicle );
		// Any impulse would wake the body up again.
		if ( physics.Sleeping && !controls.IsEngineOn )
		{
			Rpm = Thrust = _spool = 0;
			return;
		}
		Simulate( physics, controls, (Scene.PhysicsWorld.Gravity * body.GravityScale).Length / Units.InchesPerMeter, Time.Delta );
	}

	/// <summary>Moves the boat by one tick.</summary>
	/// <param name="gravity">In meters per second squared.</param>
	void Simulate( PhysicsBody physics, DriverControls controls, float gravity, float dt )
	{
		_force = _torque = Vector3.Zero;
		var (mass, massCenter) = (physics.Mass, physics.MassCenter);
		var motion = new HullMotion(
			WorldRotation,
			Origin: (WorldPosition - massCenter) / Units.InchesPerMeter,
			Velocity: physics.Velocity / Units.InchesPerMeter,
			physics.AngularVelocity );
		var (velocity, angularVelocity, rotation) = (motion.Velocity, motion.AngularVelocity, motion.Rotation);

		var surface = FindSurface();
		var displacedVolume = 0f;
		if ( surface is { } water )
		{
			var waterHeight = (water.Level - massCenter.z) / Units.InchesPerMeter;
			// The slope of the map's own waves, and of the bow wave that the boat climbs.
			var slope = water.Slope + rotation.Forward.WithZ( 0 ).Normal * ComputeBowWaveSlope( motion.ForwardSpeed, gravity );
			displacedVolume = ApplyWaterForces( motion, waterHeight, slope, gravity );
			if ( rotation.Up.z < 0.7f && displacedVolume > 0.3f )
			{
				// Rights a capsized boat. A real one is mostly empty of water and heavy at the bottom.
				var rightingAxis = rotation.Up.Cross( Vector3.Up );
				_torque += (rightingAxis.Length > 0.2f ? rightingAxis.Normal : rotation.Forward) * (mass * gravity * 1.5f)
					- angularVelocity * (mass * 2);
			}
			if ( !controls.IsEngineOn )
			{
				// Without a driver, the boat drops anchor once it has run out of speed.
				_force -= velocity.WithZ( 0 ).ClampLength( 1 ) * (mass * 0.6f);
				_torque -= Vector3.Up * (angularVelocity.z * mass * 4);
			}
		}
		if ( IsAmphibious && displacedVolume <= 0 )
		{
			// On land, the tracks drive the vehicle.
			Rpm = Thrust = _spool = 0;
			return;
		}
		if ( RowingPower > 0 ) ApplyRowing( motion, controls, dt );
		else
		{
			var intakeDepth = surface is { } around ? around.Level - WorldTransform.PointToWorld( Intake ).z : 0;
			ApplyJetThrust( motion, controls, intakeDepth, dt );
		}
		// VehicleTracks applies the air drag of an amphibious vehicle.
		if ( !IsAmphibious ) _force -= velocity * (0.5f * Units.AirDensity * DragArea * velocity.Length);

		physics.ApplyImpulse( _force * (dt * Units.InchesPerMeter) );
		physics.ApplyAngularImpulse( _torque * (dt * Units.InchesPerMeter * Units.InchesPerMeter) );
	}

	WaterSurface? FindSurface() => WaterSurface.Find( Scene, WorldTransform, Sections );

	/// <param name="arm">From the center of mass to the point where the force acts, in meters.</param>
	/// <param name="force">In newtons.</param>
	void AddForce( Vector3 arm, Vector3 force )
	{
		_force += force;
		_torque += arm.Cross( force );
	}
}
