using System;

namespace Source1.Mcv;

/// <summary>Poses what is drawn of a bike, on every machine: its lean, its wheels, its cranks and the rider's feet.</summary>
public sealed partial class VehicleBike
{
	/// <summary>Rate at which the drawn lean follows the one that the turn asks for, per second.</summary>
	const float LeanRate = 6;
	/// <summary>In degrees per second.</summary>
	const float MaxLeanSpeed = 80;
	/// <summary>How far the rider moves forward, left and up from the saddle while they have a foot on the ground, in inches.</summary>
	[Property] public Vector3 StandingShift { get; set; }
	/// <summary>Below this speed, the rider has a foot on the ground.</summary>
	const float FootDownSpeedMph = 2;

	/// <summary>Everything that leans with the bike, and its place while the bike is upright.</summary>
	List<(GameObject Child, Vector3 Position, Rotation Rotation)> _leaningObjects;
	Rotation _lastRotation;
	Vector3 _lastPosition;
	bool _hasLastPose;
	/// <summary>Rotation of the front and the rear wheel, in degrees.</summary>
	readonly float[] _wheelAngles = new float[2];
	/// <summary>Suspension travel of the front and the rear wheel, in inches.</summary>
	readonly float[] _wheelTravel = new float[2];
	float _crankAngle;
	/// <summary>How far the left foot is on its way to the ground, from 0 to 1.</summary>
	float _footDownFraction;
	/// <summary>Where the balls of the rider's feet are on the bike while it is upright, the left one first.</summary>
	readonly Vector3[] _soles = new Vector3[2];
	readonly BikeRider _rider = new();

	/// <summary>Runs after the Sandbox game's vehicle has reset its bones, and before it poses the rider, who reaches for them.</summary>
	internal void Pose()
	{
		var dt = Time.Delta;
		if ( dt <= 0 || !Renderer.IsValid() || Renderer.Model is not { IsError: false } model ) return;
		_leaningObjects ??= [.. GameObject.Children.Select( child => (child, child.LocalPosition, child.LocalRotation) )];
		PoseWheels( model, dt );
		PoseCranks( model, dt );
		UpdateLean( dt );
		PoseFeet();

		// The bike leans about its center line on the ground.
		var lean = Rotation.FromAxis( Vector3.Forward, Lean );
		foreach ( var (child, position, rotation) in _leaningObjects )
		{
			if ( !child.IsValid() ) continue;
			child.LocalPosition = lean * position;
			child.LocalRotation = lean * rotation;
		}
	}

	/// <summary>
	/// Leans the bike into the turn, and puts the left foot down when it stands. Speed and yaw rate come from the last frame, so that this
	/// works on every machine.
	/// </summary>
	void UpdateLean( float dt )
	{
		var target = 0f;
		var speed = 0f;
		if ( _hasLastPose )
		{
			var yawRate = (WorldRotation * _lastRotation.Inverse).Angles().yaw.DegreeToRadian() / dt;
			speed = (WorldPosition - _lastPosition).Dot( WorldRotation.Forward ) / dt;
			// A left turn has a positive yaw rate and a negative lean.
			target = -MathF.Atan2( yawRate * speed, Units.Gravity ).RadianToDegree();
		}
		(_lastRotation, _lastPosition, _hasLastPose) = (WorldRotation, WorldPosition, true);
		var ridden = IsAboard && !IsKnockedOver;
		var standing = ridden && MathF.Abs( speed ) < FootDownSpeedMph * Units.InchesPerSecondPerMph;
		_footDownFraction = _footDownFraction.Approach( standing ? 1 : 0, dt * 3 );
		target = ridden ? target.Clamp( -MaxLean, MaxLean ) - RestLean * _footDownFraction : 0;
		var step = (target - Lean) * MathF.Min( 1, LeanRate * dt );
		Lean += step.Clamp( -MaxLeanSpeed * dt, MaxLeanSpeed * dt );
	}

	/// <summary>Rolls and lifts both wheels with those of the Sandbox game's vehicle. The front wheel moves along the fork.</summary>
	void PoseWheels( Model model, float dt )
	{
		var spins = Vehicle.Read<Vector4>( "WheelAngularVelocity" );
		var travels = Vehicle.Read<Vector4>( "SuspensionTravel" );
		var fork = SteeringAxis.Normal;
		// The wheels of the Sandbox game's vehicle are in the order front left, front right, rear left, rear right.
		foreach ( var (i, name, contact) in new[] { (0, BikeShape.FrontWheelBone, 0), (1, BikeShape.RearWheelBone, 2) } )
		{
			if ( FindBoneObject( model, name ) is not { IsValid: true } wheel ) continue;
			_wheelAngles[i] = (_wheelAngles[i] + spins[contact].RadianToDegree() * dt) % 360;
			_wheelTravel[i] += (travels[contact] - _wheelTravel[i]) * (1 - MathF.Exp( -30 * dt ));
			var rest = FindRestTransform( model, name );
			wheel.Flags |= GameObjectFlags.ProceduralBone;
			wheel.LocalPosition = rest.Position + (i == 0 ? -fork / MathF.Max( fork.z, 0.5f ) : Vector3.Down) * _wheelTravel[i];
			wheel.LocalRotation = rest.Rotation * Rotation.FromAxis( Vector3.Left, _wheelAngles[i] );
		}
	}

	/// <summary>Turns the cranks with the rear wheel while the rider pedals. Otherwise the freewheel lets them stand.</summary>
	void PoseCranks( Model model, float dt )
	{
		if ( IsPedaling || IsPedalDriven && Vehicle.IsDrivingAhead() )
			_crankAngle = (_crankAngle + Vehicle.Read<Vector4>( "WheelAngularVelocity" ).z.RadianToDegree() * CrankRatio * dt) % 360;
		if ( FindBoneObject( model, BikeShape.CrankBone ) is not { IsValid: true } crank ) return;
		var turn = Rotation.FromAxis( Vector3.Left, CrankRestAngle + _crankAngle );
		crank.Flags |= GameObjectFlags.ProceduralBone;
		crank.LocalRotation = turn;
		for ( var side = 0; side < 2; side++ )
		{
			if ( FindBoneObject( model, BikeShape.PedalBone( side ) ) is not { IsValid: true } pedal ) continue;
			pedal.Flags |= GameObjectFlags.ProceduralBone;
			pedal.LocalRotation = turn.Inverse;
		}
	}

	/// <summary>
	/// The left foot goes to the ground when the bike stands. The engine's own points for the feet follow, for bodies that
	/// <see cref="BikeRider"/> doesn't know.
	/// </summary>
	void PoseFeet()
	{
		var turn = Rotation.FromAxis( Vector3.Left, CrankRestAngle + _crankAngle );
		for ( var side = 0; side < 2; side++ )
			_soles[side] = Pedals.Count < 2 ? FootRests[side]
				: CrankCenter + turn * (Pedals[side] - CrankCenter) + Vector3.Up * PedalHalfHeight;
		if ( LeftFoot.IsValid() ) LeftFoot.LocalPosition = _soles[0] + AnkleFromSole;
		if ( RightFoot.IsValid() ) RightFoot.LocalPosition = _soles[1] + AnkleFromSole;
	}

	/// <summary>Fits the rider to the bike. Runs after the Sandbox game's vehicle has put them on it.</summary>
	internal void PoseRider()
	{
		if ( Application.IsDedicatedServer || _leaningObjects is null ) return;
		if ( Crew?.Driver?.GetOccupant() is not { } rider || Vehicle.Read<GameObject>( "LeftHand" ) is not { } leftHand
			|| Vehicle.Read<GameObject>( "RightHand" ) is not { } rightHand )
		{
			_rider.Reset();
			return;
		}
		var lean = new Transform( Vector3.Zero, Rotation.FromAxis( Vector3.Forward, Lean ) );
		var bike = WorldTransform.ToWorld( lean );
		var down = _footDownFraction * _footDownFraction * (3 - 2 * _footDownFraction);
		// The ground doesn't lean with the bike.
		var left = Vector3.Lerp( bike.PointToWorld( _soles[0] ), WorldTransform.PointToWorld( FootDown ), down )
			+ WorldRotation.Up * (MathF.Sin( down * MathF.PI ) * 4);
		_rider.Pose( Vehicle, rider, RiderTilt, bike.Rotation,
			[leftHand.WorldTransform, rightHand.WorldTransform], [left, bike.PointToWorld( _soles[1] )],
			// To stand on a high bike, the rider slips off the saddle, forward and to the side of the foot.
			WorldRotation * StandingShift * down );
	}

	GameObject FindBoneObject( Model model, string name ) =>
		model.Bones.HasBone( name ) ? Renderer.GetBoneObject( model.Bones.GetBone( name ).Index ) : null;

	/// <summary>Rest transform of a bone relative to its parent. The model has it relative to the root.</summary>
	static Transform FindRestTransform( Model model, string name )
	{
		var bone = model.Bones.GetBone( name );
		return bone.Parent is { } parent ? parent.LocalTransform.ToLocal( bone.LocalTransform ) : bone.LocalTransform;
	}
}
