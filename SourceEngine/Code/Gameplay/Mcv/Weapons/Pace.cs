using System;

namespace Source1.Mcv;

/// <summary>
/// Slows a player by the weight of their weapon and by how they hold it, and gives them their own speeds back afterward.
/// </summary>
sealed class Pace
{
	/// <summary>The game's walk and sprint, and what each kilogram takes off them, in units a second.</summary>
	const float Walk = 215, Sprint = 268.5f, PerKilogram = 5;
	/// <summary>The share of a walk that is quiet.</summary>
	internal const float Sneak = 0.52f;

	/// <summary>The player who is slowed now, or null.</summary>
	PlayerController _player;
	/// <summary>The player's speeds without the weapon, and the speeds that this class has set last.</summary>
	(float Walk, float Run, float Ducked) _own, _set;

	/// <summary>The shares of their walk and their run that a player keeps with a weapon of a certain weight in their hands.</summary>
	internal static (float Walk, float Run) Carrying( float kilograms ) =>
		(Math.Max( 1 - kilograms * PerKilogram / Walk, 0.1f ), Math.Max( 1 - kilograms * PerKilogram / Sprint, 0.1f ));

	/// <summary>Gives a player a share of their own walk and run. Runs each frame.</summary>
	public void Set( PlayerController player, float walk, float run )
	{
		var now = (player.WalkSpeed, player.RunSpeed, player.DuckedSpeed);
		if ( _player != player )
		{
			Restore();
			_player = player;
			_own = _set = now = (player.WalkSpeed, player.RunSpeed, player.DuckedSpeed);
		}
		// If a speed isn't what this class has set, something else has changed it. Then that is the player's own speed from here on.
		if ( now.WalkSpeed != _set.Walk ) _own.Walk = now.WalkSpeed;
		if ( now.RunSpeed != _set.Run ) _own.Run = now.RunSpeed;
		if ( now.DuckedSpeed != _set.Ducked ) _own.Ducked = now.DuckedSpeed;
		(player.WalkSpeed, player.RunSpeed, player.DuckedSpeed) = (_own.Walk * walk, _own.Run * run, _own.Ducked * walk);
		_set = (player.WalkSpeed, player.RunSpeed, player.DuckedSpeed);
	}

	/// <summary>Slows the holder of a weapon by nothing but its weight. Runs each frame.</summary>
	public void Update( Weapon weapon )
	{
		if ( !weapon.HasOwner || weapon.Owner.IsProxy || !weapon.IsActive
			|| weapon.Setup.Data is not ScriptWeapon script )
		{
			Restore();
			return;
		}
		var (walk, run) = Carrying( script.Mass );
		Set( weapon.Owner, walk, run );
	}

	/// <summary>Gives the player their own speeds back, except those that something else has changed since.</summary>
	public void Restore()
	{
		if ( _player.IsValid() )
		{
			if ( _player.WalkSpeed == _set.Walk ) _player.WalkSpeed = _own.Walk;
			if ( _player.RunSpeed == _set.Run ) _player.RunSpeed = _own.Run;
			if ( _player.DuckedSpeed == _set.Ducked ) _player.DuckedSpeed = _own.Ducked;
		}
		_player = null;
	}
}
