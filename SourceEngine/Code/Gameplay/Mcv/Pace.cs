using System;

namespace Source1.Mcv;

/// <summary>Slows a player by what they carry and how they hold it, and gives them their own speeds back afterwards.</summary>
sealed class Pace
{
	// The game's walk and sprint in units a second, what each kilogram takes off them, and the share of a walk that's quiet.
	const float Walk = 215, Sprint = 268.5f, PerKilogram = 5;
	internal const float Sneak = 0.52f;

	PlayerController _player;
	(float Walk, float Run, float Ducked) _own, _set;

	/// <summary>The share of their speeds someone keeps with a weapon of this weight in their hands.</summary>
	internal static (float Walk, float Run) Carrying( float kilograms ) =>
		(Math.Max( 1 - kilograms * PerKilogram / Walk, 0.1f ), Math.Max( 1 - kilograms * PerKilogram / Sprint, 0.1f ));

	public void Set( PlayerController player, float walk, float run )
	{
		var now = (player.WalkSpeed, player.RunSpeed, player.DuckedSpeed);
		if ( _player != player )
		{
			Restore();
			_player = player;
			_own = _set = now = (player.WalkSpeed, player.RunSpeed, player.DuckedSpeed);
		}
		// Whatever else changes a speed meanwhile changes the player's own.
		if ( now.WalkSpeed != _set.Walk ) _own.Walk = now.WalkSpeed;
		if ( now.RunSpeed != _set.Run ) _own.Run = now.RunSpeed;
		if ( now.DuckedSpeed != _set.Ducked ) _own.Ducked = now.DuckedSpeed;
		(player.WalkSpeed, player.RunSpeed, player.DuckedSpeed) = (_own.Walk * walk, _own.Run * run, _own.Ducked * walk);
		_set = (player.WalkSpeed, player.RunSpeed, player.DuckedSpeed);
	}

	/// <summary>For a weapon with nothing but its weight to slow its holder.</summary>
	public void Update( Weapon weapon )
	{
		if ( !weapon.HasOwner || weapon.Owner.IsProxy || !weapon.IsActive || weapon.Setup.Data is not ScriptWeapon script )
		{
			Restore();
			return;
		}
		var (walk, run) = Carrying( script.Mass );
		Set( weapon.Owner, walk, run );
	}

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
