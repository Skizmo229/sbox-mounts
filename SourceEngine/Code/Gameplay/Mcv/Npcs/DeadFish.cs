using System;

namespace Source1.Mcv;

/// <summary>
/// A dead fish. In water it rises, rolls over and bobs belly up at the surface, as the game's fish does. On land it just lies there.
/// </summary>
[Hide]
public sealed class DeadFish : Component
{
	// How fast the fish rises (inches a second), how deep under the surface its middle floats (inches), and how fast it rolls over.
	const float RiseSpeed = 14, Afloat = 1.2f, RollSpeed = 1.6f;

	Rigidbody _body;
	// Which side it rolls over to (1 or -1), and where in its bobbing it starts.
	float _side, _phase;
	// What is left of the speed that it had when it came into the water.
	Vector3 _drift;
	bool _wet;

	protected override void OnStart()
	{
		_body = GetComponent<Rigidbody>();
		_side = Game.Random.Int( 0, 1 ) == 0 ? 1 : -1;
		_phase = Game.Random.Float( 0, 10 );
	}

	protected override void OnFixedUpdate()
	{
		if ( IsProxy || !_body.IsValid() || !_body.MotionEnabled ) return;
		var depth = FishWater.Depth( Scene, WorldPosition );
		if ( _wet != depth.HasValue )
		{
			_wet = depth.HasValue;
			_drift = _body.Velocity;
			// A dead fish floats the same in every kind of water. Some kinds of water lift things by themselves,
			// which hardly moves something this heavy.
			_body.Gravity = !_wet;
			_body.MassOverride = _wet ? 100 : 0;
		}
		if ( depth is not { } below ) return;

		_drift *= Math.Max( 1 - 2.5f * Time.Delta, 0 );
		// The fish moves to its floating depth, which goes up and down a little. "below" is how deep it is now.
		var bob = MathF.Sin( Time.Now * 1.4f + _phase ) * 0.4f;
		_body.Velocity = _drift + Vector3.Up * Math.Clamp( (below - Afloat + bob) * 2, -RiseSpeed, RiseSpeed );

		// Turns the back downward and keeps the body level.
		var up = WorldRotation.Up;
		var turn = up.Cross( Vector3.Down ) + WorldRotation.Forward.Cross( WorldRotation.Forward.WithZ( 0 ).Normal );
		// From upright, the fish could roll over to either side, so it is pushed to the side picked at the start.
		if ( up.z > 0.95f ) turn += WorldRotation.Forward * _side;
		_body.AngularVelocity = turn * RollSpeed;
	}
}
