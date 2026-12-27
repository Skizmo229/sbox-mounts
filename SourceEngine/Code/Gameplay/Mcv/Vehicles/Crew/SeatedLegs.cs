using System;

namespace Source1.Mcv;

/// <summary>
/// Makes a standing NPC sit: lowers the hips onto a seat and bends the legs with two-bone IK. The rest keeps its animation.
/// </summary>
internal sealed class SeatedLegs
{
	/// <summary>Distance of each ankle from the middle, in inches.</summary>
	const float HalfStance = 5;

	/// <param name="Rest">Rest transform in the model.</param>
	sealed record BodyBone( GameObject Object, Transform Rest );
	/// <param name="Side">1 for left, and -1 for right.</param>
	sealed record Leg( BodyBone Thigh, BodyBone Calf, BodyBone Foot, float Side );

	readonly SkinnedModelRenderer _body;
	readonly Model _model;
	/// <summary>The body's local transform while it stands.</summary>
	readonly Transform _standing;
	readonly BodyBone _pelvis;
	readonly Leg[] _legs;

	SeatedLegs( SkinnedModelRenderer body, BodyBone pelvis, Leg[] legs )
	{
		(_body, _model, _standing, _pelvis, _legs) = (body, body.Model, body.LocalTransform, pelvis, legs);
		foreach ( var joint in PosedBones ) joint.Object.Flags |= GameObjectFlags.ProceduralBone;
	}

	IEnumerable<BodyBone> PosedBones => _legs.SelectMany( leg => new[] { leg.Thigh, leg.Calf, leg.Foot } );

	/// <summary>Whether these are the legs of a body, and its model hasn't changed.</summary>
	internal bool BelongsTo( SkinnedModelRenderer body ) =>
		body.IsValid() && body == _body && body.Model == _model && _pelvis.Object.IsValid();

	/// <summary>The legs of a body, or null if it doesn't have the bones of the game's characters.</summary>
	internal static SeatedLegs TryCreate( SkinnedModelRenderer body )
	{
		BodyBone Find( string name )
		{
			if ( body.Model?.Bones.GetBone( $"ValveBiped.Bip01_{name}" ) is not { } bone ) return null;
			return body.GetBoneObject( bone ) is { IsValid: true } found ? new( found, bone.LocalTransform ) : null;
		}

		Leg FindLeg( string side, float sign )
		{
			if ( Find( $"{side}_Thigh" ) is not { } thigh || Find( $"{side}_Calf" ) is not { } calf ) return null;
			return Find( $"{side}_Foot" ) is { } foot ? new( thigh, calf, foot, sign ) : null;
		}

		if ( Find( "Pelvis" ) is not { } pelvis || FindLeg( "L", 1 ) is not { } left ) return null;
		return FindLeg( "R", -1 ) is { } right ? new( body, pelvis, [left, right] ) : null;
	}

	/// <param name="seat">World position of the hips, and the direction that they face.</param>
	/// <param name="feet">The point between the ankles, relative to that.</param>
	/// <param name="recline">How far the body leans back, in degrees.</param>
	internal void Pose( Transform seat, Vector3 feet, float recline )
	{
		// Uses the hips as they were last drawn, which keeps them in place while the animation sways.
		var hipsInBody = _body.WorldTransform.PointToLocal( _pelvis.Object.WorldPosition );
		var upright = new Transform( Vector3.Zero, seat.Rotation * Rotation.FromPitch( -recline ), _body.WorldScale );
		_body.WorldTransform = upright.WithPosition( seat.Position - upright.PointToWorld( hipsInBody ) );

		foreach ( var leg in _legs ) BendLeg( leg, seat, feet );
	}

	/// <summary>Bends one leg so that its ankle reaches the floor.</summary>
	void BendLeg( Leg leg, Transform seat, Vector3 feet )
	{
		var (thigh, calf, foot, side) = leg;
		var scale = _body.WorldScale.z;
		var hip = _pelvis.Object.WorldTransform.PointToWorld( _pelvis.Rest.PointToLocal( thigh.Rest.Position ) );
		var upper = thigh.Rest.Position.Distance( calf.Rest.Position ) * scale;
		var lower = calf.Rest.Position.Distance( foot.Rest.Position ) * scale;
		var reach = seat.PointToWorld( feet + Vector3.Left * HalfStance * side ) - hip;
		var length = reach.Length.Clamp( MathF.Abs( upper - lower ) + 0.1f, upper + lower - 0.1f );
		var direction = reach.Normal;

		// The knee goes above the line from the hip to the ankle.
		var ankle = hip + direction * length;
		var kneeDirection = (seat.Up - direction * seat.Up.Dot( direction )).Normal;
		var kneeDistance = (upper * upper - lower * lower + length * length) / (2 * length);
		var knee = hip + direction * kneeDistance
			+ kneeDirection * MathF.Sqrt( MathF.Max( upper * upper - kneeDistance * kneeDistance, 0 ) );

		var rest = seat.Rotation;
		var turn = Rotation.FromToRotation( rest * (calf.Rest.Position - thigh.Rest.Position).Normal, (knee - hip).Normal ) * rest;
		SetBone( thigh, hip, turn * thigh.Rest.Rotation );
		turn = Rotation.FromToRotation( turn * (foot.Rest.Position - calf.Rest.Position).Normal, (ankle - knee).Normal ) * turn;
		SetBone( calf, knee, turn * calf.Rest.Rotation );
		SetBone( foot, ankle, rest * foot.Rest.Rotation );
	}

	static void SetBone( BodyBone joint, Vector3 position, Rotation rotation )
	{
		joint.Object.WorldPosition = position;
		joint.Object.WorldRotation = rotation;
	}

	/// <summary>Lets the body stand again.</summary>
	internal void Release()
	{
		foreach ( var joint in PosedBones )
			if ( joint.Object.IsValid() ) joint.Object.Flags &= ~GameObjectFlags.ProceduralBone;
		if ( _body.IsValid() ) _body.LocalTransform = _standing;
	}
}
