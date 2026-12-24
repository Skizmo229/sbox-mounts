namespace Source1.Mcv;

/// <summary>
/// Swings the motor of a long-tail boat around on its post as its driver steers, and spins its propeller. Every player's machine does it,
/// from what the host says that the hull does. The hull pushes where the propeller is then.
/// </summary>
[Title( "Vehicle Motor" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleMotor : Component
{
	/// <summary>What drives the boat.</summary>
	[Property] public VehicleHull Hull { get; set; }
	/// <summary>The motor, which swings around where this object is.</summary>
	[Property] public GameObject Motor { get; set; }
	/// <summary>The propeller on the motor, which spins along its x.</summary>
	[Property] public GameObject Propeller { get; set; }
	/// <summary>Center of the propeller on the boat while the motor points straight back.</summary>
	[Property] public Vector3 Hub { get; set; }

	/// <summary>How fast the motor swings around, in degrees per second, as a tiller is pushed.</summary>
	const float Swinging = 90;
	/// <summary>How fast the propeller spins at full power, in turns per second. Any faster, it would only blur.</summary>
	const float Blur = 9;

	/// <summary>How far the motor has swung and how far the propeller has spun, in degrees.</summary>
	float _swing, _spin;
	/// <summary>Rotation of the propeller on the motor before it spins.</summary>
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

	/// <summary>A number moved toward another one, by no more than the given most.</summary>
	static float MoveTowards( float from, float to, float most ) => from + (to - from).Clamp( -most, most );
}
