using System;

namespace Source1.Mcv;

/// <summary>Finds what the gunner looks at, and turns the turret and the gun toward it.</summary>
public sealed partial class VehicleTurret
{
	/// <summary>How far the gunner can aim, in inches.</summary>
	internal const float MaxAimDistance = 20000;
	/// <summary>A target nearer than this to the turret is beside it rather than in front of it, in inches.</summary>
	const float MinAimDistance = 200;

	/// <summary>On the host, the line from the eyes of whoever aims to what they look at. Guided missiles follow it.</summary>
	internal (Vector3 From, Vector3 To)? SightLine =>
		_target is { } target && Aimer is { IsValid: true } aimer ? (aimer.EyeTransform.Position, target) : null;

	/// <summary>The first thing outside of the vehicle on a line.</summary>
	SceneTraceResult TraceLine( Vector3 from, Vector3 to ) => Scene.Trace.Ray( from, to )
		.IgnoreGameObjectHierarchy( GameObject.Root )
		.WithoutTags( TraceTags.NonTarget )
		.UseHitboxes()
		.Run();

	/// <summary>The point in the world at the middle of the screen.</summary>
	Vector3 FindTarget()
	{
		// The player's own view. The camera itself can be elsewhere, such as at the gunsight.
		var look = Scene.Camera.View.ForwardRay;
		// In third person, only what is beyond the vehicle counts.
		var start = look.Project( MathF.Max( 0, (TraverseBone.WorldPosition - look.Position).Dot( look.Forward ) ) );
		var far = start + look.Forward * MaxAimDistance;
		var hit = TraceLine( start, far );
		var isInFront = hit.Hit && !hit.StartedSolid && hit.EndPosition.Distance( TraverseBone.WorldPosition ) > MinAimDistance;
		return isInFront ? hit.EndPosition : far;
	}

	/// <summary>Moves the yaw and the pitch by one tick, so that the barrel's axis gets nearer to a point.</summary>
	/// <param name="mustBeLevel">Keeps the gun at pitch 0 for loading. Only the turret follows.</param>
	void AimAt( Vector3 target, bool mustBeLevel )
	{
		// The barrel is to the side of the axis that the turret turns about by trunnion.y, and above the trunnion by BoreHeight. Both
		// offsets are made up for, so that the axis of the barrel goes through the target.
		var targetOffset = TraverseBone.Parent.WorldTransform.PointToLocal( target ) - TraverseBone.LocalPosition;
		var trunnion = ElevationBone.LocalPosition;
		var distance = MathF.Max( targetOffset.WithZ( 0 ).Length, MathF.Abs( trunnion.y ) + 1 );
		var targetYaw = (MathF.Atan2( targetOffset.y, targetOffset.x ) - MathF.Asin( trunnion.y / distance )).RadianToDegree();
		var targetFromTrunnion = new Vector2(
			MathF.Max( MathF.Sqrt( distance * distance - trunnion.y * trunnion.y ) - trunnion.x, 1 ), targetOffset.z - trunnion.z );
		var targetPitch = (MathF.Atan2( targetFromTrunnion.y, targetFromTrunnion.x )
			- MathF.Asin( (BoreHeight / targetFromTrunnion.Length).Clamp( -1, 1 ) )).RadianToDegree();

		// Without a limit, the turret takes the short way around.
		var maxStep = TraverseSpeed * Time.Delta;
		var rangeCenter = (YawRange.x + YawRange.y) / 2;
		float remaining;
		if ( YawRange.y - YawRange.x >= 360 ) remaining = MathX.DeltaDegrees( Yaw, targetYaw );
		else
		{
			var clampedYaw = (rangeCenter + MathX.DeltaDegrees( rangeCenter, targetYaw )).Clamp( YawRange.x, YawRange.y );
			remaining = clampedYaw - (rangeCenter + MathX.DeltaDegrees( rangeCenter, Yaw ));
		}
		Yaw = MathX.DeltaDegrees( 0, Yaw + remaining.Clamp( -maxStep, maxStep ) );

		var minPitch = GetMinPitch( MathF.Abs( MathX.DeltaDegrees( 0, targetYaw ) ) );
		Pitch = Pitch.Approach( (mustBeLevel ? 0 : targetPitch).Clamp( minPitch, PitchRange.y ), ElevationSpeed * Time.Delta );
	}

	/// <summary>
	/// Lowest pitch that is allowed now. The gun starts to rise early enough to be above an obstacle when the turret gets there.
	/// </summary>
	/// <param name="targetYaw">Degrees from straight ahead that the turret is going to.</param>
	float GetMinPitch( float targetYaw )
	{
		// Degrees that the turret turns while the gun rises to a pitch.
		float GetLeadAngle( float pitch ) => ElevationSpeed > 0 ? MathF.Max( 0, pitch - Pitch ) / ElevationSpeed * TraverseSpeed : 0;
		var currentYaw = MathF.Abs( Yaw );
		var rearLimit = RearSectorYaw - GetLeadAngle( RearMinPitch );
		var frontLimit = FrontSectorYaw > 0 ? FrontSectorYaw + GetLeadAngle( FrontMinPitch ) : 0;
		var minPitch = PitchRange.x;
		if ( currentYaw > rearLimit && targetYaw > rearLimit || currentYaw > RearSectorYaw )
			minPitch = MathF.Max( minPitch, RearMinPitch );
		if ( currentYaw < frontLimit && targetYaw < frontLimit || currentYaw < FrontSectorYaw )
			minPitch = MathF.Max( minPitch, FrontMinPitch );
		return minPitch;
	}
}
