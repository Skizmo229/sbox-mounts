using System;

namespace Source1.Mcv;

/// <summary>
/// Has the weapon in the player's view lean over and hang back while they step sideways, and swing a little as long as they do. The lighter
/// the weapon is, the further it leans. With the sights up it stays straight.
/// </summary>
sealed class StrafeLean
{
	/// <summary>
	/// How far a weapon of one kilogram would lean, and the weight in kilograms below which weapons don't lean any further. The lean is
	/// divided by the weight.
	/// </summary>
	const float Most = 1.4f, Lightest = 2;
	/// <summary>The speed from which a weapon leans in full, in units a second. It is a walk.</summary>
	const float FullSpeed = 215;
	/// <summary>How far the weapon leans now. It is positive for a step to the right.</summary>
	float _lean;

	/// <summary>Moves the lean toward where it should be. Runs each frame for the player who holds the weapon.</summary>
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
		// It leans quickly at first, and more slowly as it gets there.
		var remaining = Math.Min( Math.Abs( target - _lean ) / most, 1 );
		var pace = remaining * remaining * (1.5f - remaining);
		_lean = _lean.Approach( target, pace * MathX.LerpInverse( speed, 10, FullSpeed ) * Time.Delta * 3 );
	}

	/// <summary>How far the lean moves and turns the weapon in the view. The swinging stops while the player crouches.</summary>
	public Transform Offset( PlayerController owner )
	{
		var swing = owner.IsValid() && owner.IsDucking ? 0 : -MathF.Sin( Time.Now * 6 ) * _lean * 4;
		return new( Vector3.Left * (_lean * 2), Rotation.From( 0, swing, _lean * 11 ) );
	}

	public void Stop() => _lean = 0;
}
