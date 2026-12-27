using System;

namespace Source1.Mcv;

/// <summary>Slows a player by the weight of their weapon and by how they hold it, and restores their own speeds afterward.</summary>
sealed class MovementSlowdown
{
	/// <summary>Inches per second that each kilogram takes off the game's walk and sprint.</summary>
	const float SpeedLossPerKilogram = 5;
	/// <summary>Share of the walking speed that is quiet.</summary>
	internal const float SneakScale = 0.52f;

	/// <summary>In inches per second.</summary>
	record struct MoveSpeeds( float Walk, float Run, float Ducked )
	{
		internal static MoveSpeeds Of( PlayerController player ) => new( player.WalkSpeed, player.RunSpeed, player.DuckedSpeed );
	}

	/// <summary>The player who is slowed now, or null.</summary>
	PlayerController _player;
	/// <summary>The player's speeds without the weapon.</summary>
	MoveSpeeds _originalSpeeds;
	/// <summary>The speeds that this class has set last.</summary>
	MoveSpeeds _appliedSpeeds;

	/// <summary>Shares of their walk and run that a player keeps with a weapon of this weight in their hands.</summary>
	internal static (float Walk, float Run) ComputeCarryScales( float kilograms ) =>
		(Math.Max( 1 - kilograms * SpeedLossPerKilogram / GameSpeeds.Walk, 0.1f ),
			Math.Max( 1 - kilograms * SpeedLossPerKilogram / GameSpeeds.Sprint, 0.1f ));

	/// <summary>Sets a player's speeds to shares of their own. Runs every frame.</summary>
	public void Apply( PlayerController player, float walkScale, float runScale )
	{
		var current = MoveSpeeds.Of( player );
		if ( _player != player )
		{
			Restore();
			_player = player;
			_originalSpeeds = _appliedSpeeds = current = MoveSpeeds.Of( player );
		}
		// A speed that isn't what this class has set was changed by something else, and is the player's own from here on.
		if ( current.Walk != _appliedSpeeds.Walk ) _originalSpeeds.Walk = current.Walk;
		if ( current.Run != _appliedSpeeds.Run ) _originalSpeeds.Run = current.Run;
		if ( current.Ducked != _appliedSpeeds.Ducked ) _originalSpeeds.Ducked = current.Ducked;
		(player.WalkSpeed, player.RunSpeed, player.DuckedSpeed) =
			(_originalSpeeds.Walk * walkScale, _originalSpeeds.Run * runScale, _originalSpeeds.Ducked * walkScale);
		_appliedSpeeds = MoveSpeeds.Of( player );
	}

	/// <summary>Slows the holder of a weapon by its weight alone. Runs every frame.</summary>
	public void Update( Weapon weapon )
	{
		if ( !weapon.HasOwner || weapon.Owner.IsProxy || !weapon.IsActive || weapon.Setup.Data is not WeaponScriptData script )
		{
			Restore();
			return;
		}
		var (walk, run) = ComputeCarryScales( script.Mass );
		Apply( weapon.Owner, walk, run );
	}

	/// <summary>Restores the player's own speeds, except those that something else has changed since.</summary>
	public void Restore()
	{
		if ( _player.IsValid() )
		{
			if ( _player.WalkSpeed == _appliedSpeeds.Walk ) _player.WalkSpeed = _originalSpeeds.Walk;
			if ( _player.RunSpeed == _appliedSpeeds.Run ) _player.RunSpeed = _originalSpeeds.Run;
			if ( _player.DuckedSpeed == _appliedSpeeds.Ducked ) _player.DuckedSpeed = _originalSpeeds.Ducked;
		}
		_player = null;
	}
}
