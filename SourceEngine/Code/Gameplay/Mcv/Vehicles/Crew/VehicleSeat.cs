using System;
using Sandbox.Npcs;

namespace Source1.Mcv;

/// <summary>A seat of a vehicle, on an object of its own at the vehicle's origin.</summary>
/// <remarks>
/// The engine's BaseChair seats players. The game's characters have no animation for sitting, so this poses soldiers. It also puts the
/// hands of a player who mans an open gun on its grips.
/// </remarks>
[Title( "Vehicle Seat" )]
[Category( "Military Conflict: Vietnam" )]
public sealed class VehicleSeat : BaseChair, IFixedViewSeat
{
	/// <summary>Lowest height of a gun's grips above the feet that a player reaches without crouching, in inches.</summary>
	const float StandingGripHeight = 44;
	/// <summary>How much lower a player reaches when crouching all the way, in inches.</summary>
	const float CrouchGripDrop = 28;

	/// <summary>Where the hips go.</summary>
	[Property] public Vector3 Hips { get; set; }
	/// <summary>Point on the floor between the ankles, at the height of an ankle.</summary>
	[Property] public Vector3 Feet { get; set; }
	/// <summary>Yaw relative to the vehicle, in degrees.</summary>
	[Property] public float Facing { get; set; }
	/// <summary>Whether this is a place to stand.</summary>
	[Property] public bool IsStanding { get; set; }
	/// <summary>How far a soldier leans back, in degrees.</summary>
	[Property] public float Recline { get; set; } = 8;
	/// <summary>What a soldier in this seat aims at. It is chosen so that their gun doesn't stick through the windshield.</summary>
	[Property] public GameObject LookTarget { get; set; }
	/// <summary>The turret that a player in this seat aims. Their view then doesn't turn with the vehicle.</summary>
	[Property] public VehicleTurret Turret { get; set; }

	/// <summary>The legs of the soldier in this seat.</summary>
	SeatedLegs _legs;
	/// <summary>The body of the player whose hands are on the gun.</summary>
	SkinnedModelRenderer _grippingBody;
	PlayerController _aimingPlayer;
	/// <summary>World yaw that the aiming player's eye angles are relative to, in degrees.</summary>
	float _viewHeading;

	protected override void OnUpdate()
	{
		var player = GetOccupant();
		if ( _aimingPlayer.IsValid() && player != _aimingPlayer ) _aimingPlayer = null;
		if ( _grippingBody.IsValid() && player?.Renderer != _grippingBody ) ReleaseGrips();
	}

	protected override void OnDisabled()
	{
		ReleaseLegs();
		ReleaseGrips();
	}

	public override Transform CalculateEyeTransform( PlayerController player )
	{
		var eye = base.CalculateEyeTransform( player );
		if ( !Turret.IsValid() ) return eye;
		if ( player != _aimingPlayer )
		{
			// At first, the player looks where the gun points.
			_aimingPlayer = player;
			_viewHeading = Turret.Heading;
		}
		return eye.WithRotation( Rotation.FromYaw( _viewHeading ) * player.EyeAngles.ToRotation() );
	}

	/// <summary>Puts a player's hands on the grips of an open gun.</summary>
	public override void UpdatePlayerAnimator( PlayerController controller, SkinnedModelRenderer renderer )
	{
		base.UpdatePlayerAnimator( controller, renderer );
		if ( !Turret.IsValid() || !Turret.LeftHand.IsValid() || !renderer.IsValid() ) return;
		if ( _grippingBody != renderer ) ReleaseGrips();
		_grippingBody = renderer;
		var parameters = renderer.Animation.Parameters;
		foreach ( var (hand, grip) in new[] { ("ik.hand_left", Turret.LeftHand), ("ik.hand_right", Turret.RightHand) } )
			if ( parameters.TrySet( hand, renderer.WorldTransform.ToLocal( grip.WorldTransform ) ) )
				parameters.TrySet( $"{hand}.enabled", true );
		// The grips go down when the gun points up.
		var height = renderer.WorldTransform.PointToLocal( (Turret.LeftHand.WorldPosition + Turret.RightHand.WorldPosition) / 2 ).z;
		parameters.TrySet( "duck", ((StandingGripHeight - height) / CrouchGripDrop).Clamp( 0, 1 ) );
	}

	void ReleaseGrips()
	{
		if ( _grippingBody.IsValid() )
		{
			foreach ( var hand in new[] { "ik.hand_left", "ik.hand_right" } )
				_grippingBody.Animation.Parameters.TrySet( $"{hand}.enabled", false );
			_grippingBody.Animation.Parameters.TrySet( "duck", 0f );
		}
		_grippingBody = null;
	}

	/// <summary>The body of the NPC in this seat, or null.</summary>
	SkinnedModelRenderer SoldierBody => GetOccupant<BaseNpc>()?.Renderer;

	/// <summary>Straightens the legs of a soldier who has left the seat.</summary>
	internal void ReleaseDepartedSoldier()
	{
		if ( _legs is not null && !_legs.BelongsTo( SoldierBody ) ) ReleaseLegs();
	}

	/// <summary>Bends the legs of the soldier in this seat.</summary>
	internal void PoseSoldier()
	{
		var body = SoldierBody;
		if ( IsStanding || !body.IsValid() || !body.SceneModel.IsValid() ) return;
		_legs ??= SeatedLegs.TryCreate( body );
		var place = new Transform( Hips, Rotation.FromYaw( Facing ) );
		_legs?.Pose( WorldTransform.ToWorld( place ), place.PointToLocal( Feet ), Recline );
	}

	void ReleaseLegs()
	{
		_legs?.Release();
		_legs = null;
	}
}
