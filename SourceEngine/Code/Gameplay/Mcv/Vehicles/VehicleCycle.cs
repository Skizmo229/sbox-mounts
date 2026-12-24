using System;

namespace Source1.Mcv;

/// <summary>
/// The half of a cyclo that its rider sits on. The platform ahead with its two wheels is the vehicle. This swings round behind it on the middle of their axle, as
/// far as the wheel under it steers, and the rider goes along with their hands on the platform and their feet on the pedals.
/// </summary>
[Title( "Vehicle Cycle" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleCycle : Component
{
	/// <summary>The part of the Sandbox game that drives, and the model whose bones it moves.</summary>
	[Property] public Component Vehicle { get; set; }
	[Property] public SkinnedModelRenderer Body { get; set; }
	[Property] public GameObject Frame { get; set; }
	[Property] public GameObject Wheel { get; set; }
	[Property] public GameObject Crank { get; set; }
	/// <summary>The left one first, and the feet of whoever turns them.</summary>
	[Property] public List<GameObject> Pedals { get; set; } = [];
	[Property] public List<GameObject> Feet { get; set; } = [];
	/// <summary>How many times the cranks go round for each time that the wheel does.</summary>
	[Property] public float CrankRatio { get; set; } = 1;

	float _wheel, _crank;

	protected override void OnEnabled()
	{
		foreach ( var bone in Pedals.Append( Frame ).Append( Wheel ).Append( Crank ).Where( bone => bone.IsValid() ) ) bone.Flags |= GameObjectFlags.ProceduralBone;
	}

	T Read<T>( string name ) => Vehicle.IsValid() && Game.TypeLibrary.GetPropertyValue( Vehicle, name ) is T value ? value : default;

	/// <summary>After the Sandbox game has turned its wheels.</summary>
	internal void Pose()
	{
		if ( !Frame.IsValid() || !Body.IsValid() ) return;
		if ( Body.GetBoneObject( "wheel_fl_steer" ) is { IsValid: true } steering ) Frame.LocalRotation = Rotation.FromYaw( MathX.DeltaDegrees( 0, steering.LocalRotation.Yaw() ) );
		var turned = Read<Vector4>( "WheelAngularVelocity" ).x.RadianToDegree() * Time.Delta;
		_wheel = (_wheel + turned) % 360;
		if ( Read<bool>( "ThrottleDown" ) && !Read<bool>( "Reversing" ) ) _crank = (_crank + turned * CrankRatio) % 360;
		if ( Wheel.IsValid() ) Wheel.LocalRotation = Rotation.FromPitch( _wheel );
		if ( !Crank.IsValid() ) return;
		Crank.LocalRotation = Rotation.FromPitch( _crank );
		for ( var i = 0; i < Pedals.Count; i++ )
		{
			// They stay level.
			Pedals[i].LocalRotation = Rotation.FromPitch( -_crank );
			if ( i < Feet.Count ) Feet[i].WorldPosition = Pedals[i].WorldPosition + WorldRotation.Up * 3;
		}
	}
}

/// <summary>Moves them once their wheels are where they belong.</summary>
public sealed class VehicleCycles : GameObjectSystem<VehicleCycles>
{
	public VehicleCycles( Scene scene ) : base( scene ) => Listen( Stage.UpdateBones, -900, Pose, nameof( VehicleCycles ) );

	void Pose()
	{
		foreach ( var cycle in Scene.GetAll<VehicleCycle>() ) cycle.Pose();
	}
}
