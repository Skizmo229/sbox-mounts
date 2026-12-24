using System;

namespace Source1.Mcv;

/// <summary>
/// Swings the long-tail of a boat round on its post as its driver steers, and spins its propeller. Everybody's own machine does it, from what the host
/// says that the hull does. The hull pushes where the propeller is then.
/// </summary>
[Title( "Vehicle Motor" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleMotor : Component
{
	[Property] public VehicleHull Hull { get; set; }
	/// <summary>What swings round, where it turns, and the propeller on it, which spins along its x.</summary>
	[Property] public GameObject Motor { get; set; }
	[Property] public GameObject Propeller { get; set; }
	/// <summary>Where the middle of the propeller is on the boat when the motor points straight back.</summary>
	[Property] public Vector3 Hub { get; set; }

	/// <summary>How quickly it swings round, in degrees a second, as a tiller is pushed.</summary>
	const float Swinging = 90;
	/// <summary>In turns a second, at full power. Faster than this, a propeller only blurs.</summary>
	const float Blur = 9;

	float _swing, _spin;
	Rotation _shaft;

	protected override void OnStart() => _shaft = Propeller.IsValid() ? Propeller.LocalRotation : Rotation.Identity;

	protected override void OnUpdate()
	{
		if ( !Hull.IsValid() || !Motor.IsValid() || Time.Delta <= 0 ) return;
		_swing = MoveTowards( _swing, Hull.Swing, Swinging * Time.Delta );
		Motor.LocalRotation = Rotation.FromYaw( _swing );
		if ( Hull.Nozzles.Count > 0 ) Hull.Nozzles[0] = Motor.LocalTransform.PointToWorld( Hub - Motor.LocalPosition );
		if ( !Propeller.IsValid() ) return;
		var turns = Hull.Revving * Blur * (Hull.IsAstern ? -1 : 1);
		_spin = (_spin + turns * 360 * Time.Delta) % 360;
		Propeller.LocalRotation = _shaft * Rotation.FromRoll( _spin );
	}

	static float MoveTowards( float from, float to, float most ) => from + (to - from).Clamp( -most, most );
}
