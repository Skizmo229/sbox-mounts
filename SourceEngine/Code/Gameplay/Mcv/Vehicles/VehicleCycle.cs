namespace Source1.Mcv;

/// <summary>
/// The half of a cyclo that its rider sits on. The platform ahead with its two wheels is the vehicle. This half swings around behind it on
/// the middle of the platform's axle, as far as the wheel under it steers. The rider goes along with their hands on the platform and their
/// feet on the pedals.
/// </summary>
[Title( "Vehicle Cycle" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleCycle : Component
{
	/// <summary>The component of the Sandbox game that drives the cyclo.</summary>
	[Property] public Component Vehicle { get; set; }
	/// <summary>The model of the platform.</summary>
	[Property] public SkinnedModelRenderer Body { get; set; }
	/// <summary>The bone of the frame that swings around.</summary>
	[Property] public GameObject Frame { get; set; }
	/// <summary>The bone of the rear wheel.</summary>
	[Property] public GameObject Wheel { get; set; }
	/// <summary>The bone of the pedal cranks.</summary>
	[Property] public GameObject Crank { get; set; }
	/// <summary>The bones of the pedals, the left one first.</summary>
	[Property] public List<GameObject> Pedals { get; set; } = [];
	/// <summary>Where the rider's ankles are, the left one first.</summary>
	[Property] public List<GameObject> Feet { get; set; } = [];
	/// <summary>How many times the cranks go around for each turn of the wheel.</summary>
	[Property] public float CrankRatio { get; set; } = 1;

	/// <summary>How far the wheel and the cranks have turned, in degrees.</summary>
	float _wheel, _crank;

	protected override void OnEnabled()
	{
		foreach ( var bone in Pedals.Append( Frame ).Append( Wheel ).Append( Crank ).Where( bone => bone.IsValid() ) )
			bone.Flags |= GameObjectFlags.ProceduralBone;
	}

	/// <summary>Moves the bones, after the Sandbox game has turned its wheels.</summary>
	internal void Pose()
	{
		if ( !Frame.IsValid() || !Body.IsValid() ) return;
		if ( Body.GetBoneObject( "wheel_fl_steer" ) is { IsValid: true } steering )
			Frame.LocalRotation = Rotation.FromYaw( MathX.DeltaDegrees( 0, steering.LocalRotation.Yaw() ) );
		var turned = Vehicle.Read<Vector4>( "WheelAngularVelocity" ).x.RadianToDegree() * Time.Delta;
		_wheel = (_wheel + turned) % 360;
		// The cranks stand still while the rider doesn't pedal, or goes backward.
		if ( Vehicle.Read<bool>( "ThrottleDown" ) && !Vehicle.Read<bool>( "Reversing" ) ) _crank = (_crank + turned * CrankRatio) % 360;
		if ( Wheel.IsValid() ) Wheel.LocalRotation = Rotation.FromPitch( _wheel );
		if ( !Crank.IsValid() ) return;
		Crank.LocalRotation = Rotation.FromPitch( _crank );
		for ( var i = 0; i < Pedals.Count; i++ )
		{
			// The pedals stay level.
			Pedals[i].LocalRotation = Rotation.FromPitch( -_crank );
			if ( i < Feet.Count ) Feet[i].WorldPosition = Pedals[i].WorldPosition + WorldRotation.Up * 3;
		}
	}
}

/// <summary>Moves the riders' halves of cyclos once their wheels are where they belong.</summary>
public sealed class VehicleCycles : GameObjectSystem<VehicleCycles>
{
	public VehicleCycles( Scene scene ) : base( scene ) => Listen( Stage.UpdateBones, -900, Pose, nameof( VehicleCycles ) );

	void Pose()
	{
		foreach ( var cycle in Scene.GetAll<VehicleCycle>() ) cycle.Pose();
	}
}
