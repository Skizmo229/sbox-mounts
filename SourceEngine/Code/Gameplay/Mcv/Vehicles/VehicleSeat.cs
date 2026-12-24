using System;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>
/// A seat of a vehicle, on an object of its own at the vehicle's origin. Players sit by themselves. No character of the game has an
/// animation for it, so soldiers are sat down here.
/// </summary>
[Title( "Vehicle Seat" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleSeat : BaseChair, IOutlook
{
	/// <summary>Where the hips of whoever sits here are.</summary>
	[Property] public Vector3 Hips { get; set; }
	/// <summary>The point on the floor between their ankles, at the height of an ankle.</summary>
	[Property] public Vector3 Feet { get; set; }
	/// <summary>Which way they face, in degrees to the left of ahead.</summary>
	[Property] public float Facing { get; set; }
	/// <summary>Whether they stand here, as soldiers do by themselves.</summary>
	[Property] public bool IsStanding { get; set; }
	/// <summary>How far a soldier leans back, in degrees.</summary>
	[Property] public float Recline { get; set; } = 8;
	/// <summary>What a soldier who rides here aims at: something past the windshield, which their gun would stick through.</summary>
	[Property] public GameObject Outlook { get; set; }
	/// <summary>The guns that a player who sits here points. They look wherever they like then, and the vehicle doesn't turn their eyes with it.</summary>
	[Property] public VehicleTurret Aims { get; set; }

	SeatedLegs _legs;
	/// <summary>How far above their feet grips can be reached standing up, and how much lower than that when they crouch.</summary>
	const float LowestGrip = 44, DuckDepth = 28;

	SkinnedModelRenderer _holder;
	PlayerController _looker;
	float _heading;

	public override Transform CalculateEyeTransform( PlayerController player )
	{
		var eye = base.CalculateEyeTransform( player );
		if ( !Aims.IsValid() ) return eye;
		if ( player != _looker )
		{
			// They start out looking where the gun points.
			_looker = player;
			_heading = Aims.Heading;
		}
		return eye.WithRotation( Rotation.FromYaw( _heading ) * player.EyeAngles.ToRotation() );
	}

	protected override void OnUpdate()
	{
		var player = GetOccupant();
		if ( _looker.IsValid() && player != _looker ) _looker = null;
		if ( _holder.IsValid() && player?.Renderer != _holder ) LetGo();
	}

	/// <summary>Puts their hands on a gun out in the open.</summary>
	public override void UpdatePlayerAnimator( PlayerController controller, SkinnedModelRenderer renderer )
	{
		base.UpdatePlayerAnimator( controller, renderer );
		if ( !Aims.IsValid() || !Aims.LeftHand.IsValid() || !renderer.IsValid() ) return;
		if ( _holder != renderer ) LetGo();
		_holder = renderer;
		var parameters = renderer.Animation.Parameters;
		foreach ( var (hand, grip) in new[] { ("ik.hand_left", Aims.LeftHand), ("ik.hand_right", Aims.RightHand) } )
			if ( parameters.TrySet( hand, renderer.WorldTransform.ToLocal( grip.WorldTransform ) ) ) parameters.TrySet( $"{hand}.enabled", true );
		// The grips go down when the gun points up.
		var height = renderer.WorldTransform.PointToLocal( (Aims.LeftHand.WorldPosition + Aims.RightHand.WorldPosition) / 2 ).z;
		parameters.TrySet( "duck", ((LowestGrip - height) / DuckDepth).Clamp( 0, 1 ) );
	}

	void LetGo()
	{
		if ( _holder.IsValid() )
		{
			foreach ( var hand in new[] { "ik.hand_left", "ik.hand_right" } ) _holder.Animation.Parameters.TrySet( $"{hand}.enabled", false );
			_holder.Animation.Parameters.TrySet( "duck", 0f );
		}
		_holder = null;
	}

	SkinnedModelRenderer SoldierBody => GetOccupant<BaseNpc>()?.Renderer;

	/// <summary>Lets go of a soldier who sits somewhere else now.</summary>
	internal void ReleaseLeaver()
	{
		if ( _legs is not null && !_legs.IsOf( SoldierBody ) ) Release();
	}

	internal void SeatSoldier()
	{
		var body = SoldierBody;
		if ( IsStanding || !body.IsValid() || !body.SceneModel.IsValid() ) return;
		_legs ??= SeatedLegs.Of( body );
		var place = new Transform( Hips, Rotation.FromYaw( Facing ) );
		_legs?.Pose( WorldTransform.ToWorld( place ), place.PointToLocal( Feet ), Recline );
	}

	void Release()
	{
		_legs?.Release();
		_legs = null;
	}

	protected override void OnDisabled()
	{
		Release();
		LetGo();
	}
}

/// <summary>Sits soldiers down between the frame's animation and its bones, so that the vehicle and the soldier's own animation have both moved.</summary>
public sealed class VehicleSeats : GameObjectSystem<VehicleSeats>
{
	public VehicleSeats( Scene scene ) : base( scene ) => Listen( Stage.UpdateBones, -1000, Pose, nameof( VehicleSeats ) );

	void Pose()
	{
		// Every seat lets go first. One that did so after another had taken the same soldier would undo what that one does.
		foreach ( var seat in Scene.GetAll<VehicleSeat>() ) seat.ReleaseLeaver();
		foreach ( var seat in Scene.GetAll<VehicleSeat>() ) seat.SeatSoldier();
	}
}

/// <summary>Bends the legs of somebody who stands, and moves them down until their hips are on the seat. The rest of them goes on as it was.</summary>
internal sealed class SeatedLegs
{
	/// <summary>How far each ankle is from the middle.</summary>
	const float Stance = 5;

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

	/// <summary>The seat is where their hips go, and faces where they do.</summary>
	internal void Pose( Transform seat, Vector3 feet, float recline )
	{
		// The hips as they were last drawn, so that they stay put while the animation shifts them about.
		var hipsInBody = _body.WorldTransform.PointToLocal( _pelvis.Object.WorldPosition );
		var upright = new Transform( Vector3.Zero, seat.Rotation * Rotation.FromPitch( -recline ), _body.WorldScale );
		_body.WorldTransform = upright.WithPosition( seat.Position - upright.PointToWorld( hipsInBody ) );

		foreach ( var (thigh, calf, foot, side) in _legs )
		{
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
