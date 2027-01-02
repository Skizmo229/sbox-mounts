using System;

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
	/// <summary>Who sits where.</summary>
	[Property] public VehicleCrew Crew { get; set; }
	/// <summary>Turns of the cranks for each turn of the wheel.</summary>
	[Property] public float CrankRatio { get; set; } = 1;
	/// <summary>Distance between the axles, in inches.</summary>
	[Property] public float Wheelbase { get; set; }
	/// <summary>Highest lateral acceleration that the rider turns with, in g. On its three wheels, the cyclo tips over at about 0.4.</summary>
	[Property] public float MaxCorneringG { get; set; } = 0.25f;

	/// <summary>How far the rider leans forward at least, in degrees.</summary>
	const float RiderTilt = 10;
	/// <summary>Distance of each hand from the middle between them along the bar, in inches.</summary>
	const float HalfGrip = 6.5f;
	/// <summary>How far from its middle the bar can be held, in inches.</summary>
	const float HalfBar = 11.5f;
	/// <summary>Height of the top of a pedal above its middle, in inches.</summary>
	const float PedalHalfHeight = 0.9f;

	readonly BikeRider _rider = new();
	/// <summary>Where the left wrist is while the cyclo goes straight.</summary>
	Vector3? _leftGrip;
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
			if ( i >= Feet.Count ) continue;
			var ankle = VehicleBike.AnkleFromSole + Vector3.Up * PedalHalfHeight;
			Feet[i].WorldPosition = Pedals[i].WorldPosition + Frame.WorldRotation * ankle;
		}
	}

	/// <summary>
	/// Fits the rider to the cyclo. They swing behind the platform, whose bar doesn't turn, so their hands slide along it to their side.
	/// </summary>
	internal void PoseRider()
	{
		if ( Application.IsDedicatedServer || !Frame.IsValid() || Pedals.Count < 2 ) return;
		if ( Crew?.Driver is not { } seat || seat.GetOccupant() is not { } rider || Vehicle.Read<GameObject>( "LeftHand" ) is not { } leftHand
			|| Vehicle.Read<GameObject>( "RightHand" ) is not { } rightHand )
		{
			_rider.Reset();
			return;
		}
		_leftGrip ??= leftHand.LocalPosition;
		var aside = WorldTransform.PointToLocal( seat.WorldTransform.PointToWorld( seat.Hips ) ).y * 0.8f;
		leftHand.LocalPosition = _leftGrip.Value.WithY( MathF.Min( aside + HalfGrip, HalfBar ).Clamp( HalfGrip * 2 - HalfBar, HalfBar ) );
		rightHand.LocalPosition = _leftGrip.Value.WithY( MathF.Max( aside - HalfGrip, -HalfBar ).Clamp( -HalfBar, HalfBar - HalfGrip * 2 ) );
		_rider.Pose( Vehicle, rider, RiderTilt, Frame.WorldRotation, [leftHand.WorldTransform, rightHand.WorldTransform],
			[SoleOn( Pedals[0] ), SoleOn( Pedals[1] )] );

		Vector3 SoleOn( GameObject pedal ) => pedal.WorldPosition + Vector3.Up * PedalHalfHeight;
	}
}
