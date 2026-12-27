using System;

namespace Source1.Mcv;

/// <summary>
/// The body of a dead <see cref="Fish"/>. In water it rises, rolls over and bobs belly up at the surface, as in the game. On land it lies
/// where it fell.
/// </summary>
[Hide]
public sealed class DeadFish : Component
{
	/// <summary>In inches per second.</summary>
	const float RiseSpeed = 14;
	/// <summary>Depth of the floating fish's middle, in inches.</summary>
	const float FloatDepth = 1.2f;
	const float RollSpeed = 1.6f;

	Rigidbody _body;
	/// <summary>1 or -1.</summary>
	float _rollSide;
	float _bobPhase;
	/// <summary>What is left of the velocity that it came into the water with.</summary>
	Vector3 _entryVelocity;
	bool _isInWater;

	protected override void OnStart()
	{
		_body = GetComponent<Rigidbody>();
		_rollSide = Game.Random.Int( 0, 1 ) == 0 ? 1 : -1;
		_bobPhase = Game.Random.Float( 0, 10 );
	}

	protected override void OnFixedUpdate()
	{
		if ( IsProxy || !_body.IsValid() || !_body.MotionEnabled ) return;
		var depth = WaterQuery.GetDepth( Scene, WorldPosition );
		if ( _isInWater != depth.HasValue )
		{
			_isInWater = depth.HasValue;
			_entryVelocity = _body.Velocity;
			// Some kinds of water lift things by themselves. That hardly moves something this heavy, so it floats the same in all of them.
			_body.Gravity = !_isInWater;
			_body.MassOverride = _isInWater ? 100 : 0;
		}
		if ( depth is not { } centerDepth ) return;

		_entryVelocity *= Math.Max( 1 - 2.5f * Time.Delta, 0 );
		var bob = MathF.Sin( Time.Now * 1.4f + _bobPhase ) * 0.4f;
		_body.Velocity = _entryVelocity + Vector3.Up * Math.Clamp( (centerDepth - FloatDepth + bob) * 2, -RiseSpeed, RiseSpeed );

		// Turns the back down and keeps the body level.
		var up = WorldRotation.Up;
		var rollAxis = up.Cross( Vector3.Down ) + WorldRotation.Forward.Cross( WorldRotation.Forward.WithZ( 0 ).Normal );
		// An upright fish could roll to either side, so it is pushed to one of them.
		if ( up.z > 0.95f ) rollAxis += WorldRotation.Forward * _rollSide;
		_body.AngularVelocity = rollAxis * RollSpeed;
	}
}
