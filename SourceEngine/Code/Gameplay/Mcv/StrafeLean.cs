using System;

namespace Source1.Mcv;

/// <summary>
/// What's held leans over and hangs back when its holder steps sideways, and swings a little as long as they do. The lighter it is,
/// the further. With the sights up it stays straight.
/// </summary>
sealed class StrafeLean
{
	const float Most = 1.4f, Lightest = 2;
	// Whole from a walk up.
	const float FullSpeed = 215;
	float _lean;

	/// <summary>Each frame for the one who holds it.</summary>
	public void Update( PlayerController owner, float kilograms, bool aimed )
	{
		if ( aimed ) _lean = _lean.Approach( 0, Time.Delta * 10 );
		var speed = owner.Velocity.WithZ( 0 ).Length;
		var side = Input.AnalogMove.y;
		if ( aimed || side == 0 || speed <= 10 || !owner.IsOnGround )
		{
			var left = Math.Abs( _lean ) * 2;
			_lean = _lean.Approach( 0, Math.Max( left * left * (3 - 2 * left), 0 ) * Time.Delta * 5 );
			return;
		}
		var most = Most / Math.Max( kilograms, Lightest );
		if ( Input.AnalogMove.x != 0 ) most *= 0.5f;
		if ( owner.IsDucking ) most *= 0.25f;
		var target = side < 0 ? most : -most;
		// Quick at first, and slower as it gets there.
		var way = Math.Min( Math.Abs( target - _lean ) / most, 1 );
		_lean = _lean.Approach( target, way * way * (1.5f - way) * MathX.LerpInverse( speed, 10, FullSpeed ) * Time.Delta * 3 );
	}

	/// <summary>Where that leaves it, from the eyes.</summary>
	public Transform Offset( PlayerController owner ) =>
		new( Vector3.Left * (_lean * 2), Rotation.From( 0, owner.IsValid() && owner.IsDucking ? 0 : -MathF.Sin( Time.Now * 6 ) * _lean * 4, _lean * 11 ) );

	public void Stop() => _lean = 0;
}
