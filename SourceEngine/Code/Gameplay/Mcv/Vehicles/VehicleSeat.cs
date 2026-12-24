using System;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>
/// A seat of a vehicle, on an object of its own at the vehicle's origin. The engine sits players down by itself. No character of the game
/// has an animation for sitting, so soldiers are sat down here.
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
	/// <summary>Whether they stand here. Soldiers do that by themselves.</summary>
	[Property] public bool IsStanding { get; set; }
	/// <summary>How far a soldier leans back, in degrees.</summary>
	[Property] public float Recline { get; set; } = 8;
	/// <summary>What a soldier who rides here aims at: something past the windshield, which their gun would stick through.</summary>
	[Property] public GameObject Outlook { get; set; }
	/// <summary>
	/// The turret whose guns a player who sits here points. The player can then look wherever they like, and the vehicle doesn't turn their
	/// eyes with it.
	/// </summary>
	[Property] public VehicleTurret Aims { get; set; }

	/// <summary>The legs of the soldier who sits here.</summary>
	SeatedLegs _legs;
	/// <summary>
	/// How far above their feet somebody who stands can reach grips, and how much lower than that when they crouch, in inches.
	/// </summary>
	const float LowestGrip = 44, DuckDepth = 28;

	/// <summary>The body of the player whose hands are on a gun.</summary>
	SkinnedModelRenderer _holder;
	/// <summary>The player who points the guns, and the direction in the world that their view is seen from, in degrees.</summary>
	PlayerController _looker;
	float _heading;

	public override Transform CalculateEyeTransform( PlayerController player )
	{
		var eye = base.CalculateEyeTransform( player );
		if ( !Aims.IsValid() ) return eye;
		if ( player != _looker )
		{
			// The player starts out looking where the gun points.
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

	/// <summary>Puts a player's hands on a gun out in the open.</summary>
	public override void UpdatePlayerAnimator( PlayerController controller, SkinnedModelRenderer renderer )
	{
		base.UpdatePlayerAnimator( controller, renderer );
		if ( !Aims.IsValid() || !Aims.LeftHand.IsValid() || !renderer.IsValid() ) return;
		if ( _holder != renderer ) LetGo();
		_holder = renderer;
		var parameters = renderer.Animation.Parameters;
		foreach ( var (hand, grip) in new[] { ("ik.hand_left", Aims.LeftHand), ("ik.hand_right", Aims.RightHand) } )
			if ( parameters.TrySet( hand, renderer.WorldTransform.ToLocal( grip.WorldTransform ) ) )
				parameters.TrySet( $"{hand}.enabled", true );
		// The grips go down when the gun points up, so the player crouches.
		var height = renderer.WorldTransform.PointToLocal( (Aims.LeftHand.WorldPosition + Aims.RightHand.WorldPosition) / 2 ).z;
		parameters.TrySet( "duck", ((LowestGrip - height) / DuckDepth).Clamp( 0, 1 ) );
	}

	/// <summary>Takes the last player's hands off the gun.</summary>
	void LetGo()
	{
		if ( _holder.IsValid() )
		{
			foreach ( var hand in new[] { "ik.hand_left", "ik.hand_right" } )
				_holder.Animation.Parameters.TrySet( $"{hand}.enabled", false );
			_holder.Animation.Parameters.TrySet( "duck", 0f );
		}
		_holder = null;
	}

	/// <summary>The body of the soldier who sits here, or null.</summary>
	SkinnedModelRenderer SoldierBody => GetOccupant<BaseNpc>()?.Renderer;

	/// <summary>Lets go of a soldier who has gone somewhere else.</summary>
	internal void ReleaseLeaver()
	{
		if ( _legs is not null && !_legs.IsOf( SoldierBody ) ) Release();
	}

	/// <summary>Bends the legs of a soldier who sits here.</summary>
	internal void SeatSoldier()
	{
		var body = SoldierBody;
		if ( IsStanding || !body.IsValid() || !body.SceneModel.IsValid() ) return;
		_legs ??= SeatedLegs.Of( body );
		var place = new Transform( Hips, Rotation.FromYaw( Facing ) );
		_legs?.Pose( WorldTransform.ToWorld( place ), place.PointToLocal( Feet ), Recline );
	}

	/// <summary>Lets the last soldier stand again.</summary>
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

/// <summary>
/// Sits soldiers down between the frame's animation and its bones, once both the vehicle and the soldiers' own animations have moved.
/// </summary>
public sealed class VehicleSeats : GameObjectSystem<VehicleSeats>
{
	public VehicleSeats( Scene scene ) : base( scene ) => Listen( Stage.UpdateBones, -1000, Pose, nameof( VehicleSeats ) );

	void Pose()
	{
		// Every seat lets go first. If one did so after another had taken the same soldier, it would undo what the other one does.
		foreach ( var seat in Scene.GetAll<VehicleSeat>() ) seat.ReleaseLeaver();
		foreach ( var seat in Scene.GetAll<VehicleSeat>() ) seat.SeatSoldier();
	}
}
