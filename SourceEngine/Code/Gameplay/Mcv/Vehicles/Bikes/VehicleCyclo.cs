namespace Source1.Mcv;

/// <summary>
/// Poses the rider's half of a cyclo, on every machine. It swings behind the platform, which is the vehicle, as far as its wheel steers.
/// The host keeps the rider from turning so sharply that the cyclo tips over.
/// </summary>
[Title( "Vehicle Cyclo" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleCyclo : Component
{
	/// <summary>The Sandbox game's component that drives the cyclo.</summary>
	[Property] public Component Vehicle { get; set; }
	/// <summary>Draws the platform.</summary>
	[Property] public SkinnedModelRenderer Renderer { get; set; }
	/// <summary>Bone of the frame that swings.</summary>
	[Property] public GameObject Frame { get; set; }
	/// <summary>Bone of the rear wheel.</summary>
	[Property] public GameObject Wheel { get; set; }
	/// <summary>Bone of the cranks.</summary>
	[Property] public GameObject Crank { get; set; }
	/// <summary>Bones of the pedals, the left one first.</summary>
	[Property] public List<GameObject> Pedals { get; set; } = [];
	/// <summary>Where the rider's ankles are, the left one first.</summary>
	[Property] public List<GameObject> Feet { get; set; } = [];
	/// <summary>Turns of the cranks for each turn of the wheel.</summary>
	[Property] public float CrankRatio { get; set; } = 1;
	/// <summary>Distance between the axles, in inches.</summary>
	[Property] public float Wheelbase { get; set; }
	/// <summary>Highest lateral acceleration that the rider turns with, in g. On its three wheels, the cyclo tips over at about 0.4.</summary>
	[Property] public float MaxCorneringG { get; set; } = 0.25f;

	readonly CorneringLimit _corneringLimit = new();
	float _wheelAngle, _crankAngle;

	protected override void OnEnabled() =>
		VehiclePoseSystem.TakeOverBones( Pedals.Append( Frame ).Append( Wheel ).Append( Crank ) );

	protected override void OnFixedUpdate()
	{
		if ( Networking.IsHost && GetComponent<Rigidbody>() is { } body )
			_corneringLimit.Apply( Vehicle, body, Wheelbase, MaxCorneringG );
	}

	internal void Pose()
	{
		if ( !Frame.IsValid() || !Renderer.IsValid() ) return;
		if ( Renderer.GetBoneObject( "wheel_fl_steer" ) is { IsValid: true } steering )
			Frame.LocalRotation = Rotation.FromYaw( MathX.DeltaDegrees( 0, steering.LocalRotation.Yaw() ) );
		var turned = Vehicle.Read<Vector4>( "WheelAngularVelocity" ).x.RadianToDegree() * Time.Delta;
		_wheelAngle = (_wheelAngle + turned) % 360;
		// The rear hub has a freewheel.
		if ( Vehicle.IsDrivingAhead() ) _crankAngle = (_crankAngle + turned * CrankRatio) % 360;
		if ( Wheel.IsValid() ) Wheel.LocalRotation = Rotation.FromPitch( _wheelAngle );
		if ( !Crank.IsValid() ) return;
		Crank.LocalRotation = Rotation.FromPitch( _crankAngle );
		for ( var i = 0; i < Pedals.Count; i++ )
		{
			// The pedals stay level.
			Pedals[i].LocalRotation = Rotation.FromPitch( -_crankAngle );
			if ( i < Feet.Count ) Feet[i].WorldPosition = Pedals[i].WorldPosition + WorldRotation.Up * 3;
		}
	}
}
