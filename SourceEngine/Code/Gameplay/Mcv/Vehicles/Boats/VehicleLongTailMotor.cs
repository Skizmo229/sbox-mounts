namespace Source1.Mcv;

/// <summary>
/// Swings a long-tail motor on its post as the driver steers, and spins its propeller, on every machine. It also moves the hull's nozzle,
/// so that the host pushes the boat where the propeller is.
/// </summary>
[Title( "Vehicle Long-Tail Motor" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleLongTailMotor : Component
{
	/// <summary>In degrees per second.</summary>
	const float SwingRate = 90;
	/// <summary>Any faster, and the propeller would only be a blur.</summary>
	const float MaxPropellerTurnsPerSecond = 9;

	/// <summary>The hull that the motor drives.</summary>
	[Property] public VehicleHull Hull { get; set; }
	/// <summary>The motor, at its pivot on the post.</summary>
	[Property] public GameObject Motor { get; set; }
	/// <summary>The propeller on the motor, which spins about its x axis.</summary>
	[Property] public GameObject Propeller { get; set; }
	/// <summary>Center of the propeller on the boat while the motor points straight back.</summary>
	[Property] public Vector3 PropellerCenter { get; set; }

	float _swing, _propellerAngle;
	Rotation _propellerRest;

	protected override void OnStart() => _propellerRest = Propeller.IsValid() ? Propeller.LocalRotation : Rotation.Identity;

	protected override void OnUpdate()
	{
		if ( !Hull.IsValid() || !Motor.IsValid() || Time.Delta <= 0 ) return;
		_swing = MoveTowards( _swing, Hull.JetAngle, SwingRate * Time.Delta );
		Motor.LocalRotation = Rotation.FromYaw( _swing );
		if ( Hull.Nozzles.Count > 0 ) Hull.Nozzles[0] = Motor.LocalTransform.PointToWorld( PropellerCenter - Motor.LocalPosition );
		if ( !Propeller.IsValid() ) return;
		var turns = Hull.RevFraction * MaxPropellerTurnsPerSecond * (Hull.IsAstern ? -1 : 1);
		_propellerAngle = (_propellerAngle + turns * 360 * Time.Delta) % 360;
		Propeller.LocalRotation = _propellerRest * Rotation.FromRoll( _propellerAngle );
	}

	static float MoveTowards( float from, float to, float maxStep ) => from + (to - from).Clamp( -maxStep, maxStep );
}
