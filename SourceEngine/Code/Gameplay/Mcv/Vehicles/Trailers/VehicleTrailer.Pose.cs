using System;

namespace Source1.Mcv;

/// <summary>Poses the wheels, legs and drawbar of a trailer, on every machine.</summary>
public sealed partial class VehicleTrailer
{
	/// <summary>Smoothed copy of <see cref="_wheelOffsets"/>.</summary>
	float[] _drawnOffsets = [];
	/// <summary>In degrees.</summary>
	float[] _wheelAngles = [];
	/// <summary>Position in the last frame.</summary>
	Vector3? _lastPosition;
	/// <summary>How far the legs are folded, from 0 to 1.</summary>
	float? _foldedFraction;
	/// <summary>Positions of the spread legs' bones.</summary>
	Vector3[] _legRestPositions = [];

	/// <summary>Poses the bones of the wheels, the legs and the drawbar.</summary>
	internal void Pose()
	{
		if ( Application.IsHeadless || !Renderer.IsValid() || _drawnOffsets.Length != WheelCount ) return;
		PoseWheels();
		PoseLegs();
		if ( !Drawbar.IsValid() ) return;
		var rest = Rotation.LookAt( TowEye - Drawbar.LocalPosition );
		Drawbar.LocalRotation = TowVehicle.IsValid() && TowVehicle.GetComponent<VehicleCrew>() is { } crew
			? DrawbarRotation( crew ) * rest.Inverse : Rotation.Identity;
	}

	/// <summary>Turns the wheels as far as the trailer has gone since the last frame.</summary>
	void PoseWheels()
	{
		var moved = _lastPosition is { } last ? WorldPosition - last : Vector3.Zero;
		_lastPosition = WorldPosition;
		var steering = SteeringAngle;
		// Beyond that distance, something has moved the trailer to another place.
		var rolled = moved.Length > 200 ? 0 : (moved.Dot( WorldRotation.Forward ) / WheelRadius).RadianToDegree();
		for ( var i = 0; i < WheelCount && i < WheelBones.Count; i++ )
		{
			_drawnOffsets[i] += (_wheelOffsets[i] - _drawnOffsets[i]) * (1 - MathF.Exp( -30 * Time.Delta ));
			_wheelAngles[i] = (_wheelAngles[i] + rolled) % 360;
			var (bone, spin) = (Renderer.GetBoneObject( WheelBones[i] ), Renderer.GetBoneObject( $"{WheelBones[i]}_spin" ));
			// The engine makes these objects, and may make them again. It would put the wheels back in every frame.
			VehiclePoseSystem.TakeOverBones( [bone, spin] );
			if ( bone.IsValid() ) bone.LocalPosition = WheelCenter( i ) + Vector3.Up * _drawnOffsets[i];
			if ( spin.IsValid() )
			{
				var turn = Rotation.FromYaw( i < 2 && Axles.Count > 1 ? steering : 0 );
				spin.WorldRotation = WorldRotation * turn * Rotation.FromPitch( _wheelAngles[i] );
			}
		}
	}

	void PoseLegs()
	{
		var wanted = TowVehicle.IsValid() ? 1f : 0;
		_foldedFraction = (_foldedFraction ?? wanted).Approach( wanted, Time.Delta / FoldTime );
		if ( _legRestPositions.Length != Legs.Count ) _legRestPositions = [.. Legs.Select( leg => leg.LocalPosition )];
		for ( var i = 0; i < Legs.Count && i < LegFolds.Count; i++ )
		{
			var fold = LegFolds[i];
			Legs[i].LocalRotation = Rotation.FromAxis( new( fold.x, fold.y, fold.z ), fold.w * _foldedFraction.Value );
			Legs[i].LocalPosition = _legRestPositions[i]
				+ Vector3.Up * (i < LegRaises.Count ? LegRaises[i] : 0) * _foldedFraction.Value;
		}
	}
}
