using System;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>
/// A seat of a vehicle, on an object of its own at the vehicle's origin. Players sit by themselves. No character of the game has an
/// animation for it, so soldiers are sat down here.
/// </summary>
[Title( "Vehicle Seat" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleSeat : BaseChair
{
	/// <summary>Where the hips of whoever sits here are.</summary>
	[Property] public Vector3 Hips { get; set; }
	/// <summary>The point on the floor between their ankles, at the height of an ankle.</summary>
	[Property] public Vector3 Feet { get; set; }
	/// <summary>What a soldier who rides here aims at: something past the windshield, which their gun would stick through.</summary>
	[Property] public GameObject Outlook { get; set; }

	SeatedLegs _legs;

	internal void SeatSoldier()
	{
		var body = GetOccupant<BaseNpc>()?.Renderer;
		if ( _legs is not null && !_legs.IsOf( body ) ) Release();
		if ( !body.IsValid() || !body.SceneModel.IsValid() ) return;
		_legs ??= SeatedLegs.Of( body );
		_legs?.Pose( WorldTransform, Hips, Feet );
	}

	void Release()
	{
		_legs?.Release();
		_legs = null;
	}

	protected override void OnDisabled() => Release();
}

/// <summary>Sits soldiers down between the frame's animation and its bones, so that the vehicle and the soldier's own animation have both moved.</summary>
public sealed class VehicleSeats : GameObjectSystem<VehicleSeats>
{
	public VehicleSeats( Scene scene ) : base( scene ) => Listen( Stage.UpdateBones, -1000, Pose, nameof( VehicleSeats ) );

	void Pose()
	{
		foreach ( var seat in Scene.GetAll<VehicleSeat>() ) seat.SeatSoldier();
	}
}

/// <summary>Bends the legs of somebody who stands, and moves them down until their hips are on the seat. The rest of them goes on as it was.</summary>
internal sealed class SeatedLegs
{
	/// <summary>How far they lean back, and how far each ankle is from the middle.</summary>
	const float Recline = -8, Stance = 5;

	sealed record Joint( GameObject Object, Transform Rest );
	sealed record Leg( Joint Thigh, Joint Calf, Joint Foot, float Side );

	readonly SkinnedModelRenderer _body;
	readonly Model _model;
	readonly Transform _standing;
	readonly Joint _pelvis;
	readonly Leg[] _legs;

	SeatedLegs( SkinnedModelRenderer body, Joint pelvis, Leg[] legs )
	{
		(_body, _model, _standing, _pelvis, _legs) = (body, body.Model, body.LocalTransform, pelvis, legs);
		foreach ( var joint in Bent ) joint.Object.Flags |= GameObjectFlags.ProceduralBone;
	}

	IEnumerable<Joint> Bent => _legs.SelectMany( leg => new[] { leg.Thigh, leg.Calf, leg.Foot } );

	internal bool IsOf( SkinnedModelRenderer body ) => body.IsValid() && body == _body && body.Model == _model && _pelvis.Object.IsValid();

	/// <summary>Null for a body that has no such legs.</summary>
	internal static SeatedLegs Of( SkinnedModelRenderer body )
	{
		Joint Find( string name ) => body.Model?.Bones.GetBone( $"ValveBiped.Bip01_{name}" ) is { } bone && body.GetBoneObject( bone ) is { IsValid: true } found
			? new( found, bone.LocalTransform ) : null;
		Leg FindLeg( string side, float sign ) => Find( $"{side}_Thigh" ) is { } thigh && Find( $"{side}_Calf" ) is { } calf && Find( $"{side}_Foot" ) is { } foot
			? new( thigh, calf, foot, sign ) : null;
		return Find( "Pelvis" ) is { } pelvis && FindLeg( "L", 1 ) is { } left && FindLeg( "R", -1 ) is { } right ? new( body, pelvis, [left, right] ) : null;
	}

	internal void Pose( Transform vehicle, Vector3 hips, Vector3 feet )
	{
		// The hips as they were last drawn, so that they stay put while the animation shifts them about.
		var hipsInBody = _body.WorldTransform.PointToLocal( _pelvis.Object.WorldPosition );
		var upright = new Transform( Vector3.Zero, vehicle.Rotation * Rotation.FromPitch( Recline ), _body.WorldScale );
		_body.WorldTransform = upright.WithPosition( vehicle.PointToWorld( hips ) - upright.PointToWorld( hipsInBody ) );

		foreach ( var (thigh, calf, foot, side) in _legs )
		{
			var scale = _body.WorldScale.z;
			var hip = _pelvis.Object.WorldTransform.PointToWorld( _pelvis.Rest.PointToLocal( thigh.Rest.Position ) );
			var upper = thigh.Rest.Position.Distance( calf.Rest.Position ) * scale;
			var lower = calf.Rest.Position.Distance( foot.Rest.Position ) * scale;
			var reach = vehicle.PointToWorld( feet + Vector3.Left * Stance * side ) - hip;
			var length = reach.Length.Clamp( MathF.Abs( upper - lower ) + 0.1f, upper + lower - 0.1f );
			var along = reach.Normal;

			// The knee is above the line from the hip to the ankle.
			var ankle = hip + along * length;
			var bend = (vehicle.Up - along * vehicle.Up.Dot( along )).Normal;
			var middle = (upper * upper - lower * lower + length * length) / (2 * length);
			var knee = hip + along * middle + bend * MathF.Sqrt( MathF.Max( upper * upper - middle * middle, 0 ) );

			var rest = vehicle.Rotation;
			var turn = Rotation.FromToRotation( rest * (calf.Rest.Position - thigh.Rest.Position).Normal, (knee - hip).Normal ) * rest;
			Place( thigh, hip, turn * thigh.Rest.Rotation );
			turn = Rotation.FromToRotation( turn * (foot.Rest.Position - calf.Rest.Position).Normal, (ankle - knee).Normal ) * turn;
			Place( calf, knee, turn * calf.Rest.Rotation );
			Place( foot, ankle, rest * foot.Rest.Rotation );
		}

		static void Place( Joint joint, Vector3 position, Rotation rotation )
		{
			joint.Object.WorldPosition = position;
			joint.Object.WorldRotation = rotation;
		}
	}

	internal void Release()
	{
		foreach ( var joint in Bent )
			if ( joint.Object.IsValid() ) joint.Object.Flags &= ~GameObjectFlags.ProceduralBone;
		if ( _body.IsValid() ) _body.LocalTransform = _standing;
	}
}
