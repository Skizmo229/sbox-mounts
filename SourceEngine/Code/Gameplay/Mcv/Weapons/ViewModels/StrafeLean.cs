using System;

namespace Source1.Mcv;

/// <summary>
/// Leans the weapon in the player's view while they strafe, and swings it a little. Lighter weapons lean further. With the sights up it
/// stays straight.
/// </summary>
sealed class StrafeLean
{
	/// <summary>Lean of a weapon of one kilogram. It is divided by the weight.</summary>
	const float MaxLean = 1.4f;
	/// <summary>In kilograms. Lighter weapons don't lean any further.</summary>
	const float MinMass = 2;
	/// <summary>Positive for a step to the right.</summary>
	float _lean;

	/// <summary>Runs every frame for the player who holds the weapon.</summary>
	public void Update( PlayerController owner, float kilograms, bool aimed )
	{
		if ( aimed ) _lean = _lean.Approach( 0, Time.Delta * 10 );
		var speed = owner.Velocity.WithZ( 0 ).Length;
		var strafe = Input.AnalogMove.y;
		if ( aimed || strafe == 0 || speed <= 10 || !owner.IsOnGround )
		{
			var leanFraction = Math.Abs( _lean ) * 2;
			_lean = _lean.Approach( 0, Math.Max( leanFraction * leanFraction * (3 - 2 * leanFraction), 0 ) * Time.Delta * 5 );
			return;
		}
		var maxLean = MaxLean / Math.Max( kilograms, MinMass );
		if ( Input.AnalogMove.x != 0 ) maxLean *= 0.5f;
		if ( owner.IsDucking ) maxLean *= 0.25f;
		var target = strafe < 0 ? maxLean : -maxLean;
		// It leans quickly at first, and more slowly as it gets there.
		var remaining = Math.Min( Math.Abs( target - _lean ) / maxLean, 1 );
		var speedFraction = remaining * remaining * (1.5f - remaining);
		_lean = _lean.Approach( target, speedFraction * MathX.LerpInverse( speed, 10, GameSpeeds.Walk ) * Time.Delta * 3 );
	}

	/// <summary>The weapon's offset in the view. The swinging stops while the player crouches.</summary>
	public Transform ComputeOffset( PlayerController owner )
	{
		var swing = owner.IsValid() && owner.IsDucking ? 0 : -MathF.Sin( Time.Now * 6 ) * _lean * 4;
		return new( Vector3.Left * (_lean * 2), Rotation.From( 0, swing, _lean * 11 ) );
	}

	public void Reset() => _lean = 0;
}
