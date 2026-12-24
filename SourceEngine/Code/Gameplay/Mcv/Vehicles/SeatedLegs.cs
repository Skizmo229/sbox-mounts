using System;

namespace Source1.Mcv;

/// <summary>
/// Bends the legs of somebody who stands, and moves them down until their hips are on a seat. The rest of their body goes on as it was.
/// </summary>
internal sealed class SeatedLegs
{
	/// <summary>How far each ankle is from the middle, in inches.</summary>
	const float Stance = 5;

	/// <summary>A bone of the body, and where it rests in the model.</summary>
	sealed record Joint( GameObject Object, Transform Rest );
	/// <summary>The bones of a leg. The side is 1 for the left one, and -1 for the right one.</summary>
	sealed record Leg( Joint Thigh, Joint Calf, Joint Foot, float Side );

	readonly SkinnedModelRenderer _body;
	readonly Model _model;
	/// <summary>Where the body is while it stands.</summary>
	readonly Transform _standing;
	readonly Joint _pelvis;
	readonly Leg[] _legs;

	SeatedLegs( SkinnedModelRenderer body, Joint pelvis, Leg[] legs )
	{
		(_body, _model, _standing, _pelvis, _legs) = (body, body.Model, body.LocalTransform, pelvis, legs);
		foreach ( var joint in Bent ) joint.Object.Flags |= GameObjectFlags.ProceduralBone;
	}

	/// <summary>The bones that are moved.</summary>
	IEnumerable<Joint> Bent => _legs.SelectMany( leg => new[] { leg.Thigh, leg.Calf, leg.Foot } );

	/// <summary>Whether these are the legs of a body as it is now.</summary>
	internal bool IsOf( SkinnedModelRenderer body ) =>
		body.IsValid() && body == _body && body.Model == _model && _pelvis.Object.IsValid();

	/// <summary>The legs of a body, or null for a body that has no legs like those of the game's characters.</summary>
	internal static SeatedLegs Of( SkinnedModelRenderer body )
	{
		Joint Find( string name )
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

	/// <summary>Sits the body down.</summary>
	/// <param name="seat">Where the hips go in the world, and the way that they face.</param>
	/// <param name="feet">The point between the ankles, seen from there.</param>
	/// <param name="recline">How far the body leans back, in degrees.</param>
	internal void Pose( Transform seat, Vector3 feet, float recline )
	{
		// The hips are where they were last drawn, so that they stay put while the animation shifts them about.
		var hipsInBody = _body.WorldTransform.PointToLocal( _pelvis.Object.WorldPosition );
		var upright = new Transform( Vector3.Zero, seat.Rotation * Rotation.FromPitch( -recline ), _body.WorldScale );
		_body.WorldTransform = upright.WithPosition( seat.Position - upright.PointToWorld( hipsInBody ) );

		foreach ( var leg in _legs ) Bend( leg, seat, feet );
	}

	/// <summary>Bends one leg so that its ankle gets to the floor.</summary>
	void Bend( Leg leg, Transform seat, Vector3 feet )
	{
		var (thigh, calf, foot, side) = leg;
		var scale = _body.WorldScale.z;
		var hip = _pelvis.Object.WorldTransform.PointToWorld( _pelvis.Rest.PointToLocal( thigh.Rest.Position ) );
		var upper = thigh.Rest.Position.Distance( calf.Rest.Position ) * scale;
		var lower = calf.Rest.Position.Distance( foot.Rest.Position ) * scale;
		var reach = seat.PointToWorld( feet + Vector3.Left * Stance * side ) - hip;
		var length = reach.Length.Clamp( MathF.Abs( upper - lower ) + 0.1f, upper + lower - 0.1f );
		var along = reach.Normal;

		// The knee is above the line from the hip to the ankle.
		var ankle = hip + along * length;
		var bend = (seat.Up - along * seat.Up.Dot( along )).Normal;
		var middle = (upper * upper - lower * lower + length * length) / (2 * length);
		var knee = hip + along * middle + bend * MathF.Sqrt( MathF.Max( upper * upper - middle * middle, 0 ) );

		var rest = seat.Rotation;
		var turn = Rotation.FromToRotation( rest * (calf.Rest.Position - thigh.Rest.Position).Normal, (knee - hip).Normal ) * rest;
		Place( thigh, hip, turn * thigh.Rest.Rotation );
		turn = Rotation.FromToRotation( turn * (foot.Rest.Position - calf.Rest.Position).Normal, (ankle - knee).Normal ) * turn;
		Place( calf, knee, turn * calf.Rest.Rotation );
		Place( foot, ankle, rest * foot.Rest.Rotation );
	}

	/// <summary>Moves a bone in the world.</summary>
	static void Place( Joint joint, Vector3 position, Rotation rotation )
	{
		joint.Object.WorldPosition = position;
		joint.Object.WorldRotation = rotation;
	}

	/// <summary>Lets the body stand again.</summary>
	internal void Release()
	{
		foreach ( var joint in Bent )
			if ( joint.Object.IsValid() ) joint.Object.Flags &= ~GameObjectFlags.ProceduralBone;
		if ( _body.IsValid() ) _body.LocalTransform = _standing;
	}
}
