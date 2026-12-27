using System;

namespace Source1.Mcv;

/// <summary>
/// Moves the bones of the turret's model on every machine: traverse, elevation, recoil, rod, tray and lid, and the gunner who stands behind
/// the gun.
/// </summary>
public sealed partial class VehicleTurret
{
	/// <summary>How fast the drawn angles approach the synced ones, per second.</summary>
	const float PoseSmoothingRate = 30;
	/// <summary>Seconds that a barrel takes to slide back.</summary>
	const float RecoilTime = 0.06f;
	/// <summary>Degrees that a shot throws up a machine gun without a <see cref="VehicleGunBelt"/>.</summary>
	const float MuzzleRiseAngle = 0.9f;
	/// <summary>Time constant with which that fades, in seconds.</summary>
	const float MuzzleRiseDecayTime = 0.05f;
	/// <summary>Degrees that the lid of the hatch opens.</summary>
	const float LidOpenAngle = 105;

	readonly TimeSince[] _sinceRecoil = [10, 10];
	readonly Vector3[] _barrelRestPositions = new Vector3[2];
	TimeSince _sinceMuzzleRise = 10;
	/// <summary>The belt whose firing clip says how the gun shakes, if it has one.</summary>
	VehicleGunBelt _muzzleRiseBelt;
	float _drawnYaw, _drawnPitch, _drawnLidAngle;
	float? _drawnTrayYaw;
	Vector3? _rodRestPosition;

	GameObject[] Bones =>
	[
		.. new[] { TraverseBone, ElevationBone, BarrelBone, SecondBarrelBone, LidBone, TrayBone, RodBone }
			.Where( bone => bone.IsValid() )
	];
	GameObject[] Barrels => [BarrelBone, SecondBarrelBone];

	void UpdateBones()
	{
		var blend = 1 - MathF.Exp( -PoseSmoothingRate * Time.Delta );
		_drawnYaw += MathX.DeltaDegrees( _drawnYaw, Yaw ) * blend;
		_drawnPitch += (Pitch - _drawnPitch) * blend;
		TraverseBone.LocalRotation = Rotation.FromYaw( _drawnYaw );
		ElevationBone.LocalRotation = Rotation.FromPitch( -_drawnPitch - MuzzleRise );
		for ( var i = 0; i < Barrels.Length; i++ )
		{
			if ( !Barrels[i].IsValid() ) continue;
			float since = _sinceRecoil[i];
			// Back at a steady speed, then forward again slower and slower.
			var recoilFraction = since < RecoilTime ? since / RecoilTime
				: MathF.Pow( 1 - ((since - RecoilTime) / RecoilReturnTime).Clamp( 0, 1 ), 2 );
			Barrels[i].LocalPosition = _barrelRestPositions[i] + Vector3.Backward * RecoilLength * recoilFraction;
		}
		if ( ArmLength > 0 ) PlaceGunner();
		if ( RodBone.IsValid() )
		{
			_rodRestPosition ??= RodBone.LocalPosition;
			var (now, inModel) =
				(Rotation.FromPitch( -_drawnPitch ) * RodAttachment, Rotation.FromPitch( -RodModelPitch ) * RodAttachment);
			RodBone.LocalPosition = _rodRestPosition.Value + Vector3.Forward * (now.x - inModel.x);
		}
		if ( TrayBone.IsValid() )
		{
			var targetTrayYaw = IsTrayIn ? 0 : TrayStowedYaw;
			var step = MathF.Abs( TrayStowedYaw ) / TraySwingTime * Time.Delta;
			_drawnTrayYaw = (_drawnTrayYaw ?? targetTrayYaw).Approach( targetTrayYaw, step );
			TrayBone.LocalRotation = Rotation.FromYaw( _drawnTrayYaw.Value );
		}
		if ( !LidBone.IsValid() ) return;
		_drawnLidAngle = _drawnLidAngle.Approach( Gunner.IsValid() && Gunner.IsOccupied ? LidOpenAngle : 0, Time.Delta * 400 );
		LidBone.LocalRotation = Rotation.FromPitch( -_drawnLidAngle );
	}

	/// <summary>Degrees that the last shot of a machine gun still throws the gun up.</summary>
	float MuzzleRise
	{
		get
		{
			if ( _muzzleRiseBelt.IsValid() ) return _muzzleRiseBelt.MuzzleRise;
			return _sinceMuzzleRise < 1 ? MuzzleRiseAngle * MathF.Exp( -_sinceMuzzleRise / MuzzleRiseDecayTime ) : 0;
		}
	}

	/// <summary>
	/// Moves the gunner to where there is floor, and turns and leans them toward the grips. Their seat is a child of the traverse bone, so
	/// it already turns with the gun.
	/// </summary>
	void PlaceGunner()
	{
		// Inches that the arms reach beyond ArmLength.
		const float ArmStretch = 4;
		// Inches above the floor.
		const float ShoulderHeight = 57;
		// Degrees.
		const float MaxTurn = 65;
		const float MaxLean = 11;

		// Positions are on the floor, relative to the parent of the traverse bone.
		var hands = (LeftHand.WorldPosition + RightHand.WorldPosition) / 2;
		var grips = TraverseBone.Parent.WorldTransform.PointToLocal( hands ).WithZ( GunnerFloor.Center.z );
		var place = GunnerFloor.ClosestPoint( grips + TraverseBone.LocalRotation.Backward * ArmLength );
		// At the edge of the floor, move along it until the grips are within reach, or as near as they get.
		for ( var i = 0; i < 4 && place.Distance( grips ) > ArmLength + ArmStretch; i++ )
			place = GunnerFloor.ClosestPoint( grips + (place - grips).Normal * (ArmLength + ArmStretch) );

		var toGrips = grips - place;
		var shortfall = MathF.Max( 0, toGrips.Length - ArmLength );
		var yawToGrips = MathX.DeltaDegrees( TraverseBone.LocalRotation.Yaw(), MathF.Atan2( toGrips.y, toGrips.x ).RadianToDegree() );
		var turn = (yawToGrips * MathF.Min( shortfall / (ArmStretch * 1.5f), 1 )).Clamp( -MaxTurn, MaxTurn );
		var lean = MathF.Min( MathF.Asin( MathF.Min( shortfall / ShoulderHeight, 1 ) ).RadianToDegree(), MaxLean );

		// Turn and lean about the feet.
		var seat = Gunner.GameObject;
		seat.LocalRotation = Rotation.FromYaw( turn ) * Rotation.FromPitch( lean );
		seat.LocalPosition = TraverseBone.LocalRotation.Inverse * (place - TraverseBone.LocalPosition)
			- seat.LocalRotation * Gunner.SeatPosition.LocalPosition;
	}

	/// <summary>Starts the recoil of a barrel.</summary>
	internal void RecoilBarrel( bool isSecond ) => _sinceRecoil[isSecond ? 1 : 0] = 0;

	/// <summary>Starts the shake of a machine gun that has fired.</summary>
	/// <param name="belt">The gun's belt, whose firing clip says how it shakes. Null for a gun without one.</param>
	internal void StartMuzzleRise( VehicleGunBelt belt ) => (_sinceMuzzleRise, _muzzleRiseBelt) = (0, belt);
}
